namespace GuchaoSportsChronicle.Rules
{
    /// <summary>
    /// 篮球训练判罚结果。合法命中生成计分事件，非法计划生成违例，两者不会同时作为最终结论出现。
    /// </summary>
    public readonly struct BasketballOfficiatingResult
    {
        public BasketballOfficiatingResult(BasketballShotResult shotResult, ScoringEvent? scoringEvent, RuleViolation? violation, OfficiatingTrace trace)
        {
            ShotResult = shotResult;
            ScoringEvent = scoringEvent;
            Violation = violation;
            Trace = trace;
        }

        public BasketballShotResult ShotResult { get; }
        public ScoringEvent? ScoringEvent { get; }
        public RuleViolation? Violation { get; }
        public OfficiatingTrace Trace { get; }
    }

    /// <summary>
    /// 篮球规则事件工厂。保留现有 BasketballShotRuleEvaluator，只在其输出上补充计分和判罚溯源。
    /// </summary>
    public static class BasketballOfficiating
    {
        public static BasketballOfficiatingResult BuildTrainingShotEvent(
            BasketballShotRuleEvaluator evaluator,
            BasketballShotPlan plan,
            int frameIndex,
            string offensiveTeamId)
        {
            BasketballShotResult shotResult = evaluator.Evaluate(plan);
            OfficiatingTrace trace = new(
                "basketball.training.shot",
                "篮球训练投篮由服务端按距离、规划时长和篮筐落点复核。",
                shotResult.ResultReason,
                frameIndex);

            if (!shotResult.IsValid)
            {
                RuleViolation violation = RuleViolation.Create(
                    SportKind.Basketball,
                    "basketball.training.invalid_shot_plan",
                    shotResult.ResultReason,
                    frameIndex,
                    trace);

                return new BasketballOfficiatingResult(shotResult, null, violation, violation.Trace);
            }

            if (!shotResult.IsMadeBasket)
            {
                return new BasketballOfficiatingResult(shotResult, null, null, trace);
            }

            ScoringEvent scoringEvent = new(
                SportKind.Basketball,
                offensiveTeamId,
                points: 2,
                frameIndex,
                "训练普通投篮命中，记 2 分。",
                trace);

            return new BasketballOfficiatingResult(shotResult, scoringEvent, null, scoringEvent.Trace);
        }
    }
}
