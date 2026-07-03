using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Commerce
{
    public enum RewardContentKind
    {
        CosmeticItem = 0,
        Title = 1,
        ShowcaseAsset = 2,
        NarrativeEntry = 3
    }

    /// <summary>
    /// 图鉴和收藏奖励定义。奖励只能是外观、称号、展示资源或叙事条目，不能包含竞技数值。
    /// </summary>
    public readonly struct CollectionRewardDefinition
    {
        public CollectionRewardDefinition(string rewardId, string displayName, RewardContentKind kind, string description, string assetKey)
        {
            RewardId = rewardId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Kind = kind;
            Description = description ?? string.Empty;
            AssetKey = assetKey ?? string.Empty;
        }

        public string RewardId { get; }
        public string DisplayName { get; }
        public RewardContentKind Kind { get; }
        public string Description { get; }
        public string AssetKey { get; }
        public bool AffectsCompetitiveStats => false;
        public bool IsCompetitiveReward => false;
        public bool IsValid => !string.IsNullOrWhiteSpace(RewardId) && !string.IsNullOrWhiteSpace(DisplayName);

        public static CollectionRewardDefinition Title(string rewardId, string displayName, string description)
        {
            return new CollectionRewardDefinition(rewardId, displayName, RewardContentKind.Title, description, string.Empty);
        }

        public static CollectionRewardDefinition ShowcaseAsset(string rewardId, string displayName, string assetKey)
        {
            return new CollectionRewardDefinition(rewardId, displayName, RewardContentKind.ShowcaseAsset, "个人页展示资源。", assetKey);
        }
    }

    /// <summary>
    /// 赛季手册奖励节点。RequiredLevel 是展示进度门槛，不是战力或匹配分。
    /// </summary>
    public readonly struct SeasonPassRewardNode
    {
        public SeasonPassRewardNode(int requiredLevel, CollectionRewardDefinition reward)
        {
            RequiredLevel = Math.Max(1, requiredLevel);
            Reward = reward;
        }

        public int RequiredLevel { get; }
        public CollectionRewardDefinition Reward { get; }
        public bool AffectsCompetitiveStats => false;
    }

    /// <summary>
    /// 赛季手册轨道。它聚合展示和收藏奖励，不能承载命中率、速度、体力或胜率优势。
    /// </summary>
    public sealed class SeasonPassTrack
    {
        public SeasonPassTrack(string seasonId, string displayName, IReadOnlyList<SeasonPassRewardNode> rewards)
        {
            SeasonId = seasonId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Rewards = rewards ?? Array.Empty<SeasonPassRewardNode>();
        }

        public string SeasonId { get; }
        public string DisplayName { get; }
        public IReadOnlyList<SeasonPassRewardNode> Rewards { get; }
        public bool AffectsCompetitiveStats => false;

        public bool ContainsCompetitiveRewards
        {
            get
            {
                for (int i = 0; i < Rewards.Count; i++)
                {
                    if (Rewards[i].Reward.IsCompetitiveReward || Rewards[i].Reward.AffectsCompetitiveStats)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
