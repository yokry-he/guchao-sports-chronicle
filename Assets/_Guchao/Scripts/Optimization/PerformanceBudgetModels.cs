using System;
using GuchaoSportsChronicle.Framework;
using UnityEngine;

namespace GuchaoSportsChronicle.Optimization
{
    /// <summary>
    /// 运行时预算评估结果。该结果只能驱动画质、特效、后台下载等表现层策略，不能改动规则与结算。
    /// </summary>
    public readonly struct RuntimeBudgetAssessment
    {
        public RuntimeBudgetAssessment(
            bool withinFrameBudget,
            bool withinThermalBudget,
            bool shouldReducePresentationLoad,
            PerformanceTier recommendedTier,
            string reason)
        {
            WithinFrameBudget = withinFrameBudget;
            WithinThermalBudget = withinThermalBudget;
            ShouldReducePresentationLoad = shouldReducePresentationLoad;
            RecommendedTier = recommendedTier;
            Reason = reason ?? string.Empty;
        }

        public bool WithinFrameBudget { get; }
        public bool WithinThermalBudget { get; }
        public bool ShouldReducePresentationLoad { get; }
        public PerformanceTier RecommendedTier { get; }
        public string Reason { get; }
        public bool AffectsCompetitiveRules => false;
    }

    /// <summary>
    /// 性能预算画像。帧耗、内存、温度和卡顿预算用于上线验收，不向对局系统提供数值补偿。
    /// </summary>
    public readonly struct PerformanceBudgetProfile
    {
        public PerformanceBudgetProfile(
            float targetFrameMs,
            float maxFrameMs,
            float maxMemoryMegabytes,
            float maxBatteryTemperatureCelsius,
            ThermalThrottlePolicy throttlePolicy)
        {
            TargetFrameMs = Mathf.Max(1f, targetFrameMs);
            MaxFrameMs = Mathf.Max(TargetFrameMs, maxFrameMs);
            MaxMemoryMegabytes = Mathf.Max(64f, maxMemoryMegabytes);
            MaxBatteryTemperatureCelsius = maxBatteryTemperatureCelsius;
            ThrottlePolicy = throttlePolicy;
        }

        public float TargetFrameMs { get; }
        public float MaxFrameMs { get; }
        public float MaxMemoryMegabytes { get; }
        public float MaxBatteryTemperatureCelsius { get; }
        public ThermalThrottlePolicy ThrottlePolicy { get; }

        public RuntimeBudgetAssessment AssessRuntime(PerformanceTelemetrySample sample)
        {
            PerformanceAdaptationService adaptation = new(PerformanceTier.High, ThrottlePolicy);
            PerformanceAdaptationResult result = adaptation.Evaluate(sample);
            bool frameOk = sample.AverageFrameMs <= MaxFrameMs;
            bool thermalOk = sample.BatteryTemperatureCelsius <= MaxBatteryTemperatureCelsius &&
                             sample.ThermalState < DeviceThermalState.Serious;
            bool reduce = !frameOk || !thermalOk || result.ShouldReduceEffects;

            return new RuntimeBudgetAssessment(
                frameOk,
                thermalOk,
                reduce,
                result.RecommendedTier,
                result.Reason);
        }

        public static PerformanceBudgetProfile MobileReleaseDefault => new(
            targetFrameMs: 33.34f,
            maxFrameMs: 36f,
            maxMemoryMegabytes: 1024f,
            maxBatteryTemperatureCelsius: 42f,
            throttlePolicy: ThermalThrottlePolicy.MobileDefault);
    }

    /// <summary>
    /// 包体预算检查结果。它区分安装包、首包下载和常驻内存，便于上线验收时定位具体超限维度。
    /// </summary>
    public readonly struct BuildSizeBudgetAssessment
    {
        public BuildSizeBudgetAssessment(
            bool installWithinBudget,
            bool downloadWithinBudget,
            bool residentWithinBudget,
            string reason)
        {
            InstallWithinBudget = installWithinBudget;
            DownloadWithinBudget = downloadWithinBudget;
            ResidentWithinBudget = residentWithinBudget;
            Reason = reason ?? string.Empty;
        }

        public bool InstallWithinBudget { get; }
        public bool DownloadWithinBudget { get; }
        public bool ResidentWithinBudget { get; }
        public string Reason { get; }
        public bool IsWithinBudget => InstallWithinBudget && DownloadWithinBudget && ResidentWithinBudget;
    }

    /// <summary>
    /// 安装包和资源预算。正式构建流水线可把 Unity build report 的大小数据映射到该模型。
    /// </summary>
    public readonly struct BuildSizeBudget
    {
        public BuildSizeBudget(float maxInstallMegabytes, float maxDownloadMegabytes, float maxResidentMegabytes)
        {
            MaxInstallMegabytes = Math.Max(1f, maxInstallMegabytes);
            MaxDownloadMegabytes = Math.Max(1f, maxDownloadMegabytes);
            MaxResidentMegabytes = Math.Max(1f, maxResidentMegabytes);
        }

        public float MaxInstallMegabytes { get; }
        public float MaxDownloadMegabytes { get; }
        public float MaxResidentMegabytes { get; }

        public BuildSizeBudgetAssessment Assess(float installMegabytes, float downloadMegabytes, float residentMegabytes)
        {
            bool installOk = installMegabytes <= MaxInstallMegabytes;
            bool downloadOk = downloadMegabytes <= MaxDownloadMegabytes;
            bool residentOk = residentMegabytes <= MaxResidentMegabytes;
            string reason = installOk && downloadOk && residentOk
                ? "build size is within budget."
                : "build size budget exceeded.";

            return new BuildSizeBudgetAssessment(installOk, downloadOk, residentOk, reason);
        }
    }
}
