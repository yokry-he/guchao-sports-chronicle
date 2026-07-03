using System;
using GuchaoSportsChronicle.Rules;

namespace GuchaoSportsChronicle.Match
{
    /// <summary>
    /// 篮球 1v1 竖切片阶段。当前只做半场攻框闭环，后续联机模式仍使用同一状态快照扩展。
    /// </summary>
    public enum BasketballDuelPhase
    {
        Planning = 0,
        ShotInFlight = 1,
        RoundSettled = 2,
        Finished = 3
    }

    /// <summary>
    /// 1v1 半场对局记分状态。它只保存规则结果，不保存任何付费、外观或战力字段。
    /// </summary>
    public readonly struct BasketballDuelState
    {
        public BasketballDuelState(
            int playerScore,
            int aiScore,
            int roundIndex,
            int targetScore,
            BasketballDuelPhase phase,
            string possessionTeamId,
            string lastExplanation)
        {
            PlayerScore = Math.Max(0, playerScore);
            AiScore = Math.Max(0, aiScore);
            RoundIndex = Math.Max(1, roundIndex);
            TargetScore = Math.Max(1, targetScore);
            Phase = phase;
            PossessionTeamId = possessionTeamId ?? "home";
            LastExplanation = lastExplanation ?? string.Empty;
        }

        public int PlayerScore { get; }
        public int AiScore { get; }
        public int RoundIndex { get; }
        public int TargetScore { get; }
        public BasketballDuelPhase Phase { get; }
        public string PossessionTeamId { get; }
        public string LastExplanation { get; }
        public bool IsFinished => Phase == BasketballDuelPhase.Finished || PlayerScore >= TargetScore || AiScore >= TargetScore;

        public static BasketballDuelState CreateOpening(int targetScore)
        {
            return new BasketballDuelState(0, 0, 1, targetScore, BasketballDuelPhase.Planning, "home", "玩家球权：拖动规划第一回合。");
        }
    }

    /// <summary>
    /// 篮球 1v1 竖切片结算器。AI 防守只作为规则输入的压力解释，不给予 AI 数值战力。
    /// </summary>
    public sealed class BasketballDuelScoringService
    {
        public BasketballDuelState ApplyPlayerShot(BasketballDuelState current, BasketballShotResult shotResult, int pointValue)
        {
            int nextPlayerScore = current.PlayerScore;
            string explanation;

            if (!shotResult.IsValid)
            {
                explanation = "规则拒绝：本回合不计分，继续玩家球权重试。";
                return new BasketballDuelState(
                    nextPlayerScore,
                    current.AiScore,
                    current.RoundIndex,
                    current.TargetScore,
                    BasketballDuelPhase.RoundSettled,
                    "home",
                    explanation);
            }

            if (shotResult.IsMadeBasket)
            {
                nextPlayerScore += Math.Max(1, pointValue);
                explanation = $"玩家 +{pointValue}：{shotResult.ResultReason}";
            }
            else
            {
                explanation = $"未得分：{shotResult.ResultReason}";
            }

            BasketballDuelPhase nextPhase = nextPlayerScore >= current.TargetScore
                ? BasketballDuelPhase.Finished
                : BasketballDuelPhase.RoundSettled;

            return new BasketballDuelState(
                nextPlayerScore,
                current.AiScore,
                current.RoundIndex + 1,
                current.TargetScore,
                nextPhase,
                "home",
                explanation);
        }

        public string BuildScoreboard(BasketballDuelState state)
        {
            string phase = state.IsFinished ? "结束" : $"R{state.RoundIndex}";
            return $"1v1 攻框｜{phase}\n玩家 {state.PlayerScore}:{state.AiScore} AI｜目标{state.TargetScore}";
        }
    }
}
