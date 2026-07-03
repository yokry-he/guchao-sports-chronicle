namespace GuchaoSportsChronicle.Progression
{
    /// <summary>
    /// 自适应成长叙事倾向。它用于提示内容排序，不表示战斗职业或竞技强度。
    /// </summary>
    public enum GrowthNarrativeIntent
    {
        Explorer = 0,
        Collector = 1,
        LoreSeeker = 2,
        Balanced = 3
    }

    /// <summary>
    /// 成长提示通道。输出方只能消费为叙事、探索和收藏入口。
    /// </summary>
    public enum GrowthHintChannel
    {
        SceneExploration = 0,
        CollectionCodex = 1,
        LorePrompt = 2,
        GentleSummary = 3
    }

    /// <summary>
    /// 自适应成长轨道。它不输出命中率、速度、体力、碰撞、AI 或判罚窗口修正。
    /// </summary>
    public readonly struct AdaptiveGrowthTrack
    {
        public AdaptiveGrowthTrack(string accountId, GrowthNarrativeIntent primaryNarrativeIntent, GrowthHintChannel recommendedHintChannel)
        {
            AccountId = accountId ?? string.Empty;
            PrimaryNarrativeIntent = primaryNarrativeIntent;
            RecommendedHintChannel = recommendedHintChannel;
        }

        public string AccountId { get; }
        public GrowthNarrativeIntent PrimaryNarrativeIntent { get; }
        public GrowthHintChannel RecommendedHintChannel { get; }
        public bool AffectsCompetitiveStats => false;

        public static AdaptiveGrowthTrack FromSignals(string accountId, GrowthSignalAggregator aggregator)
        {
            int exploration = aggregator?.SumByPrefix("explore_") ?? 0;
            int collection = aggregator?.SumByPrefix("collect_") ?? 0;
            int lore = aggregator?.SumByPrefix("read_lore") ?? 0;

            if (exploration >= collection && exploration >= lore)
            {
                return new AdaptiveGrowthTrack(accountId, GrowthNarrativeIntent.Explorer, GrowthHintChannel.SceneExploration);
            }

            if (collection >= exploration && collection >= lore)
            {
                return new AdaptiveGrowthTrack(accountId, GrowthNarrativeIntent.Collector, GrowthHintChannel.CollectionCodex);
            }

            if (lore > 0)
            {
                return new AdaptiveGrowthTrack(accountId, GrowthNarrativeIntent.LoreSeeker, GrowthHintChannel.LorePrompt);
            }

            return new AdaptiveGrowthTrack(accountId, GrowthNarrativeIntent.Balanced, GrowthHintChannel.GentleSummary);
        }
    }
}
