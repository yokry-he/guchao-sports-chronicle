using System;
using System.Globalization;
using UnityEngine;

namespace GuchaoSportsChronicle.Match
{
    /// <summary>
    /// 首发对战模式。它只描述对手来源，不改变任何运动规则或竞技数值。
    /// </summary>
    public enum MatchMode
    {
        HumanVsAI = 0,
        HumanVsPlayer = 1
    }

    /// <summary>
    /// 对局权威来源。LocalPreview 只能用于离线表现和输入预览，正式结论必须等待 ServerAuthoritative。
    /// </summary>
    public enum MatchAuthorityMode
    {
        ServerAuthoritative = 0,
        LocalPreview = 1
    }

    /// <summary>
    /// 当前骨架支持的确认指令类型。后续新增运动专项指令时只能追加，不应复用旧值。
    /// </summary>
    public enum MatchCommandKind
    {
        MovePlan = 0,
        ShootPlan = 1,
        PassPlan = 2,
        ServePlan = 3,
        StartRun = 4
    }

    /// <summary>
    /// 对局镜头意图。第一人称用于锁定当前操控者，第三人称用于规划预览和观战视角。
    /// </summary>
    public enum MatchCameraMode
    {
        FirstPersonLocked = 0,
        ThirdPersonPreview = 1
    }

    /// <summary>
    /// 玩家点击确认后的对局意图。客户端只提交意图，服务端需要按真实运动规则重新复核。
    /// </summary>
    public readonly struct MatchCommand
    {
        public MatchCommand(
            string commandId,
            string actorId,
            int frameIndex,
            MatchCommandKind kind,
            Vector3 startWorld,
            Vector3 targetWorld,
            double planningSeconds)
        {
            CommandId = commandId ?? string.Empty;
            ActorId = actorId ?? string.Empty;
            FrameIndex = Math.Max(0, frameIndex);
            Kind = kind;
            StartWorld = startWorld;
            TargetWorld = targetWorld;
            PlanningSeconds = Math.Max(0d, planningSeconds);
        }

        public string CommandId { get; }
        public string ActorId { get; }
        public int FrameIndex { get; }
        public MatchCommandKind Kind { get; }
        public Vector3 StartWorld { get; }
        public Vector3 TargetWorld { get; }
        public double PlanningSeconds { get; }
        public bool IsConfirmedIntent => !string.IsNullOrWhiteSpace(CommandId) && !string.IsNullOrWhiteSpace(ActorId);

        public string ToDeterministicPayload()
        {
            return string.Join("|",
                CommandId,
                ActorId,
                FrameIndex.ToString(CultureInfo.InvariantCulture),
                ((int)Kind).ToString(CultureInfo.InvariantCulture),
                FormatVector(StartWorld),
                FormatVector(TargetWorld),
                PlanningSeconds.ToString("0.000", CultureInfo.InvariantCulture));
        }

        private static string FormatVector(Vector3 value)
        {
            return string.Join(",",
                value.x.ToString("0.000", CultureInfo.InvariantCulture),
                value.y.ToString("0.000", CultureInfo.InvariantCulture),
                value.z.ToString("0.000", CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// 对局状态快照。该结构面向同步和回放，字段必须保持确定性和可序列化。
    /// </summary>
    public readonly struct MatchStateSnapshot
    {
        public MatchStateSnapshot(
            string matchId,
            Rules.SportKind sport,
            int frameIndex,
            double elapsedSeconds,
            int scoreHome,
            int scoreAway,
            string phase)
        {
            MatchId = matchId ?? string.Empty;
            Sport = sport;
            FrameIndex = Math.Max(0, frameIndex);
            ElapsedSeconds = Math.Max(0d, elapsedSeconds);
            ScoreHome = Math.Max(0, scoreHome);
            ScoreAway = Math.Max(0, scoreAway);
            Phase = phase ?? string.Empty;
        }

        public string MatchId { get; }
        public Rules.SportKind Sport { get; }
        public int FrameIndex { get; }
        public double ElapsedSeconds { get; }
        public int ScoreHome { get; }
        public int ScoreAway { get; }
        public string Phase { get; }

        public string ToDeterministicPayload()
        {
            return string.Join("|",
                MatchId,
                ((int)Sport).ToString(CultureInfo.InvariantCulture),
                FrameIndex.ToString(CultureInfo.InvariantCulture),
                ElapsedSeconds.ToString("0.000", CultureInfo.InvariantCulture),
                ScoreHome.ToString(CultureInfo.InvariantCulture),
                ScoreAway.ToString(CultureInfo.InvariantCulture),
                Phase);
        }
    }

    /// <summary>
    /// 合规体能夸张配置。它只允许表现层调整动画曲线，不能改变真实判罚、位移或体能数值。
    /// </summary>
    public readonly struct AthleticPresentationProfile
    {
        public AthleticPresentationProfile(float hangTimeVisualScale, float jumpArcVisualScale, float speedLineIntensity, float motionSmoothing)
        {
            HangTimeVisualScale = Mathf.Clamp(hangTimeVisualScale, 1f, 1.35f);
            JumpArcVisualScale = Mathf.Clamp(jumpArcVisualScale, 1f, 1.3f);
            SpeedLineIntensity = Mathf.Clamp01(speedLineIntensity);
            MotionSmoothing = Mathf.Clamp01(motionSmoothing);
        }

        public float HangTimeVisualScale { get; }
        public float JumpArcVisualScale { get; }
        public float SpeedLineIntensity { get; }
        public float MotionSmoothing { get; }
        public bool AffectsCompetitiveStats => false;

        public static AthleticPresentationProfile MobileDefault => new(1.18f, 1.12f, 0.35f, 0.8f);
    }
}
