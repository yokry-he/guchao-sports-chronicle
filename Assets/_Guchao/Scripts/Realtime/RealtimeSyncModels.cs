using System;
using System.Text;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Rules;

namespace GuchaoSportsChronicle.Realtime
{
    /// <summary>
    /// 实时同步配置。客户端按固定 tick 提交确认意图，服务端按同一帧序复核并广播权威快照。
    /// </summary>
    public readonly struct RealtimeSyncConfig
    {
        public RealtimeSyncConfig(int tickRate, int inputDelayFrames, int checksumIntervalFrames, MatchAuthorityMode authorityMode)
        {
            TickRate = Math.Max(10, tickRate);
            InputDelayFrames = Math.Max(0, inputDelayFrames);
            ChecksumIntervalFrames = Math.Max(1, checksumIntervalFrames);
            AuthorityMode = authorityMode;
        }

        public int TickRate { get; }
        public int InputDelayFrames { get; }
        public int ChecksumIntervalFrames { get; }
        public MatchAuthorityMode AuthorityMode { get; }
        public bool RequiresServerReview => AuthorityMode == MatchAuthorityMode.ServerAuthoritative;

        public static RealtimeSyncConfig CompetitiveDefault => new(
            tickRate: 30,
            inputDelayFrames: 2,
            checksumIntervalFrames: 15,
            authorityMode: MatchAuthorityMode.ServerAuthoritative);
    }

    /// <summary>
    /// 单帧同步状态。PendingCommandCount 只表示待提交意图数量，不能被用作竞技补偿。
    /// </summary>
    public readonly struct FrameSyncState
    {
        public FrameSyncState(int frameIndex, MatchStateSnapshot lastAuthoritativeSnapshot, int pendingCommandCount, FrameSyncChecksum checksum)
        {
            FrameIndex = Math.Max(0, frameIndex);
            LastAuthoritativeSnapshot = lastAuthoritativeSnapshot;
            PendingCommandCount = Math.Max(0, pendingCommandCount);
            Checksum = checksum;
        }

        public int FrameIndex { get; }
        public MatchStateSnapshot LastAuthoritativeSnapshot { get; }
        public int PendingCommandCount { get; }
        public FrameSyncChecksum Checksum { get; }
    }

    /// <summary>
    /// 帧同步校验码。使用稳定字符串和 FNV-1a，避免依赖平台相关的 GetHashCode。
    /// </summary>
    public readonly struct FrameSyncChecksum
    {
        public FrameSyncChecksum(int frameIndex, uint value)
        {
            FrameIndex = Math.Max(0, frameIndex);
            Value = value;
        }

        public int FrameIndex { get; }
        public uint Value { get; }

        public static FrameSyncChecksum Calculate(MatchStateSnapshot snapshot, MatchCommand command)
        {
            string payload = snapshot.ToDeterministicPayload() + "||" + command.ToDeterministicPayload();
            return new FrameSyncChecksum(snapshot.FrameIndex, Fnv1A(payload));
        }

        private static uint Fnv1A(string payload)
        {
            const uint offsetBasis = 2166136261u;
            const uint prime = 16777619u;
            uint hash = offsetBasis;
            byte[] bytes = Encoding.UTF8.GetBytes(payload ?? string.Empty);
            for (int i = 0; i < bytes.Length; i++)
            {
                hash ^= bytes[i];
                hash *= prime;
            }

            return hash;
        }
    }

    /// <summary>
    /// 服务端权威复核结果。FinalSnapshot 始终来自权威侧，本地预览只用于 UI 解释和表现回滚。
    /// </summary>
    public readonly struct AuthoritativeMatchResult
    {
        private AuthoritativeMatchResult(
            bool accepted,
            MatchStateSnapshot finalSnapshot,
            MatchStateSnapshot localPreviewSnapshot,
            RuleViolation? violation,
            ScoringEvent? scoringEvent,
            OfficiatingTrace trace)
        {
            Accepted = accepted;
            FinalSnapshot = finalSnapshot;
            LocalPreviewSnapshot = localPreviewSnapshot;
            Violation = violation;
            ScoringEvent = scoringEvent;
            Trace = trace;
        }

        public bool Accepted { get; }
        public MatchStateSnapshot FinalSnapshot { get; }
        public MatchStateSnapshot LocalPreviewSnapshot { get; }
        public RuleViolation? Violation { get; }
        public ScoringEvent? ScoringEvent { get; }
        public OfficiatingTrace Trace { get; }

        public static AuthoritativeMatchResult ServerReviewed(
            bool accepted,
            MatchStateSnapshot authoritativeSnapshot,
            MatchStateSnapshot localPreviewSnapshot,
            RuleViolation? violation,
            OfficiatingTrace trace)
        {
            return new AuthoritativeMatchResult(accepted, authoritativeSnapshot, localPreviewSnapshot, violation, null, trace);
        }

        public static AuthoritativeMatchResult ServerScored(
            MatchStateSnapshot authoritativeSnapshot,
            MatchStateSnapshot localPreviewSnapshot,
            ScoringEvent scoringEvent)
        {
            return new AuthoritativeMatchResult(true, authoritativeSnapshot, localPreviewSnapshot, null, scoringEvent, scoringEvent.Trace);
        }
    }
}
