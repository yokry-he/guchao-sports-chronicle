using System;
using UnityEngine;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 单个画质档位的表现层配置。所有字段只服务渲染、特效和资源节奏，不能用于规则、命中、移动或结算。
    /// </summary>
    public readonly struct QualityTierProfile
    {
        public QualityTierProfile(
            PerformanceTier tier,
            int targetFrameRate,
            float renderScale,
            int textureQualityLimit,
            float shadowDistanceMeters,
            int particleBudget,
            bool enablePostProcessing,
            bool allowBackgroundDownloads)
        {
            Tier = tier;
            TargetFrameRate = Mathf.Clamp(targetFrameRate, 24, 120);
            RenderScale = Mathf.Clamp(renderScale, 0.5f, 1.5f);
            TextureQualityLimit = Math.Max(0, textureQualityLimit);
            ShadowDistanceMeters = Mathf.Max(0f, shadowDistanceMeters);
            ParticleBudget = Math.Max(0, particleBudget);
            EnablePostProcessing = enablePostProcessing;
            AllowBackgroundDownloads = allowBackgroundDownloads;
        }

        public PerformanceTier Tier { get; }
        public int TargetFrameRate { get; }
        public float RenderScale { get; }
        public int TextureQualityLimit { get; }
        public float ShadowDistanceMeters { get; }
        public int ParticleBudget { get; }
        public bool EnablePostProcessing { get; }
        public bool AllowBackgroundDownloads { get; }
        public bool AffectsCompetitiveRules => false;
    }

    /// <summary>
    /// 三档画质目录。项目启动层可将其映射到 Unity QualitySettings、URP Asset 或自研渲染配置。
    /// </summary>
    public readonly struct QualityTierCatalog
    {
        public QualityTierCatalog(QualityTierProfile low, QualityTierProfile balanced, QualityTierProfile high)
        {
            Low = low.Tier == PerformanceTier.Low ? low : throw new ArgumentException("Low profile tier mismatch.", nameof(low));
            Balanced = balanced.Tier == PerformanceTier.Balanced ? balanced : throw new ArgumentException("Balanced profile tier mismatch.", nameof(balanced));
            High = high.Tier == PerformanceTier.High ? high : throw new ArgumentException("High profile tier mismatch.", nameof(high));
        }

        public QualityTierProfile Low { get; }
        public QualityTierProfile Balanced { get; }
        public QualityTierProfile High { get; }

        public QualityTierProfile Get(PerformanceTier tier)
        {
            return tier switch
            {
                PerformanceTier.Low => Low,
                PerformanceTier.Balanced => Balanced,
                PerformanceTier.High => High,
                _ => Balanced
            };
        }

        public static QualityTierCatalog MobileDefault => new(
            low: new QualityTierProfile(
                PerformanceTier.Low,
                targetFrameRate: 30,
                renderScale: 0.78f,
                textureQualityLimit: 2,
                shadowDistanceMeters: 18f,
                particleBudget: 350,
                enablePostProcessing: false,
                allowBackgroundDownloads: false),
            balanced: new QualityTierProfile(
                PerformanceTier.Balanced,
                targetFrameRate: 45,
                renderScale: 0.95f,
                textureQualityLimit: 1,
                shadowDistanceMeters: 32f,
                particleBudget: 700,
                enablePostProcessing: true,
                allowBackgroundDownloads: true),
            high: new QualityTierProfile(
                PerformanceTier.High,
                targetFrameRate: 60,
                renderScale: 1.1f,
                textureQualityLimit: 0,
                shadowDistanceMeters: 50f,
                particleBudget: 1100,
                enablePostProcessing: true,
                allowBackgroundDownloads: true));
    }

    /// <summary>
    /// 画质自动选择输入。启动层可从 SystemInfo、平台 SDK 和用户设置转换到这个纯数据结构。
    /// </summary>
    public readonly struct DeviceQualitySignals
    {
        public DeviceQualitySignals(
            int systemMemoryMegabytes,
            int graphicsMemoryMegabytes,
            int processorCount,
            bool supportsGpuInstancing,
            DeviceThermalState thermalState,
            PerformanceTier? userPreferredTier)
        {
            SystemMemoryMegabytes = Math.Max(0, systemMemoryMegabytes);
            GraphicsMemoryMegabytes = Math.Max(0, graphicsMemoryMegabytes);
            ProcessorCount = Math.Max(1, processorCount);
            SupportsGpuInstancing = supportsGpuInstancing;
            ThermalState = thermalState;
            UserPreferredTier = userPreferredTier;
        }

        public int SystemMemoryMegabytes { get; }
        public int GraphicsMemoryMegabytes { get; }
        public int ProcessorCount { get; }
        public bool SupportsGpuInstancing { get; }
        public DeviceThermalState ThermalState { get; }
        public PerformanceTier? UserPreferredTier { get; }
    }

    public readonly struct QualityTierSelectionResult
    {
        public QualityTierSelectionResult(PerformanceTier selectedTier, QualityTierProfile profile, string reason)
        {
            SelectedTier = selectedTier;
            Profile = profile;
            Reason = reason ?? string.Empty;
        }

        public PerformanceTier SelectedTier { get; }
        public QualityTierProfile Profile { get; }
        public string Reason { get; }
    }

    /// <summary>
    /// 三档画质自动选择器。它只输出推荐档位，实际应用时仍应由平台启动层统一写入引擎设置。
    /// </summary>
    public sealed class QualityTierAutoSelector
    {
        private readonly QualityTierCatalog catalog;

        public QualityTierAutoSelector(QualityTierCatalog catalog)
        {
            this.catalog = catalog;
        }

        public QualityTierSelectionResult Select(DeviceQualitySignals signals)
        {
            PerformanceTier selectedTier;
            string reason;

            if (signals.UserPreferredTier.HasValue)
            {
                selectedTier = CapByThermalState(signals.UserPreferredTier.Value, signals.ThermalState);
                reason = "使用玩家画质偏好，并根据当前热状态做上限保护。";
            }
            else if (signals.ThermalState == DeviceThermalState.Critical ||
                     signals.SystemMemoryMegabytes <= 3072 ||
                     signals.GraphicsMemoryMegabytes <= 1024 ||
                     signals.ProcessorCount <= 4 ||
                     !signals.SupportsGpuInstancing)
            {
                selectedTier = PerformanceTier.Low;
                reason = "设备内存、GPU、核心数或热状态偏低，自动选择低档。";
            }
            else if (signals.SystemMemoryMegabytes >= 6144 &&
                     signals.GraphicsMemoryMegabytes >= 2048 &&
                     signals.ProcessorCount >= 6 &&
                     signals.ThermalState <= DeviceThermalState.Fair)
            {
                selectedTier = PerformanceTier.High;
                reason = "设备余量充足且热状态稳定，自动选择高档。";
            }
            else
            {
                selectedTier = PerformanceTier.Balanced;
                reason = "设备能力适中，自动选择均衡档。";
            }

            QualityTierProfile profile = catalog.Get(selectedTier);
            return new QualityTierSelectionResult(selectedTier, profile, reason);
        }

        private static PerformanceTier CapByThermalState(PerformanceTier requestedTier, DeviceThermalState thermalState)
        {
            if (thermalState == DeviceThermalState.Critical)
            {
                return PerformanceTier.Low;
            }

            if (thermalState == DeviceThermalState.Serious && requestedTier == PerformanceTier.High)
            {
                return PerformanceTier.Balanced;
            }

            return requestedTier;
        }
    }
}
