using System;
using System.Security.Cryptography;
using System.Text;
using GuchaoSportsChronicle.EasterEggs;
using GuchaoSportsChronicle.Scenes;
using GuchaoSportsChronicle.Traits;

namespace GuchaoSportsChronicle.Progression
{
    /// <summary>
    /// 账号命格画像。FateSignature 是公开组合，AccountUniqueToken 是账号绑定私有令牌，两者分离避免公开命格被复刻。
    /// </summary>
    public readonly struct AccountFateProfile
    {
        public AccountFateProfile(
            string accountId,
            string seasonSalt,
            string fateSignature,
            string accountUniqueToken,
            int fateFacetCount,
            long combinationSpace)
        {
            AccountId = Normalize(accountId, "anonymous");
            SeasonSalt = Normalize(seasonSalt, "launch");
            FateSignature = fateSignature ?? string.Empty;
            AccountUniqueToken = accountUniqueToken ?? string.Empty;
            FateFacetCount = Math.Max(0, fateFacetCount);
            CombinationSpace = Math.Max(0L, combinationSpace);
        }

        public string AccountId { get; }
        public string SeasonSalt { get; }
        public string FateSignature { get; }
        public string AccountUniqueToken { get; }
        public int FateFacetCount { get; }
        public long CombinationSpace { get; }
        public bool AffectsCompetitiveStats => false;

        private static string Normalize(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }

    /// <summary>
    /// 账号命格生成服务。它在万级公开命格组合之外，再派生账号唯一令牌供私有彩蛋和成长模型使用。
    /// </summary>
    public sealed class AccountFateProgressionService
    {
        private readonly UniqueFateGenerator generator;
        private readonly string seasonSalt;

        public AccountFateProgressionService(string seasonSalt, UniqueFateGenerator generator)
        {
            this.seasonSalt = string.IsNullOrWhiteSpace(seasonSalt) ? "launch" : seasonSalt.Trim();
            this.generator = generator ?? throw new ArgumentNullException(nameof(generator));
        }

        public long CombinationSpace => generator.TotalPossibleCombinations;

        public AccountFateProfile GenerateProfile(string accountId)
        {
            string normalizedAccount = string.IsNullOrWhiteSpace(accountId) ? "anonymous" : accountId.Trim();
            TraitCombination combination = generator.Generate(normalizedAccount);
            string token = HashToken("account-fate|" + normalizedAccount + "|" + seasonSalt + "|" + combination.Signature);

            return new AccountFateProfile(
                normalizedAccount,
                seasonSalt,
                combination.Signature,
                token,
                CountFacets(combination.Signature),
                CombinationSpace);
        }

        public static AccountFateProgressionService CreateLaunchDefault(string seasonSalt)
        {
            string normalizedSalt = string.IsNullOrWhiteSpace(seasonSalt) ? "launch" : seasonSalt.Trim();
            return new AccountFateProgressionService(
                normalizedSalt,
                UniqueFateGenerator.CreateLaunchDefault(normalizedSalt));
        }

        internal static string HashToken(string input)
        {
            using SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? string.Empty));
            StringBuilder builder = new StringBuilder(32);

            for (int i = 0; i < 16; i++)
            {
                builder.Append(bytes[i].ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        private static int CountFacets(string signature)
        {
            if (string.IsNullOrWhiteSpace(signature))
            {
                return 0;
            }

            return signature.Split('+').Length;
        }
    }

    /// <summary>
    /// 私有彩蛋画像。令牌由账号唯一令牌、行为信号和场景偏好共同派生，不能由其他账号复刻。
    /// </summary>
    public readonly struct PrivateEasterEggProfile
    {
        public PrivateEasterEggProfile(
            string accountUniqueToken,
            string privateUnlockToken,
            string signalId,
            SceneKind scenePreference,
            string narrativeHint)
        {
            AccountUniqueToken = accountUniqueToken ?? string.Empty;
            PrivateUnlockToken = privateUnlockToken ?? string.Empty;
            SignalId = signalId ?? string.Empty;
            ScenePreference = scenePreference;
            NarrativeHint = narrativeHint ?? string.Empty;
        }

        public string AccountUniqueToken { get; }
        public string PrivateUnlockToken { get; }
        public string SignalId { get; }
        public SceneKind ScenePreference { get; }
        public string NarrativeHint { get; }
        public bool IsPrivateUnlock => true;
        public bool AffectsCompetitiveStats => false;
    }

    /// <summary>
    /// 私有彩蛋画像生成器。只消费服务端已校验行为摘要和账号命格画像，输出叙事/收藏用的私有令牌。
    /// </summary>
    public sealed class PrivateEasterEggProfileBuilder
    {
        private readonly string seasonSalt;

        public PrivateEasterEggProfileBuilder(string seasonSalt)
        {
            this.seasonSalt = string.IsNullOrWhiteSpace(seasonSalt) ? "launch" : seasonSalt.Trim();
        }

        public PrivateEasterEggProfile Build(AccountFateProfile fate, PlayerBehaviorSignal signal, SceneKind scenePreference)
        {
            if (!signal.ServerVerified || string.IsNullOrWhiteSpace(signal.SignalId))
            {
                return new PrivateEasterEggProfile(fate.AccountUniqueToken, string.Empty, signal.SignalId, scenePreference, string.Empty);
            }

            string behaviorBucket = signal.SignalId + "|" + Math.Max(1, signal.Count).ToString(System.Globalization.CultureInfo.InvariantCulture);
            string token = AccountFateProgressionService.HashToken(
                "private-egg|"
                + seasonSalt
                + "|"
                + fate.AccountUniqueToken
                + "|"
                + behaviorBucket
                + "|"
                + scenePreference.ToString());

            string narrativeHint = "private:" + scenePreference.ToString() + ":" + signal.SignalId;
            return new PrivateEasterEggProfile(fate.AccountUniqueToken, token, signal.SignalId, scenePreference, narrativeHint);
        }

        public static PrivateEasterEggProfileBuilder CreateLaunchDefault(string seasonSalt)
        {
            return new PrivateEasterEggProfileBuilder(seasonSalt);
        }
    }

    /// <summary>
    /// 账号成长画像。成长等级、提示通道和场景偏好只服务叙事、探索与图鉴，不产生竞技属性。
    /// </summary>
    public readonly struct AccountGrowthProfile
    {
        public AccountGrowthProfile(
            string accountUniqueToken,
            SceneKind preferredScene,
            int narrativeLevel,
            GrowthHintChannel hintChannel)
        {
            AccountUniqueToken = accountUniqueToken ?? string.Empty;
            PreferredScene = preferredScene;
            NarrativeLevel = Math.Max(0, narrativeLevel);
            HintChannel = hintChannel;
        }

        public string AccountUniqueToken { get; }
        public SceneKind PreferredScene { get; }
        public int NarrativeLevel { get; }
        public GrowthHintChannel HintChannel { get; }
        public bool AffectsCompetitiveStats => false;

        public static AccountGrowthProfile FromSignals(
            AccountFateProfile fate,
            GrowthSignalAggregator aggregator,
            SceneKind preferredScene)
        {
            int exploration = aggregator?.GetCount("explore_scene." + preferredScene.ToString()) ?? 0;
            int collection = aggregator?.GetCount("collect_scene." + preferredScene.ToString()) ?? 0;
            int lore = aggregator?.SumByPrefix("read_lore") ?? 0;
            int total = exploration + collection + lore + Math.Max(1, fate.FateFacetCount);
            int level = Math.Max(1, (total + 2) / 3);

            GrowthHintChannel channel = exploration >= collection
                ? GrowthHintChannel.SceneExploration
                : GrowthHintChannel.CollectionCodex;

            return new AccountGrowthProfile(fate.AccountUniqueToken, preferredScene, level, channel);
        }
    }
}
