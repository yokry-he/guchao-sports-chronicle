#if UNITY_EDITOR
using System;
using GuchaoSportsChronicle.AI;
using GuchaoSportsChronicle.Audio;
using GuchaoSportsChronicle.Commerce;
using GuchaoSportsChronicle.Framework;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Social;
using GuchaoSportsChronicle.UI;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// Subagent_E UI、商业化、社交和表现层冒烟测试。重点验证所有商业化和表现配置只进入展示、收藏和社交流程。
    /// </summary>
    public static class GuchaoUiCommerceSmokeTests
    {
        public static void RunAll()
        {
            VerifyUiFlowAndOnboardingModels();
            VerifyBattleModeSelection();
            VerifyCosmeticsNeverAffectCompetitiveStats();
            VerifySeasonAndCollectionRewardsAreNonCompetitive();
            VerifyCasualLeaderboardAvoidsPressureMetrics();
            VerifySocialLobbyAndRoomDrafts();
            VerifyPresentationBudgetOnlyReducesEffects();

            UnityEngine.Debug.Log("Guchao UI commerce smoke tests passed.");
        }

        private static void VerifyUiFlowAndOnboardingModels()
        {
            NavigationRoute route = new(UIScreenId.MainMenu, UIScreenId.BattleModeSelect, requiresServerValidation: false, "主菜单进入模式选择");
            OnboardingStep step = new("guide_mode", UIScreenId.BattleModeSelect, "选择对战模式", "先选择人机或玩家对战，再由服务端复核正式对局。", blocksCompetitiveInput: false);
            DialogDefinition dialog = DialogDefinition.Confirm("dialog_room_leave", "离开房间", "离开后不会影响任何比赛结果。", UIScreenId.RoomLobby);

            Require(route.IsValid, "UI 跳转路由必须包含起点和终点。");
            Require(!route.RequiresServerValidation, "普通界面跳转不应伪装成对局判定。");
            Require(step.TargetScreen == UIScreenId.BattleModeSelect, "新手引导应能定位到模式选择界面。");
            Require(!step.BlocksCompetitiveInput, "新手引导模型本身不能隐藏关键比赛输入。");
            Require(dialog.Kind == DialogKind.Confirm, "确认弹窗定义应保留明确类型。");
        }

        private static void VerifyBattleModeSelection()
        {
            BattleModeSelectionState aiState = BattleModeSelectionState.CreateDefault()
                .SelectMode(MatchMode.HumanVsAI)
                .SelectAIDifficulty(AIDifficulty.Hard);

            Require(aiState.SelectedMode == MatchMode.HumanVsAI, "模式选择应支持人机对战。");
            Require(aiState.SelectedAIDifficulty == AIDifficulty.Hard, "人机对战应支持 AI 难度选择。");
            Require(aiState.RequiresServerValidation, "人机 AI 对局也必须进入服务端复核流程。");
            Require(aiState.CanStartMatch, "已选择模式和难度后应允许进入人机对战准备。");

            RealtimeRoomDraft draft = RealtimeRoomDraft.CreatePrivate("room-001", "host-01", "月下练习房", maxPlayers: 2);
            BattleModeSelectionState playerState = BattleModeSelectionState.CreateDefault()
                .SelectMode(MatchMode.HumanVsPlayer)
                .AttachRoomDraft(draft)
                .BeginMatchmaking("queue-casual");

            Require(playerState.SelectedMode == MatchMode.HumanVsPlayer, "模式选择应支持玩家对战。");
            Require(playerState.RoomDraft.HasValue, "玩家对战应能挂载房间草稿。");
            Require(playerState.MatchmakingStatus == MatchmakingStatus.Searching, "玩家对战应能进入休闲匹配状态。");
            Require(playerState.RequiresServerValidation, "玩家对战数据必须服务端校验。");
        }

        private static void VerifyCosmeticsNeverAffectCompetitiveStats()
        {
            CosmeticItemDefinition halo = new(
                "fx_moon_trail",
                "月影拖尾",
                CosmeticEquipSlot.TrailEffect,
                CosmeticRarity.Epic,
                "只在跑动和庆祝时显示的拖尾表现。",
                "cosmetics/fx_moon_trail");

            CosmeticLoadout loadout = new("account-cosmetic");
            Require(loadout.TryEquip(halo), "有效外观应可穿戴。");

            Require(!halo.AffectsCompetitiveStats, "外观定义必须声明不影响竞技数值。");
            Require(!loadout.AffectsCompetitiveStats, "外观穿戴方案不能影响竞技数值。");
            Require(loadout.GetEquipped(CosmeticEquipSlot.TrailEffect).ItemId == "fx_moon_trail", "穿戴方案应按槽位保存展示资源。");
        }

        private static void VerifySeasonAndCollectionRewardsAreNonCompetitive()
        {
            CollectionRewardDefinition title = CollectionRewardDefinition.Title("title_rule_reader", "读规人", "阅读规则图鉴后的称号奖励。");
            SeasonPassTrack season = new(
                "season_launch",
                "开卷赛季",
                new[]
                {
                    new SeasonPassRewardNode(1, title),
                    new SeasonPassRewardNode(3, CollectionRewardDefinition.ShowcaseAsset("showcase_celadon_card", "青瓷名片", "个人页展示背景。"))
                });

            Require(title.IsValid, "收藏奖励应有稳定 ID 和展示名称。");
            Require(!title.AffectsCompetitiveStats, "称号奖励不能影响竞技数值。");
            Require(season.Rewards.Count == 2, "赛季手册应保留奖励节点。");
            Require(!season.ContainsCompetitiveRewards, "赛季手册不能包含竞技奖励。");
        }

        private static void VerifyCasualLeaderboardAvoidsPressureMetrics()
        {
            CasualLeaderboardEntry entry = new(
                accountId: "account-social",
                displayName: "晴岚",
                unlockedEasterEggs: 4,
                explorationScore: 0.72f,
                strategyCreativityScore: 0.64f,
                featuredTitleId: "title_rule_reader");

            Require(entry.SortScore > 0f, "休闲榜应能基于探索、彩蛋和策略创意形成展示分。");
            Require(!entry.HasCompetitiveRankingMetric, "休闲榜不能包含胜率、战力、命中率等压迫性竞技指标。");
            Require(!entry.AffectsCompetitiveStats, "休闲榜展示不能影响对局数值。");
        }

        private static void VerifySocialLobbyAndRoomDrafts()
        {
            FriendSummary friend = new("friend-01", "松风", FriendPresenceStatus.Online, "title_rule_reader");
            PartyLobbyState party = PartyLobbyState.Create("party-01", "host-01")
                .AddMember(new PartyMemberSummary("host-01", "房主", isReady: true))
                .AddMember(new PartyMemberSummary(friend.AccountId, friend.DisplayName, isReady: false));
            RealtimeRoomDraft room = RealtimeRoomDraft.CreatePrivate("room-002", party.HostAccountId, "松风练习房", maxPlayers: 2);

            Require(friend.CanInviteToParty, "在线好友应可邀请组队。");
            Require(party.MemberCount == 2, "组队大厅应记录成员数量。");
            Require(!party.AllMembersReady, "存在未准备成员时不能开始玩家对战。");
            Require(room.RequiresServerValidation, "实时房间草稿必须声明服务端校验。");
            Require(room.Visibility == RoomVisibility.Private, "私有房间应保留可见性。");
        }

        private static void VerifyPresentationBudgetOnlyReducesEffects()
        {
            PresentationEffectBudget high = PresentationEffectBudget.ForTier(PerformanceTier.High);
            PresentationEffectBudget low = high.ReduceForTier(PerformanceTier.Low);
            AudioCueDefinition cue = new("ui_confirm", "UI确认", AudioCueLayer.UI, "audio/ui_confirm", canDuckCriticalMatchCues: false);

            Require(low.ParticleDensityScale < high.ParticleDensityScale, "低档表现预算应降低粒子密度。");
            Require(low.OptionalCosmeticEffectLimit < high.OptionalCosmeticEffectLimit, "低档表现预算应减少可选外观特效数量。");
            Require(low.PreservesCriticalMatchInformation, "性能降档不能隐藏比分、计时、犯规和服务端判定提示。");
            Require(!low.AffectsCompetitiveStats, "表现层预算不能影响公平对局数值。");
            Require(!cue.CanDuckCriticalMatchCues, "UI 音效不能压低关键比赛提示音。");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
