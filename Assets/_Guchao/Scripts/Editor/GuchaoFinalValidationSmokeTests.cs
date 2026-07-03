#if UNITY_EDITOR
using System;
using GuchaoSportsChronicle.AI;
using GuchaoSportsChronicle.Framework;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Optimization;
using GuchaoSportsChronicle.Realtime;
using GuchaoSportsChronicle.Rules;
using GuchaoSportsChronicle.Security;
using GuchaoSportsChronicle.Testing;
using UnityEngine;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// Subagent_F 最终发布门禁冒烟测试。它串联 A-E 的核心 smoke tests，并补充公平性、安全、性能、弱网与同步稳定性验证。
    /// </summary>
    public static class GuchaoFinalValidationSmokeTests
    {
        public static void RunAll()
        {
            GuchaoFrameworkSmokeTests.RunAll();
            GuchaoRuleSmokeTests.RunAll();
            GuchaoMatchCoreSmokeTests.RunAll();
            GuchaoSceneSystemsSmokeTests.RunAll();
            GuchaoProgressionSmokeTests.RunAll();
            GuchaoUiCommerceSmokeTests.RunAll();

            ReleaseGateReport report = new("2026.06.subagent-f");
            report.Add(VerifyValidationReportModel());
            report.Add(VerifyIntegrityTokenAndPayloadSigner());
            report.Add(VerifyRuntimeAndBuildBudgetsStayPresentationOnly());
            report.Add(VerifyWeakNetworkQueueDoesNotGrantCompensation());
            report.Add(VerifyAiDifficultyOnlyChangesRiskPreference());
            report.Add(VerifyFrameSyncStabilityAndAuthoritativePriority());

            Require(report.IsPass, report.BuildSummary());
            UnityEngine.Debug.Log(report.BuildSummary());
        }

        private static ValidationResult VerifyValidationReportModel()
        {
            ReleaseGateReport report = new("nested-gate");
            report.Add(ValidationResult.Pass(ValidationCheckId.RuleOfficiatingAccuracy, "篮球判罚 smoke 已通过。"));
            report.Add(ValidationResult.Pass(ValidationCheckId.ServerAuthoritativeIntegrity, "服务端权威契约已覆盖。"));

            Require(report.TotalChecks == 2, "发布门禁应累计检查项数量。");
            Require(report.IsPass, "全部通过时发布门禁应标记为通过。");
            Require(report.BuildSummary().Contains("RuleOfficiatingAccuracy", StringComparison.Ordinal), "发布摘要应包含检查 ID。");

            return ValidationResult.Pass(ValidationCheckId.FullModuleSmoke, "A-E smoke tests and release gate model are runnable.");
        }

        private static ValidationResult VerifyIntegrityTokenAndPayloadSigner()
        {
            AuthoritativePayloadSigner signer = new("test-secret");
            MatchIntegrityToken token = MatchIntegrityToken.Create("match-sec", 42, "player-1", "payload-a", signer);

            Require(token.IsSigned, "完整性 token 必须携带签名。");
            Require(signer.Verify(token, "payload-a").IsClean, "原始 payload 应通过签名校验。");
            Require(!signer.Verify(token, "payload-b").IsClean, "篡改 payload 必须被识别。");
            Require(signer.Verify(token, "payload-b").Reason.Contains("signature", StringComparison.OrdinalIgnoreCase), "篡改原因应说明签名不匹配。");

            return ValidationResult.Pass(ValidationCheckId.SecurityTamperResistance, "HMAC/SHA256 placeholder signer detects payload tampering.");
        }

        private static ValidationResult VerifyRuntimeAndBuildBudgetsStayPresentationOnly()
        {
            PerformanceBudgetProfile profile = PerformanceBudgetProfile.MobileReleaseDefault;
            RuntimeBudgetAssessment runtime = profile.AssessRuntime(new PerformanceTelemetrySample(
                currentTier: PerformanceTier.High,
                averageFrameMs: 38f,
                batteryTemperatureCelsius: 43f,
                thermalState: DeviceThermalState.Serious,
                bufferedNetworkCommands: 5));
            BuildSizeBudget build = new(maxInstallMegabytes: 850f, maxDownloadMegabytes: 300f, maxResidentMegabytes: 420f);

            Require(!runtime.AffectsCompetitiveRules, "运行时预算评估不能影响竞技规则。");
            Require(runtime.ShouldReducePresentationLoad, "高帧耗和发热时应建议降低表现层负载。");
            Require(build.Assess(780f, 260f, 390f).IsWithinBudget, "包体预算内应通过。");
            Require(!build.Assess(920f, 260f, 390f).IsWithinBudget, "安装包超预算应被标记为风险。");

            return ValidationResult.Pass(ValidationCheckId.PerformanceBudget, "Runtime and build budgets are enforceable without changing rules.");
        }

        private static ValidationResult VerifyWeakNetworkQueueDoesNotGrantCompensation()
        {
            BufferedMatchCommandQueue queue = new(maxBufferedCommands: 2);
            WeakNetworkScenario scenario = new("lossy-mobile", packetLossRate: 0.18f, jitterMilliseconds: 130, reconnectDelaySeconds: 8f);
            NetworkStressResult result = scenario.Run(queue, RealtimeSyncConfig.CompetitiveDefault, new[]
            {
                new MatchCommandEnvelope("cmd-a", 10.0, "shoot:a"),
                new MatchCommandEnvelope("cmd-b", 10.4, "shoot:b"),
                new MatchCommandEnvelope("cmd-c", 10.8, "shoot:c")
            });

            Require(result.AcceptedCommandCount == 2, "弱网队列必须遵守容量上限。");
            Require(result.RejectedCommandCount == 1, "超过容量的指令应被拒绝而不是离线堆积。");
            Require(!result.GrantsCompetitiveCompensation, "弱网压力测试不能产生竞技补偿。");
            Require(result.RequiresServerAuthority, "弱网重放必须保持服务端权威。");

            return ValidationResult.Pass(ValidationCheckId.WeakNetworkStress, "Buffered command queue remains bounded and non-compensating.");
        }

        private static ValidationResult VerifyAiDifficultyOnlyChangesRiskPreference()
        {
            AIBalanceProbe probe = AIBalanceProbe.CreateDefault();
            AIBalanceProbeResult result = probe.Evaluate(new AIDecisionContext(
                SportKind.Basketball,
                MatchMode.HumanVsAI,
                new MatchStateSnapshot("match-ai-probe", SportKind.Basketball, 120, 20.0, 8, 8, "Balanced"),
                new MatchCommand("cmd-ai-probe", "ai", 120, MatchCommandKind.ShootPlan, Vector3.zero, new Vector3(0.2f, 0f, 0.1f), 1.2)));

            Require(result.AllDifficultiesCovered, "AI 平衡探针应覆盖全部难度。");
            Require(result.RiskPreferenceIsMonotonic, "AI 难度应只递增风险偏好。");
            Require(!result.AnyCompetitiveStatModifier, "AI 难度不能产生竞技数值修正。");

            return ValidationResult.Pass(ValidationCheckId.AIBalanceFairness, "AI difficulty affects risk preference only.");
        }

        private static ValidationResult VerifyFrameSyncStabilityAndAuthoritativePriority()
        {
            FrameSyncStabilityProbe probe = new();
            FrameSyncStabilityProbeResult result = probe.Evaluate(
                new MatchStateSnapshot("match-sync-probe", SportKind.Basketball, 240, 40.0, 12, 10, "Server"),
                new MatchCommand("cmd-sync-probe", "player-1", 240, MatchCommandKind.PassPlan, Vector3.zero, new Vector3(1f, 0f, 0f), 0.8));

            Require(result.ChecksumStableForSameInput, "同输入 checksum 必须稳定。");
            Require(result.FinalSnapshotUsesServerAuthority, "最终快照必须优先采用服务端权威结果。");
            Require(!result.LocalPreviewOverridesServer, "本地预览不能覆盖服务端快照。");

            return ValidationResult.Pass(ValidationCheckId.FrameSyncStability, "Frame sync checksum and authority priority remain stable.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
