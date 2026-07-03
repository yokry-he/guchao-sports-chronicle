using System.Collections.Generic;
using GuchaoSportsChronicle.Traits;

namespace GuchaoSportsChronicle.EasterEggs
{
    /// <summary>
    /// 私有彩蛋解锁结果。解锁只产生叙事文本和收藏 ID，不携带任何竞技数值输出。
    /// </summary>
    public readonly struct EasterEggUnlockResult
    {
        public EasterEggUnlockResult(string accountId, string easterEggId, bool unlocked, int currentCount, string narrativeText)
        {
            AccountId = accountId ?? string.Empty;
            EasterEggId = easterEggId ?? string.Empty;
            Unlocked = unlocked;
            CurrentCount = currentCount < 0 ? 0 : currentCount;
            NarrativeText = narrativeText ?? string.Empty;
        }

        public string AccountId { get; }
        public string EasterEggId { get; }
        public bool Unlocked { get; }
        public int CurrentCount { get; }
        public string NarrativeText { get; }
        public bool AffectsCompetitiveStats => false;
    }

    /// <summary>
    /// 私有彩蛋动态解锁器。它只累计服务端已验证的行为信号，并按账号隔离解锁进度。
    /// </summary>
    public sealed class PrivateEasterEggUnlocker
    {
        private readonly Dictionary<string, int> signalCounts = new();
        private readonly HashSet<string> unlockedKeys = new();

        public EasterEggUnlockResult RecordSignal(PlayerBehaviorSignal signal, TraitCombination fate, EasterEggDefinition definition)
        {
            if (definition == null || !definition.Matches(signal, fate))
            {
                return new EasterEggUnlockResult(signal.AccountId, definition?.EasterEggId, false, 0, string.Empty);
            }

            string key = BuildKey(signal.AccountId, definition.EasterEggId);
            if (unlockedKeys.Contains(key))
            {
                return new EasterEggUnlockResult(signal.AccountId, definition.EasterEggId, true, definition.RequiredCount, definition.NarrativeText);
            }

            signalCounts.TryGetValue(key, out int current);
            current += signal.Count;
            signalCounts[key] = current;

            bool unlocked = current >= definition.RequiredCount;
            if (unlocked)
            {
                unlockedKeys.Add(key);
            }

            return new EasterEggUnlockResult(
                signal.AccountId,
                definition.EasterEggId,
                unlocked,
                current,
                unlocked ? definition.NarrativeText : string.Empty);
        }

        private static string BuildKey(string accountId, string easterEggId)
        {
            return (accountId ?? string.Empty) + "|" + (easterEggId ?? string.Empty);
        }
    }
}
