using System.Collections.Generic;
using GuchaoSportsChronicle.EasterEggs;

namespace GuchaoSportsChronicle.Progression
{
    /// <summary>
    /// 成长信号聚合器。它只统计服务端已校验的行为摘要，用于叙事倾向、探索提示和收藏进度。
    /// </summary>
    public sealed class GrowthSignalAggregator
    {
        private readonly Dictionary<string, int> counts = new();

        public void Record(PlayerBehaviorSignal signal)
        {
            if (!signal.ServerVerified || string.IsNullOrWhiteSpace(signal.SignalId))
            {
                return;
            }

            counts.TryGetValue(signal.SignalId, out int current);
            counts[signal.SignalId] = current + signal.Count;
        }

        public int GetCount(string signalId)
        {
            counts.TryGetValue(signalId ?? string.Empty, out int count);
            return count;
        }

        public int SumByPrefix(string prefix)
        {
            int total = 0;
            foreach (KeyValuePair<string, int> pair in counts)
            {
                if (pair.Key.StartsWith(prefix ?? string.Empty, System.StringComparison.Ordinal))
                {
                    total += pair.Value;
                }
            }

            return total;
        }
    }
}
