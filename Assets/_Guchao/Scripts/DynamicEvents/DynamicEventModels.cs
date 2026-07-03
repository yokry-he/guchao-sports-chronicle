using System;
using System.Collections.Generic;
using GuchaoSportsChronicle.Scenes;
using UnityEngine;

namespace GuchaoSportsChronicle.DynamicEvents
{
    /// <summary>
    /// 动态异变事件类型。它们只描述表现或服务端可复核环境输入，不承载判罚结论。
    /// </summary>
    public enum DynamicEventKind
    {
        MistRainShower = 0,
        CrosswindGust = 1,
        MarketCrowdWave = 2,
        LanternShadowSweep = 3,
        TerrainFloatRipple = 4,
        DriftingSnowLight = 5,
        SandVeil = 6,
        TidalFogBank = 7,
        BambooLeafWhirl = 8
    }

    /// <summary>
    /// 竞技影响标记。Subagent_C 当前只允许 None；保留枚举是为了让测试和后续审计能明确拒绝数值优势。
    /// </summary>
    public enum CompetitiveEffect
    {
        None = 0
    }

    /// <summary>
    /// 动态事件定义。RuleReviewKey 仅用于形成可记录 payload，不能在客户端直接触发计分、犯规或位移修正。
    /// </summary>
    public readonly struct DynamicEventDefinition
    {
        public DynamicEventDefinition(
            DynamicEventKind kind,
            string eventId,
            string displayName,
            float durationSeconds,
            float visualIntensity,
            Vector3 environmentalVector,
            string ruleReviewKey,
            IReadOnlyList<SceneKind> allowedScenes)
        {
            Kind = kind;
            EventId = eventId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            DurationSeconds = Mathf.Clamp(durationSeconds, 1f, 45f);
            VisualIntensity = Mathf.Clamp01(visualIntensity);
            EnvironmentalVector = Vector3.ClampMagnitude(environmentalVector, 1f);
            RuleReviewKey = ruleReviewKey ?? string.Empty;
            AllowedScenes = allowedScenes ?? Array.Empty<SceneKind>();
        }

        public DynamicEventKind Kind { get; }
        public string EventId { get; }
        public string DisplayName { get; }
        public float DurationSeconds { get; }
        public float VisualIntensity { get; }
        public Vector3 EnvironmentalVector { get; }
        public string RuleReviewKey { get; }
        public IReadOnlyList<SceneKind> AllowedScenes { get; }
        public CompetitiveEffect CompetitiveEffect => CompetitiveEffect.None;
        public bool DirectlyChangesOfficiating => false;
        public bool ChangesRealDisplacement => false;
        public bool RequiresServerReview => !string.IsNullOrWhiteSpace(RuleReviewKey);
        public bool IsValid => !string.IsNullOrWhiteSpace(EventId) && !string.IsNullOrWhiteSpace(DisplayName);

        public bool Allows(SceneKind scene)
        {
            if (AllowedScenes.Count == 0)
            {
                return true;
            }

            for (int i = 0; i < AllowedScenes.Count; i++)
            {
                if (AllowedScenes[i] == scene)
                {
                    return true;
                }
            }

            return false;
        }

        public string BuildReviewPayload(SceneKind scene, int frameIndex)
        {
            return string.Concat(
                "event=", EventId,
                ";kind=", Kind.ToString(),
                ";scene=", scene.ToString(),
                ";frame=", Math.Max(0, frameIndex).ToString(System.Globalization.CultureInfo.InvariantCulture),
                ";reviewKey=", RuleReviewKey);
        }
    }

    /// <summary>
    /// 一次确定性事件滚动结果。DeterministicToken 应进入回放或服务端日志，便于复核客户端看到的环境事件。
    /// </summary>
    public readonly struct DynamicEventRoll
    {
        public DynamicEventRoll(DynamicEventDefinition definition, int frameIndex, int matchSeed, string deterministicToken)
        {
            Definition = definition;
            FrameIndex = Math.Max(0, frameIndex);
            MatchSeed = matchSeed;
            DeterministicToken = deterministicToken ?? string.Empty;
        }

        public DynamicEventDefinition Definition { get; }
        public int FrameIndex { get; }
        public int MatchSeed { get; }
        public string DeterministicToken { get; }
        public bool IsRuleSafe => !Definition.DirectlyChangesOfficiating && Definition.CompetitiveEffect == CompetitiveEffect.None;
    }

    /// <summary>
    /// 首发动态事件牌组。集中维护事件列表，避免各场景脚本自行随机生成不可复核输入。
    /// </summary>
    public sealed class DynamicEventDeck
    {
        private readonly List<DynamicEventDefinition> events;
        private readonly Dictionary<DynamicEventKind, DynamicEventDefinition> eventsByKind;

        public DynamicEventDeck(IEnumerable<DynamicEventDefinition> definitions)
        {
            events = new List<DynamicEventDefinition>();
            eventsByKind = new Dictionary<DynamicEventKind, DynamicEventDefinition>();

            if (definitions == null)
            {
                return;
            }

            foreach (DynamicEventDefinition definition in definitions)
            {
                if (!definition.IsValid || eventsByKind.ContainsKey(definition.Kind))
                {
                    continue;
                }

                events.Add(definition);
                eventsByKind.Add(definition.Kind, definition);
            }
        }

        public int Count => events.Count;

        public DynamicEventDefinition GetAt(int index)
        {
            if (index < 0 || index >= events.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return events[index];
        }

        public DynamicEventDefinition GetRequired(DynamicEventKind kind)
        {
            if (!eventsByKind.TryGetValue(kind, out DynamicEventDefinition definition))
            {
                throw new InvalidOperationException("缺少动态事件配置：" + kind);
            }

            return definition;
        }

        public IReadOnlyList<DynamicEventDefinition> GetAllowed(SceneKind scene)
        {
            List<DynamicEventDefinition> allowed = new();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Allows(scene))
                {
                    allowed.Add(events[i]);
                }
            }

            return allowed;
        }

        public static DynamicEventDeck CreateLaunchDeck()
        {
            return new DynamicEventDeck(new[]
            {
                Create(DynamicEventKind.MistRainShower, "weather.mist_rain", "薄雨入场", 18f, 0.48f, new Vector3(0.04f, -0.12f, 0.08f), "weather:mist_rain", SceneKind.RainyStoneTrack, SceneKind.RiverTownDragonBoatBank, SceneKind.MarshReedTrainingField),
                Create(DynamicEventKind.CrosswindGust, "weather.crosswind_gust", "横风突起", 12f, 0.58f, new Vector3(0.62f, 0f, -0.18f), "weather:crosswind", SceneKind.HighlandWindPlateau, SceneKind.DesertSilkRoadArena, SceneKind.HarborBallCourt),
                Create(DynamicEventKind.MarketCrowdWave, "npc.market_crowd_wave", "市集人潮涌动", 10f, 0.44f, new Vector3(0f, 0f, 0f), "npc:crowd_visibility", SceneKind.FestivalLanternSquare, SceneKind.HarborBallCourt, SceneKind.PalaceCujuGround),
                Create(DynamicEventKind.LanternShadowSweep, "light.lantern_shadow", "灯影扫场", 14f, 0.62f, new Vector3(0f, 0f, 0f), "light:visibility_shadow", SceneKind.FestivalLanternSquare, SceneKind.AncientAcademyCourt, SceneKind.PalaceCujuGround),
                Create(DynamicEventKind.TerrainFloatRipple, "terrain.float_ripple", "地表浮纹", 9f, 0.5f, new Vector3(0f, 0.08f, 0f), "terrain:visual_float", SceneKind.RiverTownDragonBoatBank, SceneKind.MarshReedTrainingField, SceneKind.BambooForestCourt),
                Create(DynamicEventKind.DriftingSnowLight, "weather.drifting_snow", "雪光飘移", 16f, 0.55f, new Vector3(-0.18f, -0.08f, 0.28f), "weather:snow_light", SceneKind.SnowfieldArcheryRange),
                Create(DynamicEventKind.SandVeil, "weather.sand_veil", "沙幕掠场", 13f, 0.64f, new Vector3(0.42f, 0f, 0.26f), "weather:sand_visibility", SceneKind.DesertSilkRoadArena),
                Create(DynamicEventKind.TidalFogBank, "weather.tidal_fog", "潮雾漫岸", 20f, 0.46f, new Vector3(-0.08f, 0f, 0.18f), "weather:fog_visibility", SceneKind.HarborBallCourt, SceneKind.RiverTownDragonBoatBank),
                Create(DynamicEventKind.BambooLeafWhirl, "weather.bamboo_leaf", "竹叶回旋", 11f, 0.42f, new Vector3(0.24f, 0f, 0.12f), "weather:leaf_motion", SceneKind.BambooForestCourt, SceneKind.TeaGardenVolleyballYard)
            });
        }

        private static DynamicEventDefinition Create(
            DynamicEventKind kind,
            string eventId,
            string displayName,
            float durationSeconds,
            float visualIntensity,
            Vector3 environmentalVector,
            string ruleReviewKey,
            params SceneKind[] allowedScenes)
        {
            return new DynamicEventDefinition(kind, eventId, displayName, durationSeconds, visualIntensity, environmentalVector, ruleReviewKey, allowedScenes);
        }
    }
}
