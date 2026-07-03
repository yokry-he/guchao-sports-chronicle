using System;
using System.Collections.Generic;
using GuchaoSportsChronicle.DynamicEvents;
using UnityEngine;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 动态事件对场景表现参数的临时 delta。它只能影响视觉、音频、镜头和解释 payload，不能改规则结论。
    /// </summary>
    public readonly struct DynamicEventSceneParameterDelta
    {
        public DynamicEventSceneParameterDelta(
            DynamicEventKind kind,
            float frictionVisualDelta,
            float airflowVisualDelta,
            float visibilityMetersDelta,
            float surfaceEffectIntensity01,
            IReadOnlyList<string> explainableParameterKeys)
        {
            Kind = kind;
            FrictionVisualDelta = Mathf.Clamp(frictionVisualDelta, -0.35f, 0.35f);
            AirflowVisualDelta = Mathf.Clamp(airflowVisualDelta, -0.6f, 0.6f);
            VisibilityMetersDelta = Mathf.Clamp(visibilityMetersDelta, -45f, 30f);
            SurfaceEffectIntensity01 = Mathf.Clamp01(surfaceEffectIntensity01);
            ExplainableParameterKeys = explainableParameterKeys ?? Array.Empty<string>();
        }

        public DynamicEventKind Kind { get; }
        public float FrictionVisualDelta { get; }
        public float AirflowVisualDelta { get; }
        public float VisibilityMetersDelta { get; }
        public float SurfaceEffectIntensity01 { get; }
        public IReadOnlyList<string> ExplainableParameterKeys { get; }
        public bool ChangesOfficiating => false;
        public bool ChangesRealDisplacement => false;
        public bool GrantsCompetitiveAdvantage => false;
        public bool IsPresentationOnly => true;

        public string BuildExplanation(SceneKind scene)
        {
            return string.Concat(
                "scene=", scene.ToString(),
                ";event=", Kind.ToString(),
                ";frictionVisualDelta=", FrictionVisualDelta.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ";airflowVisualDelta=", AirflowVisualDelta.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ";visibilityMetersDelta=", VisibilityMetersDelta.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// 首发动态事件表现参数目录。动态事件定义仍在 DynamicEventDeck，delta 目录只补充可解释的场景参数变化。
    /// </summary>
    public sealed class DynamicEventSceneParameterCatalog
    {
        private readonly Dictionary<DynamicEventKind, DynamicEventSceneParameterDelta> deltas;
        private readonly List<DynamicEventSceneParameterDelta> orderedDeltas;

        public DynamicEventSceneParameterCatalog(IEnumerable<DynamicEventSceneParameterDelta> definitions)
        {
            deltas = new Dictionary<DynamicEventKind, DynamicEventSceneParameterDelta>();
            orderedDeltas = new List<DynamicEventSceneParameterDelta>();

            if (definitions == null)
            {
                return;
            }

            foreach (DynamicEventSceneParameterDelta definition in definitions)
            {
                if (definition.ExplainableParameterKeys.Count == 0 || deltas.ContainsKey(definition.Kind))
                {
                    continue;
                }

                deltas.Add(definition.Kind, definition);
                orderedDeltas.Add(definition);
            }
        }

        public int Count => orderedDeltas.Count;
        public IReadOnlyList<DynamicEventSceneParameterDelta> OrderedDeltas => orderedDeltas;

        public DynamicEventSceneParameterDelta GetRequired(DynamicEventKind kind)
        {
            if (!deltas.TryGetValue(kind, out DynamicEventSceneParameterDelta delta))
            {
                throw new InvalidOperationException("缺少动态异变场景参数 delta：" + kind);
            }

            return delta;
        }

        public static DynamicEventSceneParameterCatalog CreateLaunchDefault()
        {
            return new DynamicEventSceneParameterCatalog(new[]
            {
                Create(DynamicEventKind.MistRainShower, -0.08f, 0.04f, -12f, 0.68f, "vision.visibilityMeters", "surface.wetness", "audio.rainBed"),
                Create(DynamicEventKind.CrosswindGust, 0f, 0.34f, -4f, 0.32f, "airflow.strength", "particles.windRibbon", "camera.microSway"),
                Create(DynamicEventKind.MarketCrowdWave, 0f, 0.02f, -8f, 0.46f, "vision.transientOccluders", "audio.crowdSwell", "npc.edgeMotion"),
                Create(DynamicEventKind.LanternShadowSweep, 0f, 0f, -10f, 0.54f, "vision.contrast", "lighting.shadowSweep", "camera.exposureHint"),
                Create(DynamicEventKind.TerrainFloatRipple, -0.03f, 0f, 0f, 0.72f, "surface.rippleIntensity", "particles.groundMotif", "audio.lowPulse"),
                Create(DynamicEventKind.DriftingSnowLight, -0.06f, 0.12f, -14f, 0.64f, "vision.coldGlare", "particles.snowDrift", "surface.snowTrace"),
                Create(DynamicEventKind.SandVeil, -0.10f, 0.28f, -22f, 0.76f, "vision.sandVeil", "airflow.shear", "surface.dustTrail"),
                Create(DynamicEventKind.TidalFogBank, -0.02f, 0.08f, -18f, 0.60f, "vision.fogBank", "surface.saltMist", "audio.harborMuffle"),
                Create(DynamicEventKind.BambooLeafWhirl, -0.01f, 0.16f, -6f, 0.50f, "airflow.leafWhirl", "particles.bambooLeaves", "vision.dappleShift")
            });
        }

        private static DynamicEventSceneParameterDelta Create(
            DynamicEventKind kind,
            float frictionVisualDelta,
            float airflowVisualDelta,
            float visibilityMetersDelta,
            float surfaceEffectIntensity,
            params string[] explainableKeys)
        {
            return new DynamicEventSceneParameterDelta(
                kind,
                frictionVisualDelta,
                airflowVisualDelta,
                visibilityMetersDelta,
                surfaceEffectIntensity,
                explainableKeys);
        }
    }
}
