#if UNITY_EDITOR
using System;
using GuchaoSportsChronicle.EasterEggs;
using GuchaoSportsChronicle.Progression;
using GuchaoSportsChronicle.Scenes;
using GuchaoSportsChronicle.Traits;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// Subagent_D 进度、命格和彩蛋冒烟测试。它验证账号唯一内容只进入叙事、探索和收藏系统。
    /// </summary>
    public static class GuchaoProgressionSmokeTests
    {
        public static void RunAll()
        {
            VerifyUniqueFateIsStableAndLargeEnough();
            VerifyAccountFateProfileIsAccountBoundAndNonCompetitive();
            VerifyPersonalSkillsAreFairnessSafe();
            VerifyPrivateEasterEggUnlocksFromBehavior();
            VerifyPrivateEasterEggSignatureCannotBeReplayed();
            VerifyGrowthTrackOnlyOutputsNarrativeIntent();
            VerifyGrowthProfileUsesScenePreferenceAndBehavior();
            VerifyCodexProgressAccumulates();

            UnityEngine.Debug.Log("Guchao progression smoke tests passed.");
        }

        private static void VerifyUniqueFateIsStableAndLargeEnough()
        {
            UniqueFateGenerator generator = UniqueFateGenerator.CreateLaunchDefault("launch-2026");

            TraitCombination first = generator.Generate("account-a");
            TraitCombination second = generator.Generate("account-a");
            TraitCombination other = generator.Generate("account-b");

            Require(generator.TotalPossibleCombinations >= 10_000, "命格组合数量必须达到万级。");
            Require(first.Signature == second.Signature, "同账号命格必须稳定。");
            Require(first.Signature != other.Signature, "不同账号命格应高概率不同。");
            Require(!first.AffectsCompetitiveStats, "命格不能影响竞技数值。");
        }

        private static void VerifyAccountFateProfileIsAccountBoundAndNonCompetitive()
        {
            AccountFateProgressionService service = AccountFateProgressionService.CreateLaunchDefault("launch-2026");

            AccountFateProfile first = service.GenerateProfile("account-a");
            AccountFateProfile second = service.GenerateProfile("account-a");
            AccountFateProfile other = service.GenerateProfile("account-b");

            Require(service.CombinationSpace >= 10_000, "命格组合空间必须达到万级。");
            Require(first.FateSignature == second.FateSignature, "同账号命格签名必须稳定。");
            Require(first.AccountUniqueToken == second.AccountUniqueToken, "同账号唯一令牌必须稳定。");
            Require(first.AccountUniqueToken != other.AccountUniqueToken, "不同账号必须得到不同的账号绑定唯一令牌。");
            Require(first.FateSignature != first.AccountUniqueToken, "账号唯一令牌不能只是公开命格组合，避免他人复刻。");
            Require(!first.AffectsCompetitiveStats, "账号命格画像不能影响竞技数值。");
        }

        private static void VerifyPersonalSkillsAreFairnessSafe()
        {
            PersonalSkillDefinition passive = PersonalSkillDefinition.CreateNarrativeSkill(
                "skill_moon_listener",
                "听月",
                SkillActivationMode.Passive,
                new[] { SkillFairnessTag.Narrative, SkillFairnessTag.Collection });

            PersonalSkillDefinition unsafeSkill = new(
                "skill_forbidden_accuracy",
                "禁用命中",
                SkillActivationMode.Active,
                new[] { SkillFairnessTag.CompetitiveStat });

            Require(passive.IsCompetitiveSafe, "叙事技能应被认定为公平安全。");
            Require(passive.CanBeUsedInMatchPresentation, "合规技能可用于对局表现和提示层。");
            Require(!unsafeSkill.IsCompetitiveSafe, "任何竞技数值标签都必须被拒绝。");
            Require(!unsafeSkill.CanBeUsedInMatchPresentation, "不安全技能不能进入对局表现接入点。");
        }

        private static void VerifyPrivateEasterEggUnlocksFromBehavior()
        {
            TraitCombination fate = UniqueFateGenerator.CreateLaunchDefault("launch-2026").Generate("account-moon");
            EasterEggDefinition egg = new(
                "egg_late_reader",
                "夜读回响",
                "连续在夜间探索规则百科后解锁的一段私有旁白。",
                requiredSignalId: "read_rulebook_at_night",
                requiredCount: 2,
                requiredFateFacetId: fate.PrimaryFacetId);

            PrivateEasterEggUnlocker unlocker = new();
            PlayerBehaviorSignal firstSignal = new("account-moon", "read_rulebook_at_night", 1, 1_783_000_001);
            PlayerBehaviorSignal secondSignal = new("account-moon", "read_rulebook_at_night", 1, 1_783_000_120);

            Require(!unlocker.RecordSignal(firstSignal, fate, egg).Unlocked, "首次行为不足以解锁该彩蛋。");
            EasterEggUnlockResult result = unlocker.RecordSignal(secondSignal, fate, egg);

            Require(result.Unlocked, "达到私有条件后应解锁彩蛋。");
            Require(result.EasterEggId == "egg_late_reader", "解锁结果应携带彩蛋 ID。");
            Require(!result.AffectsCompetitiveStats, "彩蛋解锁不能影响竞技数值。");
        }

        private static void VerifyPrivateEasterEggSignatureCannotBeReplayed()
        {
            AccountFateProgressionService service = AccountFateProgressionService.CreateLaunchDefault("launch-2026");
            AccountFateProfile accountA = service.GenerateProfile("account-private-a");
            AccountFateProfile accountB = service.GenerateProfile("account-private-b");
            PrivateEasterEggProfileBuilder builder = PrivateEasterEggProfileBuilder.CreateLaunchDefault("launch-2026");

            PlayerBehaviorSignal signal = new("account-private-a", "explore_scene.BambooForestCourt", 3, 1_783_000_001);
            PrivateEasterEggProfile first = builder.Build(accountA, signal, SceneKind.BambooForestCourt);
            PrivateEasterEggProfile second = builder.Build(accountA, signal, SceneKind.BambooForestCourt);
            PrivateEasterEggProfile replayAttempt = builder.Build(accountB, signal, SceneKind.BambooForestCourt);
            PrivateEasterEggProfile otherScene = builder.Build(accountA, signal, SceneKind.HarborBallCourt);

            Require(first.PrivateUnlockToken == second.PrivateUnlockToken, "同账号、同行为、同场景偏好必须稳定生成私有彩蛋。");
            Require(first.PrivateUnlockToken != replayAttempt.PrivateUnlockToken, "其他账号不能复刻同一私有彩蛋令牌。");
            Require(first.PrivateUnlockToken != otherScene.PrivateUnlockToken, "场景偏好不同应生成不同私有彩蛋令牌。");
            Require(first.ScenePreference == SceneKind.BambooForestCourt, "私有彩蛋必须记录场景偏好来源。");
            Require(!first.AffectsCompetitiveStats, "私有彩蛋画像不能影响竞技数值。");
        }

        private static void VerifyGrowthTrackOnlyOutputsNarrativeIntent()
        {
            GrowthSignalAggregator aggregator = new();
            aggregator.Record(new PlayerBehaviorSignal("account-growth", "explore_scene.market", 3, 1_783_000_001));
            aggregator.Record(new PlayerBehaviorSignal("account-growth", "collect_rule.basketball", 1, 1_783_000_020));
            aggregator.Record(new PlayerBehaviorSignal("account-growth", "read_lore.poetry", 2, 1_783_000_040));

            AdaptiveGrowthTrack track = AdaptiveGrowthTrack.FromSignals("account-growth", aggregator);

            Require(track.PrimaryNarrativeIntent == GrowthNarrativeIntent.Explorer, "探索行为应推动探索倾向。");
            Require(track.RecommendedHintChannel == GrowthHintChannel.SceneExploration, "成长模块只输出探索提示通道。");
            Require(!track.AffectsCompetitiveStats, "成长轨道不能输出战斗力或比赛数值。");
        }

        private static void VerifyGrowthProfileUsesScenePreferenceAndBehavior()
        {
            AccountFateProgressionService service = AccountFateProgressionService.CreateLaunchDefault("launch-2026");
            AccountFateProfile fate = service.GenerateProfile("account-growth-profile");
            GrowthSignalAggregator aggregator = new();
            aggregator.Record(new PlayerBehaviorSignal("account-growth-profile", "explore_scene.BambooForestCourt", 4, 1_783_000_001));
            aggregator.Record(new PlayerBehaviorSignal("account-growth-profile", "collect_scene.BambooForestCourt", 2, 1_783_000_020));

            AccountGrowthProfile growth = AccountGrowthProfile.FromSignals(fate, aggregator, SceneKind.BambooForestCourt);

            Require(growth.AccountUniqueToken == fate.AccountUniqueToken, "成长画像必须绑定账号唯一命格令牌。");
            Require(growth.PreferredScene == SceneKind.BambooForestCourt, "成长画像必须保留场景偏好。");
            Require(growth.NarrativeLevel > 0, "成长画像应从行为信号生成非竞技成长等级。");
            Require(!growth.AffectsCompetitiveStats, "成长画像不能影响竞技数值。");
        }

        private static void VerifyCodexProgressAccumulates()
        {
            CodexCollectionProgress progress = new("account-codex");

            progress.UnlockTrait("facet_celadon_wind");
            progress.UnlockEasterEgg("egg_late_reader");
            progress.AddSceneExploration("scene_market", 0.35f);
            progress.AddSceneExploration("scene_market", 0.8f);

            Require(progress.UnlockedTraitCount == 1, "图鉴应记录已解锁特质。");
            Require(progress.UnlockedEasterEggCount == 1, "图鉴应记录已解锁彩蛋。");
            Require(Math.Abs(progress.GetSceneExploration("scene_market") - 1f) < 0.001f, "场景探索度应累积并封顶到 1。");
            Require(progress.TotalDiscoveryScore > 0f, "图鉴应输出非竞技探索进度分。");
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
