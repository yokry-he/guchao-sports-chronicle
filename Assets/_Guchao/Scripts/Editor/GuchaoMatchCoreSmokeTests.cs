#if UNITY_EDITOR
using System;
using GuchaoSportsChronicle.AI;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Realtime;
using GuchaoSportsChronicle.Rules;
using UnityEngine;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// Subagent_B 对局核心冒烟测试。它验证公平 AI、服务端权威、帧同步校验和篮球判罚扩展的基础契约。
    /// </summary>
    public static class GuchaoMatchCoreSmokeTests
    {
        public static void RunAll()
        {
            VerifyFairAiDoesNotGrantStatBonuses();
            VerifyFrameSyncChecksumIsStable();
            VerifyAuthoritativeResultOverridesLocalPreview();
            VerifyBasketballEventsAndTraceCanBeGenerated();
            VerifyBasketballShotFeedbackExplainsGreenAndContest();
            VerifyBasketballDuelScoringKeepsFairState();

            UnityEngine.Debug.Log("Guchao match core smoke tests passed.");
        }

        private static void VerifyFairAiDoesNotGrantStatBonuses()
        {
            FairAIDecisionService service = new();
            AIDecisionContext context = new(
                SportKind.Basketball,
                MatchMode.HumanVsAI,
                new MatchStateSnapshot("match-ai", SportKind.Basketball, 96, 12.5, 10, 10, "Tie"),
                new MatchCommand("cmd-ai", "ai", 96, MatchCommandKind.MovePlan, new Vector3(1f, 0f, 2f), new Vector3(2f, 0f, 3f), 1.1));

            AIDecisionResult easy = service.Decide(AIDifficulty.Easy, context);
            AIDecisionResult hard = service.Decide(AIDifficulty.Hard, context);

            Require(easy.StatModifier == CompetitiveStatModifier.None, "AI 简单档不能获得数值修正。");
            Require(hard.StatModifier == CompetitiveStatModifier.None, "AI 困难档不能获得数值修正。");
            Require(easy.RiskPreference < hard.RiskPreference, "AI 难度只能影响风险偏好和决策保守程度。");
        }

        private static void VerifyFrameSyncChecksumIsStable()
        {
            MatchStateSnapshot snapshot = new("match-sync", SportKind.Basketball, 240, 38.5, 21, 20, "HomeAdvantage");
            MatchCommand command = new("cmd-sync", "player-1", 240, MatchCommandKind.ShootPlan, Vector3.zero, new Vector3(0.25f, 0f, 0.1f), 1.4);

            FrameSyncChecksum first = FrameSyncChecksum.Calculate(snapshot, command);
            FrameSyncChecksum second = FrameSyncChecksum.Calculate(snapshot, command);

            Require(first.Value == second.Value, "同一帧状态和指令应生成稳定 checksum。");
            Require(first.FrameIndex == 240, "checksum 应携带被校验的帧号。");
        }

        private static void VerifyAuthoritativeResultOverridesLocalPreview()
        {
            MatchStateSnapshot localPreview = new("match-auth", SportKind.Basketball, 8, 2.1, 2, 0, "LocalMade");
            MatchStateSnapshot serverSnapshot = new("match-auth", SportKind.Basketball, 9, 2.3, 0, 0, "ServerRejected");
            RuleViolation violation = RuleViolation.Create(
                SportKind.Basketball,
                "basketball.out_of_range",
                "投篮距离超过训练规则上限。",
                9,
                OfficiatingTrace.FromRule("basketball.shot.distance", "服务端复核投篮距离。"));

            AuthoritativeMatchResult result = AuthoritativeMatchResult.ServerReviewed(
                accepted: false,
                authoritativeSnapshot: serverSnapshot,
                localPreviewSnapshot: localPreview,
                violation: violation,
                trace: violation.Trace);

            Require(!result.Accepted, "服务端拒绝时结果必须标记为未接受。");
            Require(result.FinalSnapshot.ScoreHome == 0, "最终比分必须以服务端权威快照为准。");
            Require(result.LocalPreviewSnapshot.ScoreHome == 2, "本地预览应保留用于表现层回滚或提示。");
            Require(result.Trace.RuleId == "basketball.shot.distance", "权威结果应保留判罚溯源。");
        }

        private static void VerifyBasketballEventsAndTraceCanBeGenerated()
        {
            BasketballShotRuleEvaluator evaluator = new(BasketballShotRuleConfig.TrainingDefault);
            BasketballShotPlan madePlan = new(
                shooterPosition: new Vector3(0f, 0f, -4f),
                plannedLandingPoint: new Vector3(0.05f, 0f, 0.1f),
                hoopPosition: Vector3.zero,
                planningSeconds: 1.2);

            BasketballOfficiatingResult made = BasketballOfficiating.BuildTrainingShotEvent(
                evaluator,
                madePlan,
                frameIndex: 32,
                offensiveTeamId: "home");

            Require(made.ScoringEvent.HasValue, "命中投篮应生成计分事件。");
            Require(made.ScoringEvent.Value.Points == 2, "训练篮球普通命中应记 2 分。");
            Require(!made.Violation.HasValue, "合法命中不应生成违例。");
            Require(made.Trace.RuleId == "basketball.training.shot", "篮球事件应带可溯源规则 ID。");

            BasketballShotPlan rushedPlan = new(
                shooterPosition: new Vector3(0f, 0f, -4f),
                plannedLandingPoint: Vector3.zero,
                hoopPosition: Vector3.zero,
                planningSeconds: 0.01);

            BasketballOfficiatingResult rushed = BasketballOfficiating.BuildTrainingShotEvent(
                evaluator,
                rushedPlan,
                frameIndex: 33,
                offensiveTeamId: "home");

            Require(rushed.Violation.HasValue, "过快规划应生成违例溯源。");
            Require(!rushed.ScoringEvent.HasValue, "非法计划不能生成计分事件。");
        }

        private static void VerifyBasketballShotFeedbackExplainsGreenAndContest()
        {
            BasketballShotRuleEvaluator evaluator = new(BasketballShotRuleConfig.TrainingDefault);
            BasketballShotPlan greenPlan = new(
                shooterPosition: BasketballCourtSpec.DefaultShooterPosition,
                plannedLandingPoint: BasketballCourtSpec.HoopProjection,
                hoopPosition: BasketballCourtSpec.HoopProjection,
                planningSeconds: 1.1,
                defenderContest01: 0.78f,
                greenTimingLocked: true);

            BasketballShotResult green = evaluator.Evaluate(greenPlan);
            Require(green.IsMadeBasket, "绿色锁定投篮必须稳定命中。");
            Require(green.Grade == BasketballShotGrade.GreenMake, "绿色锁定投篮必须生成绿色命中等级。");
            Require(green.ResultReason.Contains("防守压力", StringComparison.Ordinal), "投篮反馈必须解释 AI 防守压力。");

            BasketballShotPlan missPlan = new(
                shooterPosition: BasketballCourtSpec.DefaultShooterPosition,
                plannedLandingPoint: BasketballCourtSpec.HoopProjection + new Vector3(2.3f, 0f, 0.1f),
                hoopPosition: BasketballCourtSpec.HoopProjection,
                planningSeconds: 1.1,
                defenderContest01: 0.35f,
                greenTimingLocked: false);

            BasketballShotResult miss = evaluator.Evaluate(missPlan);
            Require(!miss.IsMadeBasket, "明显偏离篮筐的出手不能命中。");
            Require(miss.Grade == BasketballShotGrade.Miss, "偏离篮筐的出手应生成偏出等级。");
            Require(miss.TargetErrorMeters > BasketballShotRuleConfig.TrainingDefault.HoopRadius, "偏出结果必须记录可解释落点误差。");
        }

        private static void VerifyBasketballDuelScoringKeepsFairState()
        {
            BasketballDuelScoringService service = new();
            BasketballDuelState opening = BasketballDuelState.CreateOpening(targetScore: 5);
            BasketballShotResult made = new(
                isValid: true,
                isMadeBasket: true,
                funScore: 96,
                resultReason: "绿色热区命中。",
                grade: BasketballShotGrade.GreenMake,
                targetErrorMeters: 0f,
                defenderContest01: 0.4f);

            BasketballDuelState afterMade = service.ApplyPlayerShot(opening, made, pointValue: 2);
            Require(afterMade.PlayerScore == 2, "合法命中应按真实分值更新玩家比分。");
            Require(afterMade.AiScore == 0, "AI 防守压力不能自动变成 AI 得分或战力收益。");
            Require(afterMade.RoundIndex == 2, "合法回合结算后应进入下一回合。");
            Require(service.BuildScoreboard(afterMade).Contains("玩家 2:0 AI", StringComparison.Ordinal), "比分板文案必须展示玩家和 AI 分数。");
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
