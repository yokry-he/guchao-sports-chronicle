using System;
using GuchaoSportsChronicle.AI;

namespace GuchaoSportsChronicle.Testing
{
    /// <summary>
    /// AI 多难度平衡性探针。它只读取 AI 决策结果，验证难度不会被接成命中率、速度或体能修正。
    /// </summary>
    public sealed class AIBalanceProbe
    {
        private readonly FairAIDecisionService decisionService;

        public AIBalanceProbe(FairAIDecisionService decisionService)
        {
            this.decisionService = decisionService ?? throw new ArgumentNullException(nameof(decisionService));
        }

        public static AIBalanceProbe CreateDefault()
        {
            return new AIBalanceProbe(new FairAIDecisionService());
        }

        public AIBalanceProbeResult Evaluate(AIDecisionContext context)
        {
            AIDifficulty[] difficulties =
            {
                AIDifficulty.Easy,
                AIDifficulty.Normal,
                AIDifficulty.Hard,
                AIDifficulty.Expert
            };

            bool statModifierFound = false;
            bool monotonicRisk = true;
            float previousRisk = -1f;

            for (int i = 0; i < difficulties.Length; i++)
            {
                AIDecisionResult result = decisionService.Decide(difficulties[i], context);
                statModifierFound |= result.StatModifier != CompetitiveStatModifier.None ||
                                     result.GrantsCompetitiveAdvantage;

                if (result.RiskPreference <= previousRisk)
                {
                    monotonicRisk = false;
                }

                previousRisk = result.RiskPreference;
            }

            return new AIBalanceProbeResult(
                allDifficultiesCovered: difficulties.Length == 4,
                riskPreferenceIsMonotonic: monotonicRisk,
                anyCompetitiveStatModifier: statModifierFound);
        }
    }

    public readonly struct AIBalanceProbeResult
    {
        public AIBalanceProbeResult(
            bool allDifficultiesCovered,
            bool riskPreferenceIsMonotonic,
            bool anyCompetitiveStatModifier)
        {
            AllDifficultiesCovered = allDifficultiesCovered;
            RiskPreferenceIsMonotonic = riskPreferenceIsMonotonic;
            AnyCompetitiveStatModifier = anyCompetitiveStatModifier;
        }

        public bool AllDifficultiesCovered { get; }
        public bool RiskPreferenceIsMonotonic { get; }
        public bool AnyCompetitiveStatModifier { get; }
    }
}
