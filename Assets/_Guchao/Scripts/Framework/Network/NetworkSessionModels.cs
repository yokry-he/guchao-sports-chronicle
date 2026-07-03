using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 客户端网络会话状态。它用于 UI、重连和指令缓冲，不直接改变对局判罚。
    /// </summary>
    public enum ClientNetworkState
    {
        Disconnected = 0,
        Connecting = 1,
        Connected = 2,
        Degraded = 3,
        Reconnecting = 4
    }

    /// <summary>
    /// 心跳配置。正式网络层应使用它驱动连接健康检查，当前只作为可测试配置模型。
    /// </summary>
    public readonly struct NetworkHeartbeatConfig
    {
        public NetworkHeartbeatConfig(float intervalSeconds, float timeoutSeconds, int maxMissedHeartbeats)
        {
            if (intervalSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(intervalSeconds), "心跳间隔必须为正数。");
            }

            if (timeoutSeconds < intervalSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), "心跳超时不能小于心跳间隔。");
            }

            IntervalSeconds = intervalSeconds;
            TimeoutSeconds = timeoutSeconds;
            MaxMissedHeartbeats = Math.Max(1, maxMissedHeartbeats);
        }

        public float IntervalSeconds { get; }
        public float TimeoutSeconds { get; }
        public int MaxMissedHeartbeats { get; }
        public bool ShouldReconnectAfterMisses(int missedHeartbeats)
        {
            return missedHeartbeats >= MaxMissedHeartbeats;
        }

        public static NetworkHeartbeatConfig MobileDefault => new(
            intervalSeconds: 5f,
            timeoutSeconds: 12f,
            maxMissedHeartbeats: 2);
    }

    /// <summary>
    /// 断线重连退避策略。只决定重试节奏，不负责真实 Socket 或 HTTP 实现。
    /// </summary>
    public readonly struct ReconnectPolicy
    {
        public ReconnectPolicy(int maxAttempts, float initialDelaySeconds, float maxDelaySeconds, float backoffMultiplier)
        {
            MaxAttempts = Math.Max(1, maxAttempts);
            InitialDelaySeconds = Math.Max(0.1f, initialDelaySeconds);
            MaxDelaySeconds = Math.Max(InitialDelaySeconds, maxDelaySeconds);
            BackoffMultiplier = Math.Max(1f, backoffMultiplier);
        }

        public int MaxAttempts { get; }
        public float InitialDelaySeconds { get; }
        public float MaxDelaySeconds { get; }
        public float BackoffMultiplier { get; }

        public float GetDelaySeconds(int attemptIndex)
        {
            int clampedAttempt = Math.Max(0, attemptIndex);
            double delay = InitialDelaySeconds * Math.Pow(BackoffMultiplier, clampedAttempt);
            return (float)Math.Min(MaxDelaySeconds, delay);
        }

        public static ReconnectPolicy MobileDefault => new(
            maxAttempts: 5,
            initialDelaySeconds: 1f,
            maxDelaySeconds: 12f,
            backoffMultiplier: 1.8f);
    }

    /// <summary>
    /// 一条已经由玩家确认的对局指令。本地仅缓冲和回放，不在客户端篡改规则结果。
    /// </summary>
    public readonly struct MatchCommandEnvelope
    {
        public MatchCommandEnvelope(string commandId, double clientConfirmedAt, string payload)
        {
            CommandId = commandId ?? string.Empty;
            ClientConfirmedAt = clientConfirmedAt;
            Payload = payload ?? string.Empty;
        }

        public string CommandId { get; }
        public double ClientConfirmedAt { get; }
        public string Payload { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(CommandId) && !string.IsNullOrWhiteSpace(Payload);
    }

    /// <summary>
    /// 弱网期间的玩家确认指令缓冲队列。容量必须有限，避免离线堆积形成不公平回放。
    /// </summary>
    public sealed class BufferedMatchCommandQueue
    {
        private readonly int maxBufferedCommands;
        private readonly Queue<MatchCommandEnvelope> commands = new();
        private readonly HashSet<string> commandIds = new(StringComparer.Ordinal);

        public BufferedMatchCommandQueue(int maxBufferedCommands)
        {
            this.maxBufferedCommands = Math.Max(1, maxBufferedCommands);
        }

        public int Count => commands.Count;
        public int Capacity => maxBufferedCommands;

        public bool TryEnqueue(MatchCommandEnvelope command)
        {
            if (!command.IsValid || commands.Count >= maxBufferedCommands || commandIds.Contains(command.CommandId))
            {
                return false;
            }

            commands.Enqueue(command);
            commandIds.Add(command.CommandId);
            return true;
        }

        public MatchCommandEnvelope DequeueForReplay()
        {
            if (commands.Count == 0)
            {
                throw new InvalidOperationException("弱网缓冲队列为空，无法回放指令。");
            }

            MatchCommandEnvelope command = commands.Dequeue();
            commandIds.Remove(command.CommandId);
            return command;
        }

        public void Clear()
        {
            commands.Clear();
            commandIds.Clear();
        }

        public IReadOnlyList<MatchCommandEnvelope> Snapshot()
        {
            return commands.ToArray();
        }
    }

    /// <summary>
    /// 弱网心跳状态机。它只判断连接健康和重连节奏，不能在本地补偿命中率或移动结果。
    /// </summary>
    public sealed class ClientNetworkStateMachine
    {
        private readonly NetworkHeartbeatConfig heartbeatConfig;
        private readonly ReconnectPolicy reconnectPolicy;
        private double lastHeartbeatSentAt = double.NaN;
        private double lastHeartbeatAckAt = double.NaN;
        private int reconnectAttempt;

        public ClientNetworkStateMachine(NetworkHeartbeatConfig heartbeatConfig, ReconnectPolicy reconnectPolicy)
        {
            this.heartbeatConfig = heartbeatConfig;
            this.reconnectPolicy = reconnectPolicy;
            State = ClientNetworkState.Disconnected;
        }

        public ClientNetworkState State { get; private set; }
        public int MissedHeartbeats { get; private set; }
        public float NextReconnectDelaySeconds { get; private set; }

        public void BeginConnect(double nowSeconds)
        {
            State = ClientNetworkState.Connecting;
            MissedHeartbeats = 0;
            reconnectAttempt = 0;
            lastHeartbeatSentAt = nowSeconds;
            lastHeartbeatAckAt = double.NaN;
            NextReconnectDelaySeconds = 0f;
        }

        public void MarkConnected(double nowSeconds)
        {
            State = ClientNetworkState.Connected;
            MissedHeartbeats = 0;
            reconnectAttempt = 0;
            lastHeartbeatSentAt = nowSeconds;
            lastHeartbeatAckAt = nowSeconds;
            NextReconnectDelaySeconds = 0f;
        }

        public void RecordHeartbeatSent(double nowSeconds)
        {
            lastHeartbeatSentAt = nowSeconds;
        }

        public void RecordHeartbeatAck(double nowSeconds)
        {
            lastHeartbeatAckAt = nowSeconds;
            MissedHeartbeats = 0;
            State = ClientNetworkState.Connected;
            NextReconnectDelaySeconds = 0f;
        }

        public void Tick(double nowSeconds)
        {
            if (State != ClientNetworkState.Connected && State != ClientNetworkState.Degraded)
            {
                return;
            }

            double reference = double.IsNaN(lastHeartbeatSentAt) ? lastHeartbeatAckAt : lastHeartbeatSentAt;
            if (double.IsNaN(reference) || nowSeconds - reference < heartbeatConfig.TimeoutSeconds)
            {
                return;
            }

            MissedHeartbeats++;
            lastHeartbeatSentAt = nowSeconds;

            if (heartbeatConfig.ShouldReconnectAfterMisses(MissedHeartbeats))
            {
                State = ClientNetworkState.Reconnecting;
                NextReconnectDelaySeconds = reconnectPolicy.GetDelaySeconds(reconnectAttempt++);
                return;
            }

            State = ClientNetworkState.Degraded;
        }
    }
}
