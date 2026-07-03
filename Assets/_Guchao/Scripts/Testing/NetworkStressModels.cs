using System;
using System.Collections.Generic;
using GuchaoSportsChronicle.Framework;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Realtime;

namespace GuchaoSportsChronicle.Testing
{
    /// <summary>
    /// 弱网压测场景。丢包、抖动和重连延迟只影响排队与重放节奏，不产生任何竞技补偿字段。
    /// </summary>
    public readonly struct WeakNetworkScenario
    {
        public WeakNetworkScenario(string scenarioId, float packetLossRate, int jitterMilliseconds, float reconnectDelaySeconds)
        {
            ScenarioId = string.IsNullOrWhiteSpace(scenarioId) ? "weak-network" : scenarioId;
            PacketLossRate = Math.Clamp(packetLossRate, 0f, 1f);
            JitterMilliseconds = Math.Max(0, jitterMilliseconds);
            ReconnectDelaySeconds = Math.Max(0f, reconnectDelaySeconds);
        }

        public string ScenarioId { get; }
        public float PacketLossRate { get; }
        public int JitterMilliseconds { get; }
        public float ReconnectDelaySeconds { get; }

        public NetworkStressResult Run(
            BufferedMatchCommandQueue queue,
            RealtimeSyncConfig syncConfig,
            IEnumerable<MatchCommandEnvelope> commands)
        {
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }

            int accepted = 0;
            int rejected = 0;

            foreach (MatchCommandEnvelope command in commands)
            {
                if (queue.TryEnqueue(command))
                {
                    accepted++;
                }
                else
                {
                    rejected++;
                }
            }

            return new NetworkStressResult(
                ScenarioId,
                accepted,
                rejected,
                queue.Count,
                syncConfig.RequiresServerReview);
        }
    }

    /// <summary>
    /// 弱网压力结果。GrantsCompetitiveCompensation 永远为 false，用于防止弱网测试被误接成数值补偿。
    /// </summary>
    public readonly struct NetworkStressResult
    {
        public NetworkStressResult(
            string scenarioId,
            int acceptedCommandCount,
            int rejectedCommandCount,
            int bufferedCommandCount,
            bool requiresServerAuthority)
        {
            ScenarioId = scenarioId ?? string.Empty;
            AcceptedCommandCount = Math.Max(0, acceptedCommandCount);
            RejectedCommandCount = Math.Max(0, rejectedCommandCount);
            BufferedCommandCount = Math.Max(0, bufferedCommandCount);
            RequiresServerAuthority = requiresServerAuthority;
        }

        public string ScenarioId { get; }
        public int AcceptedCommandCount { get; }
        public int RejectedCommandCount { get; }
        public int BufferedCommandCount { get; }
        public bool RequiresServerAuthority { get; }
        public bool GrantsCompetitiveCompensation => false;
    }

    /// <summary>
    /// 帧同步稳定性探针，验证同输入校验码稳定，并且最终快照始终由服务端权威结果决定。
    /// </summary>
    public sealed class FrameSyncStabilityProbe
    {
        public FrameSyncStabilityProbeResult Evaluate(MatchStateSnapshot serverSnapshot, MatchCommand command)
        {
            FrameSyncChecksum first = FrameSyncChecksum.Calculate(serverSnapshot, command);
            FrameSyncChecksum second = FrameSyncChecksum.Calculate(serverSnapshot, command);
            MatchStateSnapshot localPreview = new(
                serverSnapshot.MatchId,
                serverSnapshot.Sport,
                serverSnapshot.FrameIndex,
                serverSnapshot.ElapsedSeconds,
                serverSnapshot.ScoreHome + 2,
                serverSnapshot.ScoreAway,
                "LocalPreview");

            AuthoritativeMatchResult authoritative = AuthoritativeMatchResult.ServerReviewed(
                accepted: true,
                authoritativeSnapshot: serverSnapshot,
                localPreviewSnapshot: localPreview,
                violation: null,
                trace: new GuchaoSportsChronicle.Rules.OfficiatingTrace(
                    "sync.authority",
                    "服务端快照优先于本地预览。",
                    command.ToDeterministicPayload(),
                    serverSnapshot.FrameIndex));

            bool stable = first.Value == second.Value && first.FrameIndex == second.FrameIndex;
            bool serverWins = authoritative.FinalSnapshot.ScoreHome == serverSnapshot.ScoreHome &&
                              authoritative.FinalSnapshot.Phase == serverSnapshot.Phase;
            bool localOverrides = authoritative.FinalSnapshot.ScoreHome == localPreview.ScoreHome;

            return new FrameSyncStabilityProbeResult(stable, serverWins, localOverrides);
        }
    }

    public readonly struct FrameSyncStabilityProbeResult
    {
        public FrameSyncStabilityProbeResult(
            bool checksumStableForSameInput,
            bool finalSnapshotUsesServerAuthority,
            bool localPreviewOverridesServer)
        {
            ChecksumStableForSameInput = checksumStableForSameInput;
            FinalSnapshotUsesServerAuthority = finalSnapshotUsesServerAuthority;
            LocalPreviewOverridesServer = localPreviewOverridesServer;
        }

        public bool ChecksumStableForSameInput { get; }
        public bool FinalSnapshotUsesServerAuthority { get; }
        public bool LocalPreviewOverridesServer { get; }
    }
}
