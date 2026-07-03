using GuchaoSportsChronicle.Traits;

namespace GuchaoSportsChronicle.EasterEggs
{
    /// <summary>
    /// 私有彩蛋定义。条件可绑定账号命格片段和已校验行为信号，但结果只能进入收藏、叙事和探索提示。
    /// </summary>
    public sealed class EasterEggDefinition
    {
        public EasterEggDefinition(
            string easterEggId,
            string displayName,
            string narrativeText,
            string requiredSignalId,
            int requiredCount,
            string requiredFateFacetId)
        {
            EasterEggId = easterEggId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            NarrativeText = narrativeText ?? string.Empty;
            RequiredSignalId = requiredSignalId ?? string.Empty;
            RequiredCount = requiredCount < 1 ? 1 : requiredCount;
            RequiredFateFacetId = requiredFateFacetId ?? string.Empty;
        }

        public string EasterEggId { get; }
        public string DisplayName { get; }
        public string NarrativeText { get; }
        public string RequiredSignalId { get; }
        public int RequiredCount { get; }
        public string RequiredFateFacetId { get; }
        public bool IsPrivateUnlock => true;
        public bool AffectsCompetitiveStats => false;

        public bool Matches(PlayerBehaviorSignal signal, TraitCombination fate)
        {
            return signal.ServerVerified
                && signal.SignalId == RequiredSignalId
                && fate != null
                && fate.HasFacet(RequiredFateFacetId);
        }
    }
}
