#if UNITY_EDITOR
using GuchaoSportsChronicle.Framework;
using UnityEngine;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// Subagent_A 的轻量框架冒烟测试，覆盖安全区、性能降档、弱网缓冲和合规状态的核心契约。
    /// </summary>
    public static class GuchaoFrameworkSmokeTests
    {
        public static void RunAll()
        {
            VerifySafeAreaLayout();
            VerifySafeAreaRectTransformAdapter();
            VerifyQualityTierCatalogAndSelection();
            VerifyPerformanceAdaptation();
            VerifyNetworkStateMachine();
            VerifyBufferedCommandQueue();
            VerifyComplianceProfiles();

            UnityEngine.Debug.Log("Guchao framework smoke tests passed.");
        }

        private static void VerifySafeAreaLayout()
        {
            DeviceSafeAreaProfile profile = new(
                screenSize: new Vector2Int(390, 844),
                safeArea: new Rect(0f, 47f, 390f, 763f),
                orientation: ScreenOrientation.Portrait,
                hasDisplayCutout: true,
                isFoldable: false);

            AdaptiveLayoutPolicy policy = AdaptiveLayoutPolicy.MobileDefault;
            SafeAreaLayoutMetrics metrics = policy.Calculate(profile);

            Require(metrics.ContentRect.yMin >= 47f, "安全区布局不能覆盖顶部刘海区域。");
            Require(metrics.ContentRect.yMax <= 810f, "安全区布局不能覆盖底部手势区域。");
            Require(metrics.RecommendedCanvasScale >= 1f, "竖屏移动端默认 Canvas 缩放不能低于基础清晰度。");
        }

        private static void VerifySafeAreaRectTransformAdapter()
        {
            GameObject canvasObject = new("Framework Smoke Canvas");
            GameObject panelObject = new("Safe Area Panel");
            panelObject.transform.SetParent(canvasObject.transform, false);

            RectTransform panel = panelObject.AddComponent<RectTransform>();
            SafeAreaRectTransformAdapter adapter = panelObject.AddComponent<SafeAreaRectTransformAdapter>();
            adapter.Apply(new DeviceSafeAreaProfile(
                screenSize: new Vector2Int(844, 390),
                safeArea: new Rect(44f, 0f, 756f, 390f),
                orientation: ScreenOrientation.LandscapeLeft,
                hasDisplayCutout: true,
                isFoldable: false));

            Require(panel.anchorMin.x > 0f, "横屏刘海安全区应推动左侧锚点，避免按钮贴边进入遮挡区域。");
            Require(panel.anchorMax.x < 1f, "横屏刘海安全区应推动右侧锚点，避免 HUD 被系统手势区域覆盖。");
            Require(adapter.LastMetrics.SafeAreaNormalized.width < 1f, "适配组件应暴露最近一次安全区计算结果，方便 UI 调试。");

            Object.DestroyImmediate(canvasObject);
        }

        private static void VerifyQualityTierCatalogAndSelection()
        {
            QualityTierCatalog catalog = QualityTierCatalog.MobileDefault;

            Require(catalog.Get(PerformanceTier.Low).TargetFrameRate == 30, "低档画质应锁定较低帧率以保护发热设备。");
            Require(catalog.Get(PerformanceTier.High).RenderScale > catalog.Get(PerformanceTier.Balanced).RenderScale, "高档画质应提供更高渲染比例。");

            QualityTierAutoSelector selector = new(catalog);
            QualityTierSelectionResult lowEndResult = selector.Select(new DeviceQualitySignals(
                systemMemoryMegabytes: 3072,
                graphicsMemoryMegabytes: 1024,
                processorCount: 4,
                supportsGpuInstancing: false,
                thermalState: DeviceThermalState.Nominal,
                userPreferredTier: null));

            QualityTierSelectionResult preferredResult = selector.Select(new DeviceQualitySignals(
                systemMemoryMegabytes: 8192,
                graphicsMemoryMegabytes: 4096,
                processorCount: 8,
                supportsGpuInstancing: true,
                thermalState: DeviceThermalState.Nominal,
                userPreferredTier: PerformanceTier.Balanced));

            Require(lowEndResult.SelectedTier == PerformanceTier.Low, "低内存低核心设备应自动选择低档画质。");
            Require(preferredResult.SelectedTier == PerformanceTier.Balanced, "玩家手动偏好应覆盖自动高档选择。");
            Require(!preferredResult.Profile.AffectsCompetitiveRules, "画质配置不能影响竞技规则。");
        }

        private static void VerifyPerformanceAdaptation()
        {
            ThermalThrottlePolicy throttlePolicy = ThermalThrottlePolicy.MobileDefault;
            PerformanceAdaptationService service = new(
                defaultTier: PerformanceTier.High,
                throttlePolicy: throttlePolicy);

            PerformanceAdaptationResult warmResult = service.Evaluate(new PerformanceTelemetrySample(
                currentTier: PerformanceTier.High,
                averageFrameMs: 36f,
                batteryTemperatureCelsius: 42f,
                thermalState: DeviceThermalState.Serious,
                bufferedNetworkCommands: 0));

            Require(warmResult.RecommendedTier == PerformanceTier.Balanced, "发热且帧耗偏高时应自动从高档降到均衡档。");
            Require(warmResult.ShouldReduceEffects, "热控降档时应提示表现层减少特效。");
            Require(!warmResult.AffectsCompetitiveRules, "性能适配不能改变竞技规则或公平性。");
        }

        private static void VerifyNetworkStateMachine()
        {
            NetworkHeartbeatConfig heartbeatConfig = NetworkHeartbeatConfig.MobileDefault;
            ClientNetworkStateMachine stateMachine = new(heartbeatConfig, ReconnectPolicy.MobileDefault);

            Require(stateMachine.State == ClientNetworkState.Disconnected, "网络状态机初始状态应为未连接。");

            stateMachine.BeginConnect(0d);
            stateMachine.MarkConnected(1d);
            stateMachine.RecordHeartbeatSent(6d);
            stateMachine.Tick(19d);

            Require(stateMachine.State == ClientNetworkState.Degraded, "心跳超时后应进入弱网状态，而不是立即伪装为在线稳定。");

            stateMachine.RecordHeartbeatSent(24d);
            stateMachine.Tick(37d);

            Require(stateMachine.State == ClientNetworkState.Reconnecting, "连续漏心跳达到阈值后应进入重连状态。");
            Require(stateMachine.NextReconnectDelaySeconds > 0f, "重连状态应暴露下一次重试退避时间。");

            stateMachine.MarkConnected(40d);
            stateMachine.RecordHeartbeatAck(41d);

            Require(stateMachine.State == ClientNetworkState.Connected, "收到心跳确认后应恢复稳定连接状态。");
            Require(stateMachine.MissedHeartbeats == 0, "连接恢复后漏心跳计数应清零。");
        }

        private static void VerifyBufferedCommandQueue()
        {
            BufferedMatchCommandQueue queue = new(maxBufferedCommands: 2);

            Require(queue.TryEnqueue(new MatchCommandEnvelope("cmd-1", 10.0, "shoot:a")), "第一条弱网指令应进入缓冲队列。");
            Require(queue.TryEnqueue(new MatchCommandEnvelope("cmd-2", 10.5, "shoot:b")), "第二条弱网指令应进入缓冲队列。");
            Require(!queue.TryEnqueue(new MatchCommandEnvelope("cmd-3", 11.0, "shoot:c")), "超过容量的指令应被拒绝，避免离线堆积影响公平。");

            MatchCommandEnvelope first = queue.DequeueForReplay();
            Require(first.CommandId == "cmd-1", "重连回放必须保持玩家确认顺序。");
            Require(queue.Count == 1, "出队后缓冲数量应减少。");
        }

        private static void VerifyComplianceProfiles()
        {
            ComplianceConsentState consent = ComplianceConsentState.Accepted(
                privacyPolicyVersion: "2026.06",
                userAgreementVersion: "2026.06",
                acceptedUnixSeconds: 1_783_000_000);

            MinorProtectionProfile minor = MinorProtectionProfile.CreateMinor(
                realNameVerified: true,
                guardianConsentGranted: false,
                dailyPlaySecondsLimit: 5400);

            Require(consent.CanEnterOnlineServices, "已同意隐私协议和用户协议后才允许进入在线服务。");
            Require(!minor.CanUseOnlineMatchmaking, "未成年人缺少监护人同意时不能进入在线匹配。");
            Require(minor.RemainingPlaySeconds(5200) == 200, "防沉迷剩余时长应按当日已玩时长扣减。");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new System.InvalidOperationException(message);
            }
        }
    }
}
#endif
