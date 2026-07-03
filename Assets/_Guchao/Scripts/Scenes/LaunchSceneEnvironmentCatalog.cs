using System;
using System.Collections.Generic;
using UnityEngine;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 场景气流配置。气流只提供镜头、粒子、轨迹预览和服务端环境解释字段，不直接改变真实球路或判罚。
    /// </summary>
    public readonly struct SceneAirflowProfile
    {
        public SceneAirflowProfile(Vector3 direction, float strength01, string patternId)
        {
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            Strength01 = Mathf.Clamp01(strength01);
            PatternId = string.IsNullOrWhiteSpace(patternId) ? "still" : patternId.Trim();
        }

        public Vector3 Direction { get; }
        public float Strength01 { get; }
        public string PatternId { get; }
    }

    /// <summary>
    /// 场景视野配置。它描述可见距离、对比度和临时遮挡，用于表现层和回放解释，不进入竞技命中结论。
    /// </summary>
    public readonly struct SceneVisionProfile
    {
        public SceneVisionProfile(float visibilityMeters, float contrast01, bool hasTransientOccluders, string lightingMood)
        {
            VisibilityMeters = Mathf.Clamp(visibilityMeters, 8f, 120f);
            Contrast01 = Mathf.Clamp01(contrast01);
            HasTransientOccluders = hasTransientOccluders;
            LightingMood = string.IsNullOrWhiteSpace(lightingMood) ? "neutral" : lightingMood.Trim();
        }

        public float VisibilityMeters { get; }
        public float Contrast01 { get; }
        public bool HasTransientOccluders { get; }
        public string LightingMood { get; }
    }

    /// <summary>
    /// 地表表现配置。SlipRisk 只用于脚步、尘土、水花、鞋印等表现，不直接修改碰撞或真实速度。
    /// </summary>
    public readonly struct SceneSurfaceProfile
    {
        public SceneSurfaceProfile(string surfaceId, string displayName, string materialHint, float slipRisk01, bool leavesFootprints)
        {
            SurfaceId = string.IsNullOrWhiteSpace(surfaceId) ? "surface.unknown" : surfaceId.Trim();
            DisplayName = displayName ?? string.Empty;
            MaterialHint = string.IsNullOrWhiteSpace(materialHint) ? "packed-earth" : materialHint.Trim();
            SlipRisk01 = Mathf.Clamp01(slipRisk01);
            LeavesFootprints = leavesFootprints;
        }

        public string SurfaceId { get; }
        public string DisplayName { get; }
        public string MaterialHint { get; }
        public float SlipRisk01 { get; }
        public bool LeavesFootprints { get; }
    }

    /// <summary>
    /// 首发场景环境完整配置。字段覆盖摩擦、气流、视野、地表和异变标签，但始终保持表现层/解释层边界。
    /// </summary>
    public readonly struct LaunchSceneEnvironmentConfig
    {
        public LaunchSceneEnvironmentConfig(
            SceneKind kind,
            float frictionCoefficient,
            SceneAirflowProfile airflow,
            SceneVisionProfile vision,
            SceneSurfaceProfile surface,
            IReadOnlyList<string> mutationTags)
        {
            Kind = kind;
            FrictionCoefficient = Mathf.Clamp(frictionCoefficient, 0.3f, 1.4f);
            Airflow = airflow;
            Vision = vision;
            Surface = surface;
            MutationTags = mutationTags ?? Array.Empty<string>();
        }

        public SceneKind Kind { get; }
        public float FrictionCoefficient { get; }
        public SceneAirflowProfile Airflow { get; }
        public SceneVisionProfile Vision { get; }
        public SceneSurfaceProfile Surface { get; }
        public IReadOnlyList<string> MutationTags { get; }
        public bool DirectlyChangesOfficiating => false;
        public bool ChangesRealDisplacement => false;
        public bool IsPresentationOnly => true;
        public bool IsValid => !string.IsNullOrWhiteSpace(Surface.SurfaceId) && MutationTags.Count > 0;
    }

    /// <summary>
    /// 首发 13 场景的环境目录。集中维护完整环境参数，避免场景脚本、UI 和回放解释各写一份名单。
    /// </summary>
    public sealed class LaunchSceneEnvironmentCatalog
    {
        private readonly Dictionary<SceneKind, LaunchSceneEnvironmentConfig> configs;
        private readonly List<LaunchSceneEnvironmentConfig> orderedConfigs;

        public LaunchSceneEnvironmentCatalog(IEnumerable<LaunchSceneEnvironmentConfig> definitions)
        {
            configs = new Dictionary<SceneKind, LaunchSceneEnvironmentConfig>();
            orderedConfigs = new List<LaunchSceneEnvironmentConfig>();

            if (definitions == null)
            {
                return;
            }

            foreach (LaunchSceneEnvironmentConfig definition in definitions)
            {
                if (!definition.IsValid || configs.ContainsKey(definition.Kind))
                {
                    continue;
                }

                configs.Add(definition.Kind, definition);
                orderedConfigs.Add(definition);
            }
        }

        public int Count => orderedConfigs.Count;
        public IReadOnlyList<LaunchSceneEnvironmentConfig> OrderedConfigs => orderedConfigs;

        public bool TryGet(SceneKind kind, out LaunchSceneEnvironmentConfig config)
        {
            return configs.TryGetValue(kind, out config);
        }

        public LaunchSceneEnvironmentConfig GetRequired(SceneKind kind)
        {
            if (!TryGet(kind, out LaunchSceneEnvironmentConfig config))
            {
                throw new InvalidOperationException("缺少首发场景环境配置：" + kind);
            }

            return config;
        }

        public static LaunchSceneEnvironmentCatalog CreateDefault()
        {
            return new LaunchSceneEnvironmentCatalog(new[]
            {
                Create(SceneKind.PalaceCujuGround, 0.88f, new Vector3(0.12f, 0f, 0.02f), 0.10f, "courtyard-breeze", 82f, 0.78f, false, "warm-palace", "surface.packed-palace-clay", "压实宫苑土", "packed-clay", 0.18f, true, "crowd.wave", "lantern.shadow", "court.dust"),
                Create(SceneKind.BambooForestCourt, 0.78f, new Vector3(0.28f, 0f, 0.08f), 0.22f, "bamboo-crossflow", 56f, 0.66f, true, "green-filtered", "surface.bamboo-leaf-earth", "竹叶覆土", "leaf-earth", 0.32f, true, "leaf.whirl", "terrain.float-ripple", "light.dapple"),
                Create(SceneKind.HarborBallCourt, 0.92f, new Vector3(-0.22f, 0f, 0.18f), 0.20f, "sea-side-gust", 64f, 0.70f, true, "salt-mist", "surface.harbor-stone", "海港石坪", "wet-stone", 0.26f, false, "tidal.fog", "crosswind.gust", "crowd.wave"),
                Create(SceneKind.RiverTownDragonBoatBank, 0.69f, new Vector3(0.38f, 0f, -0.05f), 0.30f, "river-bank-draft", 48f, 0.58f, true, "water-haze", "surface.river-mud-bank", "水岸泥地", "river-mud", 0.48f, true, "mist.rain", "tidal.fog", "terrain.float-ripple"),
                Create(SceneKind.DesertSilkRoadArena, 0.61f, new Vector3(0.46f, 0f, 0.22f), 0.42f, "desert-shear", 44f, 0.52f, true, "sand-bright", "surface.silk-road-sand", "丝路细沙", "loose-sand", 0.54f, true, "sand.veil", "crosswind.gust", "heat.shimmer"),
                Create(SceneKind.SnowfieldArcheryRange, 0.57f, new Vector3(-0.18f, 0f, 0.34f), 0.34f, "snow-drift", 58f, 0.62f, true, "cold-glare", "surface.packed-snow", "压雪地", "packed-snow", 0.58f, true, "snow.light", "crosswind.gust", "ice.glint"),
                Create(SceneKind.MountainTempleSteps, 0.97f, new Vector3(0.08f, 0f, -0.26f), 0.21f, "valley-return", 68f, 0.76f, false, "temple-shadow", "surface.temple-stone-steps", "山寺石阶", "dry-stone", 0.20f, false, "bell.echo", "shadow.sweep", "altitude.haze"),
                Create(SceneKind.FestivalLanternSquare, 0.84f, new Vector3(0.05f, 0f, 0.12f), 0.14f, "crowd-warm-current", 42f, 0.60f, true, "lantern-night", "surface.market-flagstone", "灯市方砖", "flagstone", 0.24f, false, "lantern.shadow", "crowd.wave", "spark.drift"),
                Create(SceneKind.RainyStoneTrack, 0.64f, new Vector3(-0.16f, 0f, 0.2f), 0.26f, "alley-rainflow", 36f, 0.50f, true, "rain-low", "surface.rainy-blue-stone", "雨巷青石", "wet-stone", 0.62f, false, "mist.rain", "water.reflection", "shadow.sweep"),
                Create(SceneKind.HighlandWindPlateau, 0.82f, new Vector3(0.62f, 0f, -0.1f), 0.52f, "plateau-jet", 74f, 0.72f, false, "thin-air", "surface.highland-gravel", "高原砂砾", "gravel", 0.30f, true, "crosswind.gust", "altitude.haze", "grass.roll"),
                Create(SceneKind.TeaGardenVolleyballYard, 0.90f, new Vector3(0.18f, 0f, 0.16f), 0.18f, "tea-slope-breeze", 60f, 0.74f, true, "soft-green", "surface.tea-garden-soil", "茶园缓坡土", "garden-soil", 0.28f, true, "leaf.whirl", "mist.rain", "insect.chorus"),
                Create(SceneKind.AncientAcademyCourt, 0.94f, new Vector3(-0.06f, 0f, 0.04f), 0.08f, "academy-calm", 78f, 0.82f, false, "paper-bright", "surface.academy-packed-earth", "书院硬土", "packed-earth", 0.16f, true, "lantern.shadow", "paper.flutter", "bell.echo"),
                Create(SceneKind.MarshReedTrainingField, 0.66f, new Vector3(0.2f, 0f, -0.28f), 0.32f, "reed-swirl", 46f, 0.56f, true, "marsh-haze", "surface.marsh-reed-mud", "芦荡湿泥", "marsh-mud", 0.52f, true, "terrain.float-ripple", "mist.rain", "reed.sway")
            });
        }

        private static LaunchSceneEnvironmentConfig Create(
            SceneKind kind,
            float friction,
            Vector3 airflowDirection,
            float airflowStrength,
            string airflowPattern,
            float visibilityMeters,
            float contrast,
            bool hasOccluders,
            string lightingMood,
            string surfaceId,
            string surfaceName,
            string materialHint,
            float slipRisk,
            bool leavesFootprints,
            params string[] mutationTags)
        {
            return new LaunchSceneEnvironmentConfig(
                kind,
                friction,
                new SceneAirflowProfile(airflowDirection, airflowStrength, airflowPattern),
                new SceneVisionProfile(visibilityMeters, contrast, hasOccluders, lightingMood),
                new SceneSurfaceProfile(surfaceId, surfaceName, materialHint, slipRisk, leavesFootprints),
                mutationTags);
        }
    }
}
