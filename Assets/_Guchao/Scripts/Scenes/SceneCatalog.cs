using System;
using System.Collections.Generic;
using GuchaoSportsChronicle.Rules;
using UnityEngine;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 首发场景枚举。枚举值必须稳定，后续服务端、回放和资源 manifest 都可用它做确定性索引。
    /// </summary>
    public enum SceneKind
    {
        PalaceCujuGround = 0,
        BambooForestCourt = 1,
        HarborBallCourt = 2,
        RiverTownDragonBoatBank = 3,
        DesertSilkRoadArena = 4,
        SnowfieldArcheryRange = 5,
        MountainTempleSteps = 6,
        FestivalLanternSquare = 7,
        RainyStoneTrack = 8,
        HighlandWindPlateau = 9,
        TeaGardenVolleyballYard = 10,
        AncientAcademyCourt = 11,
        MarshReedTrainingField = 12
    }

    /// <summary>
    /// 场景物理调校值。它描述环境触感和球路/跑动预览差异，但客户端不能用这些值直接改判罚。
    /// 若某项要进入真实规则计算，必须随 MatchCommand 或服务端环境快照提交，由规则层显式消费并复核。
    /// </summary>
    public readonly struct ScenePhysicsTuning
    {
        public ScenePhysicsTuning(
            float groundFriction,
            float ballElasticity,
            float airDrag,
            Vector3 prevailingWind,
            float footingVisualStability,
            float ballArcVisualScale,
            float runStepVisualScale)
        {
            GroundFriction = Mathf.Clamp(groundFriction, 0.3f, 1.4f);
            BallElasticity = Mathf.Clamp(ballElasticity, 0.25f, 1.25f);
            AirDrag = Mathf.Clamp(airDrag, 0f, 0.6f);
            PrevailingWind = Vector3.ClampMagnitude(prevailingWind, 1f);
            FootingVisualStability = Mathf.Clamp(footingVisualStability, 0.55f, 1.25f);
            BallArcVisualScale = Mathf.Clamp(ballArcVisualScale, 0.85f, 1.25f);
            RunStepVisualScale = Mathf.Clamp(runStepVisualScale, 0.9f, 1.18f);
        }

        public float GroundFriction { get; }
        public float BallElasticity { get; }
        public float AirDrag { get; }
        public Vector3 PrevailingWind { get; }
        public float FootingVisualStability { get; }
        public float BallArcVisualScale { get; }
        public float RunStepVisualScale { get; }

        public bool IsRuleReviewOnly => true;
        public bool DirectlyChangesOfficiating => false;
        public bool GrantsCompetitiveAdvantage => false;

        public string ToServerReviewPayload(SceneKind scene)
        {
            return string.Concat(
                "scene=", scene.ToString(),
                ";friction=", GroundFriction.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ";elasticity=", BallElasticity.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ";airDrag=", AirDrag.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ";wind=", PrevailingWind.x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ",", PrevailingWind.y.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),
                ",", PrevailingWind.z.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// 单场景资源体量估算。数值只用于预加载和卸载规划，不代表最终 Addressables 资源包大小。
    /// </summary>
    public readonly struct SceneResourceFootprint
    {
        public SceneResourceFootprint(string packId, int coreMegabytes, int optionalCosmeticMegabytes, int warmupMilliseconds)
        {
            PackId = packId ?? string.Empty;
            CoreMegabytes = Math.Max(1, coreMegabytes);
            OptionalCosmeticMegabytes = Math.Max(0, optionalCosmeticMegabytes);
            WarmupMilliseconds = Math.Max(0, warmupMilliseconds);
        }

        public string PackId { get; }
        public int CoreMegabytes { get; }
        public int OptionalCosmeticMegabytes { get; }
        public int WarmupMilliseconds { get; }
        public int TotalWithOptionalCosmetics => CoreMegabytes + OptionalCosmeticMegabytes;
    }

    /// <summary>
    /// 首发场景定义。竞技规则只读取 SceneKind 和服务端复核 payload；展示层可读取名称、物理表现和资源信息。
    /// </summary>
    public readonly struct SceneDefinition
    {
        public SceneDefinition(
            SceneKind kind,
            string displayName,
            SportKind primarySport,
            string additiveSceneAddress,
            ScenePhysicsTuning physics,
            SceneResourceFootprint resources)
        {
            Kind = kind;
            DisplayName = displayName ?? string.Empty;
            PrimarySport = primarySport;
            AdditiveSceneAddress = additiveSceneAddress ?? string.Empty;
            Physics = physics;
            Resources = resources;
        }

        public SceneKind Kind { get; }
        public string DisplayName { get; }
        public SportKind PrimarySport { get; }
        public string AdditiveSceneAddress { get; }
        public ScenePhysicsTuning Physics { get; }
        public SceneResourceFootprint Resources { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(DisplayName) && !string.IsNullOrWhiteSpace(AdditiveSceneAddress);
    }

    /// <summary>
    /// 场景目录。它用稳定表驱动首发 13 场景，避免 UI、资源调度和服务端复核各自维护一份名单。
    /// </summary>
    public sealed class SceneCatalog
    {
        private readonly Dictionary<SceneKind, SceneDefinition> scenes;
        private readonly List<SceneDefinition> orderedScenes;

        public SceneCatalog(IEnumerable<SceneDefinition> definitions)
        {
            scenes = new Dictionary<SceneKind, SceneDefinition>();
            orderedScenes = new List<SceneDefinition>();

            if (definitions == null)
            {
                return;
            }

            foreach (SceneDefinition definition in definitions)
            {
                if (!definition.IsValid || scenes.ContainsKey(definition.Kind))
                {
                    continue;
                }

                scenes.Add(definition.Kind, definition);
                orderedScenes.Add(definition);
            }
        }

        public int Count => orderedScenes.Count;
        public IReadOnlyList<SceneDefinition> OrderedScenes => orderedScenes;

        public bool TryGet(SceneKind kind, out SceneDefinition definition)
        {
            return scenes.TryGetValue(kind, out definition);
        }

        public SceneDefinition GetRequired(SceneKind kind)
        {
            if (!TryGet(kind, out SceneDefinition definition))
            {
                throw new InvalidOperationException("缺少场景配置：" + kind);
            }

            return definition;
        }

        public static SceneCatalog CreateLaunchCatalog()
        {
            return new SceneCatalog(new[]
            {
                Create(SceneKind.PalaceCujuGround, "宫苑蹴鞠场", SportKind.Football, 0.88f, 0.72f, 0.08f, new Vector3(0.12f, 0f, 0.02f), 1.02f, 1.00f, 1.00f, 74, 18, 320),
                Create(SceneKind.BambooForestCourt, "竹林轻羽场", SportKind.Basketball, 0.78f, 0.76f, 0.14f, new Vector3(0.28f, 0f, 0.08f), 0.96f, 1.05f, 1.04f, 82, 24, 360),
                Create(SceneKind.HarborBallCourt, "海港石坪场", SportKind.Basketball, 0.92f, 0.64f, 0.11f, new Vector3(-0.22f, 0f, 0.18f), 1.04f, 0.98f, 0.98f, 86, 26, 390),
                Create(SceneKind.RiverTownDragonBoatBank, "水乡竞渡岸", SportKind.TrackAndField, 0.69f, 0.58f, 0.18f, new Vector3(0.38f, 0f, -0.05f), 0.88f, 0.96f, 1.02f, 91, 30, 420),
                Create(SceneKind.DesertSilkRoadArena, "丝路沙海场", SportKind.Football, 0.61f, 0.52f, 0.24f, new Vector3(0.46f, 0f, 0.22f), 0.74f, 0.92f, 0.94f, 78, 28, 410),
                Create(SceneKind.SnowfieldArcheryRange, "雪原飞矢坪", SportKind.TrackAndField, 0.57f, 0.49f, 0.2f, new Vector3(-0.18f, 0f, 0.34f), 0.72f, 1.08f, 0.93f, 88, 32, 460),
                Create(SceneKind.MountainTempleSteps, "山寺阶台场", SportKind.Volleyball, 0.97f, 0.7f, 0.13f, new Vector3(0.08f, 0f, -0.26f), 1.08f, 1.03f, 0.97f, 84, 20, 380),
                Create(SceneKind.FestivalLanternSquare, "上元灯市场", SportKind.Basketball, 0.84f, 0.74f, 0.1f, new Vector3(0.05f, 0f, 0.12f), 1.00f, 1.10f, 1.03f, 93, 38, 520),
                Create(SceneKind.RainyStoneTrack, "雨巷青石道", SportKind.TrackAndField, 0.64f, 0.57f, 0.16f, new Vector3(-0.16f, 0f, 0.2f), 0.8f, 0.94f, 0.96f, 79, 22, 360),
                Create(SceneKind.HighlandWindPlateau, "高原猎风台", SportKind.Volleyball, 0.82f, 0.8f, 0.28f, new Vector3(0.62f, 0f, -0.1f), 0.92f, 1.12f, 1.01f, 81, 24, 400),
                Create(SceneKind.TeaGardenVolleyballYard, "茶园排球庭", SportKind.Volleyball, 0.9f, 0.77f, 0.12f, new Vector3(0.18f, 0f, 0.16f), 1.03f, 1.04f, 1.00f, 76, 21, 340),
                Create(SceneKind.AncientAcademyCourt, "书院方庭场", SportKind.Basketball, 0.94f, 0.68f, 0.07f, new Vector3(-0.06f, 0f, 0.04f), 1.1f, 1.00f, 0.99f, 72, 16, 300),
                Create(SceneKind.MarshReedTrainingField, "芦荡练习场", SportKind.Football, 0.66f, 0.55f, 0.19f, new Vector3(0.2f, 0f, -0.28f), 0.82f, 0.97f, 0.95f, 83, 25, 390)
            });
        }

        private static SceneDefinition Create(
            SceneKind kind,
            string displayName,
            SportKind sport,
            float friction,
            float elasticity,
            float airDrag,
            Vector3 wind,
            float footing,
            float ballArc,
            float runStep,
            int coreMb,
            int optionalMb,
            int warmupMs)
        {
            return new SceneDefinition(
                kind,
                displayName,
                sport,
                "Assets/_Guchao/Content/Scenes/" + kind + ".unity",
                new ScenePhysicsTuning(friction, elasticity, airDrag, wind, footing, ballArc, runStep),
                new SceneResourceFootprint("scene." + kind.ToString().ToLowerInvariant(), coreMb, optionalMb, warmupMs));
        }
    }
}
