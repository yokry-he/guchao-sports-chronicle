using System;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Rules;

namespace GuchaoSportsChronicle.AI
{
    /// <summary>
    /// AI 难度只调整策略倾向，不提供命中率、速度、体力、碰撞或判罚窗口等数值优势。
    /// </summary>
    public enum AIDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
        Expert = 3
    }

    /// <summary>
    /// 竞技数值修正标记。公平对局内永远应为 None。
    /// </summary>
    public enum CompetitiveStatModifier
    {
        None = 0
    }

    /// <summary>
    /// AI 决策输入上下文。它读取当前快照和候选意图，但不能改写规则参数。
    /// </summary>
    public readonly struct AIDecisionContext
    {
        public AIDecisionContext(SportKind sport, MatchMode mode, MatchStateSnapshot snapshot, MatchCommand candidateCommand)
        {
            Sport = sport;
            Mode = mode;
            Snapshot = snapshot;
            CandidateCommand = candidateCommand;
        }

        public SportKind Sport { get; }
        public MatchMode Mode { get; }
        public MatchStateSnapshot Snapshot { get; }
        public MatchCommand CandidateCommand { get; }
    }

    /// <summary>
    /// AI 决策结果。RiskPreference 表示倾向更保守或更冒险，不代表任何竞技数值加成。
    /// </summary>
    public readonly struct AIDecisionResult
    {
        public AIDecisionResult(MatchCommand command, float riskPreference, string explanation)
        {
            Command = command;
            RiskPreference = Math.Clamp(riskPreference, 0f, 1f);
            Explanation = explanation ?? string.Empty;
            StatModifier = CompetitiveStatModifier.None;
        }

        public MatchCommand Command { get; }
        public float RiskPreference { get; }
        public string Explanation { get; }
        public CompetitiveStatModifier StatModifier { get; }
        public bool GrantsCompetitiveAdvantage => StatModifier != CompetitiveStatModifier.None;
    }

    /// <summary>
    /// 公平 AI 决策服务。不同难度只改变保守程度，最终指令仍走同一套服务端规则复核。
    /// </summary>
    public sealed class FairAIDecisionService
    {
        public AIDecisionResult Decide(AIDifficulty difficulty, AIDecisionContext context)
        {
            float risk = difficulty switch
            {
                AIDifficulty.Easy => 0.2f,
                AIDifficulty.Normal => 0.45f,
                AIDifficulty.Hard => 0.7f,
                AIDifficulty.Expert => 0.85f,
                _ => 0.45f
            };

            string explanation = difficulty switch
            {
                AIDifficulty.Easy => "保守选择，降低复杂决策频率，不改变命中、速度或体力。",
                AIDifficulty.Normal => "均衡选择，按当前局势提交普通风险意图。",
                AIDifficulty.Hard => "更积极寻找高价值意图，但仍不获得任何数值加成。",
                AIDifficulty.Expert => "高风险高收益策略倾向，所有结果仍由服务端权威复核。",
                _ => "默认公平策略。"
            };

            return new AIDecisionResult(context.CandidateCommand, risk, explanation);
        }
    }
}
