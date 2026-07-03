using System;
using GuchaoSportsChronicle.Framework;
using UnityEngine;

namespace GuchaoSportsChronicle.Audio
{
    public enum AudioCueLayer
    {
        UI = 0,
        Ambient = 1,
        Cosmetic = 2,
        MatchCritical = 3
    }

    /// <summary>
    /// 表现层特效预算。降档只能减少粒子、可选外观和并发音效，不能隐藏关键比赛信息或改变公平参数。
    /// </summary>
    public readonly struct PresentationEffectBudget
    {
        public PresentationEffectBudget(
            PerformanceTier tier,
            float particleDensityScale,
            int optionalCosmeticEffectLimit,
            int audioPolyphonyLimit,
            bool preservesCriticalMatchInformation)
        {
            Tier = tier;
            ParticleDensityScale = Mathf.Clamp01(particleDensityScale);
            OptionalCosmeticEffectLimit = Math.Max(0, optionalCosmeticEffectLimit);
            AudioPolyphonyLimit = Math.Max(1, audioPolyphonyLimit);
            PreservesCriticalMatchInformation = preservesCriticalMatchInformation;
        }

        public PerformanceTier Tier { get; }
        public float ParticleDensityScale { get; }
        public int OptionalCosmeticEffectLimit { get; }
        public int AudioPolyphonyLimit { get; }
        public bool PreservesCriticalMatchInformation { get; }
        public bool AffectsCompetitiveStats => false;

        public static PresentationEffectBudget ForTier(PerformanceTier tier)
        {
            return tier switch
            {
                PerformanceTier.Low => new PresentationEffectBudget(tier, 0.35f, 1, 6, true),
                PerformanceTier.Balanced => new PresentationEffectBudget(tier, 0.7f, 3, 10, true),
                _ => new PresentationEffectBudget(PerformanceTier.High, 1f, 6, 16, true)
            };
        }

        public PresentationEffectBudget ReduceForTier(PerformanceTier targetTier)
        {
            PresentationEffectBudget target = ForTier(targetTier);
            return new PresentationEffectBudget(
                target.Tier,
                Math.Min(ParticleDensityScale, target.ParticleDensityScale),
                Math.Min(OptionalCosmeticEffectLimit, target.OptionalCosmeticEffectLimit),
                Math.Min(AudioPolyphonyLimit, target.AudioPolyphonyLimit),
                PreservesCriticalMatchInformation && target.PreservesCriticalMatchInformation);
        }
    }

    /// <summary>
    /// 音效定义。非关键层级默认不能压低 MatchCritical 声音，避免提示音被 UI 或外观音效盖住。
    /// </summary>
    public readonly struct AudioCueDefinition
    {
        public AudioCueDefinition(string cueId, string displayName, AudioCueLayer layer, string assetKey, bool canDuckCriticalMatchCues)
        {
            CueId = cueId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Layer = layer;
            AssetKey = assetKey ?? string.Empty;
            CanDuckCriticalMatchCues = layer == AudioCueLayer.MatchCritical && canDuckCriticalMatchCues;
        }

        public string CueId { get; }
        public string DisplayName { get; }
        public AudioCueLayer Layer { get; }
        public string AssetKey { get; }
        public bool CanDuckCriticalMatchCues { get; }
        public bool AffectsCompetitiveStats => false;
        public bool IsValid => !string.IsNullOrWhiteSpace(CueId) && !string.IsNullOrWhiteSpace(AssetKey);
    }
}
