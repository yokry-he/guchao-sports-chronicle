using UnityEngine;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 三档画质枚举。只影响渲染、特效和资源加载建议，不能参与运动规则或胜负计算。
    /// </summary>
    public enum PerformanceTier
    {
        Low = 0,
        Balanced = 1,
        High = 2
    }

    /// <summary>
    /// 设备热状态抽象，避免框架层直接绑定某个商业性能 SDK。
    /// </summary>
    public enum DeviceThermalState
    {
        Nominal = 0,
        Fair = 1,
        Serious = 2,
        Critical = 3
    }

    /// <summary>
    /// 一次性能采样。调用方可从 Unity Profiler、平台 SDK 或自研监控汇总后传入。
    /// </summary>
    public readonly struct PerformanceTelemetrySample
    {
        public PerformanceTelemetrySample(
            PerformanceTier currentTier,
            float averageFrameMs,
            float batteryTemperatureCelsius,
            DeviceThermalState thermalState,
            int bufferedNetworkCommands)
        {
            CurrentTier = currentTier;
            AverageFrameMs = Mathf.Max(0f, averageFrameMs);
            BatteryTemperatureCelsius = batteryTemperatureCelsius;
            ThermalState = thermalState;
            BufferedNetworkCommands = Mathf.Max(0, bufferedNetworkCommands);
        }

        public PerformanceTier CurrentTier { get; }
        public float AverageFrameMs { get; }
        public float BatteryTemperatureCelsius { get; }
        public DeviceThermalState ThermalState { get; }
        public int BufferedNetworkCommands { get; }
    }

    /// <summary>
    /// 热控策略阈值。策略结果只能指导表现层降载，不能改变碰撞、规则、出手窗口等公平性参数。
    /// </summary>
    public readonly struct ThermalThrottlePolicy
    {
        public ThermalThrottlePolicy(
            float balancedFrameBudgetMs,
            float lowFrameBudgetMs,
            float warmBatteryCelsius,
            float hotBatteryCelsius)
        {
            BalancedFrameBudgetMs = Mathf.Max(1f, balancedFrameBudgetMs);
            LowFrameBudgetMs = Mathf.Max(BalancedFrameBudgetMs, lowFrameBudgetMs);
            WarmBatteryCelsius = warmBatteryCelsius;
            HotBatteryCelsius = Mathf.Max(warmBatteryCelsius, hotBatteryCelsius);
        }

        public float BalancedFrameBudgetMs { get; }
        public float LowFrameBudgetMs { get; }
        public float WarmBatteryCelsius { get; }
        public float HotBatteryCelsius { get; }

        public static ThermalThrottlePolicy MobileDefault => new(
            balancedFrameBudgetMs: 30f,
            lowFrameBudgetMs: 42f,
            warmBatteryCelsius: 40f,
            hotBatteryCelsius: 46f);
    }

    /// <summary>
    /// 性能策略输出。调用方应把它映射到渲染质量、后处理、粒子密度和后台下载节奏。
    /// </summary>
    public readonly struct PerformanceAdaptationResult
    {
        public PerformanceAdaptationResult(
            PerformanceTier recommendedTier,
            bool shouldReduceEffects,
            bool shouldPauseBackgroundDownloads,
            string reason)
        {
            RecommendedTier = recommendedTier;
            ShouldReduceEffects = shouldReduceEffects;
            ShouldPauseBackgroundDownloads = shouldPauseBackgroundDownloads;
            Reason = reason;
        }

        public PerformanceTier RecommendedTier { get; }
        public bool ShouldReduceEffects { get; }
        public bool ShouldPauseBackgroundDownloads { get; }
        public bool AffectsCompetitiveRules => false;
        public string Reason { get; }
    }

    /// <summary>
    /// 三档画质与热控统一评估服务。当前不直接调用 Unity QualitySettings，便于服务端回放和 Editor 测试。
    /// </summary>
    public sealed class PerformanceAdaptationService
    {
        private readonly PerformanceTier defaultTier;
        private readonly ThermalThrottlePolicy throttlePolicy;

        public PerformanceAdaptationService(PerformanceTier defaultTier, ThermalThrottlePolicy throttlePolicy)
        {
            this.defaultTier = defaultTier;
            this.throttlePolicy = throttlePolicy;
        }

        public PerformanceAdaptationResult Evaluate(PerformanceTelemetrySample sample)
        {
            PerformanceTier target = sample.CurrentTier;
            string reason = "保持当前画质档位。";

            if (sample.ThermalState == DeviceThermalState.Critical ||
                sample.BatteryTemperatureCelsius >= throttlePolicy.HotBatteryCelsius ||
                sample.AverageFrameMs >= throttlePolicy.LowFrameBudgetMs)
            {
                target = PerformanceTier.Low;
                reason = "设备处于高热或严重卡顿状态，建议进入低档并暂停后台资源下载。";
            }
            else if (sample.ThermalState == DeviceThermalState.Serious ||
                     sample.BatteryTemperatureCelsius >= throttlePolicy.WarmBatteryCelsius ||
                     sample.AverageFrameMs >= throttlePolicy.BalancedFrameBudgetMs)
            {
                target = DowngradeOne(sample.CurrentTier);
                reason = "设备出现发热或帧耗偏高，建议降低一档表现负载。";
            }
            else if (sample.BufferedNetworkCommands == 0 && IsLowerThan(sample.CurrentTier, defaultTier))
            {
                target = StepTowardDefault(sample.CurrentTier);
                reason = "性能采样恢复稳定，可谨慎向默认档位回升。";
            }

            bool reduced = IsLowerThan(target, sample.CurrentTier);
            bool pauseDownloads = target == PerformanceTier.Low ||
                                  sample.ThermalState == DeviceThermalState.Critical ||
                                  sample.BufferedNetworkCommands > 8;

            return new PerformanceAdaptationResult(target, reduced, pauseDownloads, reason);
        }

        private static PerformanceTier DowngradeOne(PerformanceTier tier)
        {
            return tier <= PerformanceTier.Low ? PerformanceTier.Low : (PerformanceTier)((int)tier - 1);
        }

        private PerformanceTier StepTowardDefault(PerformanceTier tier)
        {
            return !IsLowerThan(tier, defaultTier) ? tier : (PerformanceTier)((int)tier + 1);
        }

        private static bool IsLowerThan(PerformanceTier left, PerformanceTier right)
        {
            return (int)left < (int)right;
        }
    }
}
