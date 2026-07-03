using System;

namespace GuchaoSportsChronicle.EasterEggs
{
    /// <summary>
    /// 玩家行为信号。D 模块只接收服务端已校验后的行为摘要，不读取或改写对局结算数据。
    /// </summary>
    public readonly struct PlayerBehaviorSignal
    {
        public PlayerBehaviorSignal(string accountId, string signalId, int count, long serverUnixSeconds)
            : this(accountId, signalId, count, serverUnixSeconds, true)
        {
        }

        public PlayerBehaviorSignal(string accountId, string signalId, int count, long serverUnixSeconds, bool serverVerified)
        {
            AccountId = accountId ?? string.Empty;
            SignalId = signalId ?? string.Empty;
            Count = Math.Max(0, count);
            ServerUnixSeconds = Math.Max(0L, serverUnixSeconds);
            ServerVerified = serverVerified;
        }

        public string AccountId { get; }
        public string SignalId { get; }
        public int Count { get; }
        public long ServerUnixSeconds { get; }
        public bool ServerVerified { get; }
    }
}
