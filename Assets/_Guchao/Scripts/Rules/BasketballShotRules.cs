using UnityEngine;

namespace GuchaoSportsChronicle.Rules
{
    /// <summary>
    /// 投篮质量等级。它服务于反馈和规则溯源，不是角色战力，也不能被付费外观修改。
    /// </summary>
    public enum BasketballShotGrade
    {
        Invalid = 0,
        Miss = 1,
        ContestedMake = 2,
        GoodMake = 3,
        GreenMake = 4
    }

    /// <summary>
    /// 篮球训练赛的出手规则参数。
    /// 这些数值只描述玩法边界，不能由付费外观、称号或皮肤修改。
    /// </summary>
    public readonly struct BasketballShotRuleConfig
    {
        public BasketballShotRuleConfig(float maxShotDistance, float hoopRadius, float minPlanningSeconds, float maxPlanningSeconds)
        {
            MaxShotDistance = Mathf.Max(0.1f, maxShotDistance);
            HoopRadius = Mathf.Max(0.05f, hoopRadius);
            MinPlanningSeconds = Mathf.Max(0f, minPlanningSeconds);
            MaxPlanningSeconds = Mathf.Max(MinPlanningSeconds + 0.1f, maxPlanningSeconds);
        }

        public float MaxShotDistance { get; }
        public float HoopRadius { get; }
        public float MinPlanningSeconds { get; }
        public float MaxPlanningSeconds { get; }

        public static BasketballShotRuleConfig TrainingDefault => new(
            maxShotDistance: 12f,
            hoopRadius: 0.75f,
            minPlanningSeconds: 0.2f,
            maxPlanningSeconds: 5f);
    }

    /// <summary>
    /// 一次投篮计划。所有坐标使用世界空间，Y 轴差异不参与当前训练赛距离判定。
    /// </summary>
    public readonly struct BasketballShotPlan
    {
        public BasketballShotPlan(Vector3 shooterPosition, Vector3 plannedLandingPoint, Vector3 hoopPosition, double planningSeconds)
            : this(shooterPosition, plannedLandingPoint, hoopPosition, planningSeconds, 0f, false)
        {
        }

        public BasketballShotPlan(
            Vector3 shooterPosition,
            Vector3 plannedLandingPoint,
            Vector3 hoopPosition,
            double planningSeconds,
            float defenderContest01,
            bool greenTimingLocked)
        {
            ShooterPosition = shooterPosition;
            PlannedLandingPoint = plannedLandingPoint;
            HoopPosition = hoopPosition;
            PlanningSeconds = planningSeconds;
            DefenderContest01 = Mathf.Clamp01(defenderContest01);
            GreenTimingLocked = greenTimingLocked;
        }

        public Vector3 ShooterPosition { get; }
        public Vector3 PlannedLandingPoint { get; }
        public Vector3 HoopPosition { get; }
        public double PlanningSeconds { get; }
        public float DefenderContest01 { get; }
        public bool GreenTimingLocked { get; }
    }

    /// <summary>
    /// 投篮判定结果。ResultReason 用于 UI 提示和后续服务端日志排查。
    /// </summary>
    public readonly struct BasketballShotResult
    {
        public BasketballShotResult(bool isValid, bool isMadeBasket, int funScore, string resultReason)
            : this(isValid, isMadeBasket, funScore, resultReason, BasketballShotGrade.Invalid, 0f, 0f)
        {
        }

        public BasketballShotResult(
            bool isValid,
            bool isMadeBasket,
            int funScore,
            string resultReason,
            BasketballShotGrade grade,
            float targetErrorMeters,
            float defenderContest01)
        {
            IsValid = isValid;
            IsMadeBasket = isMadeBasket;
            FunScore = Mathf.Clamp(funScore, 0, 100);
            ResultReason = resultReason;
            Grade = grade;
            TargetErrorMeters = Mathf.Max(0f, targetErrorMeters);
            DefenderContest01 = Mathf.Clamp01(defenderContest01);
        }

        public bool IsValid { get; }
        public bool IsMadeBasket { get; }
        public int FunScore { get; }
        public string ResultReason { get; }
        public BasketballShotGrade Grade { get; }
        public float TargetErrorMeters { get; }
        public float DefenderContest01 { get; }
    }

    /// <summary>
    /// 本地权威规则替身。后续接入服务端时应保持输入输出结构稳定，由网络层替换实现。
    /// </summary>
    public sealed class BasketballShotRuleEvaluator
    {
        private readonly BasketballShotRuleConfig config;

        public BasketballShotRuleEvaluator(BasketballShotRuleConfig config)
        {
            this.config = config;
        }

        public BasketballShotResult Evaluate(BasketballShotPlan plan)
        {
            float shotDistance = HorizontalDistance(plan.ShooterPosition, plan.HoopPosition);
            if (shotDistance > config.MaxShotDistance)
            {
                return new BasketballShotResult(false, false, 0, "距离太远，无法确认出手。", BasketballShotGrade.Invalid, shotDistance, plan.DefenderContest01);
            }

            if (plan.PlanningSeconds < config.MinPlanningSeconds)
            {
                return new BasketballShotResult(false, false, 0, "规划过快，请先拖拽瞄准。", BasketballShotGrade.Invalid, 0f, plan.DefenderContest01);
            }

            if (plan.PlanningSeconds > config.MaxPlanningSeconds)
            {
                return new BasketballShotResult(false, false, 10, "犹豫太久，机会溜走了。", BasketballShotGrade.Invalid, 0f, plan.DefenderContest01);
            }

            float targetError = HorizontalDistance(plan.PlannedLandingPoint, plan.HoopPosition);
            float contestedRadius = Mathf.Max(config.HoopRadius * 0.64f, config.HoopRadius - plan.DefenderContest01 * 0.18f);
            bool madeBasket = plan.GreenTimingLocked || targetError <= contestedRadius;
            BasketballShotGrade grade = ResolveGrade(plan, targetError, contestedRadius, madeBasket);
            int score = madeBasket
                ? Mathf.RoundToInt(Mathf.Lerp(100f, 78f, Mathf.Clamp01(targetError / config.HoopRadius)) - plan.DefenderContest01 * 4f)
                : Mathf.RoundToInt(Mathf.Lerp(55f, 20f, Mathf.Clamp01(targetError / (config.HoopRadius * 3f))));

            string reason = BuildReason(grade, targetError, plan.DefenderContest01);
            return new BasketballShotResult(true, madeBasket, score, reason, grade, targetError, plan.DefenderContest01);
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static BasketballShotGrade ResolveGrade(BasketballShotPlan plan, float targetError, float contestedRadius, bool madeBasket)
        {
            if (!madeBasket)
            {
                return BasketballShotGrade.Miss;
            }

            if (plan.GreenTimingLocked && targetError <= 0.05f)
            {
                return BasketballShotGrade.GreenMake;
            }

            if (plan.DefenderContest01 >= 0.62f)
            {
                return BasketballShotGrade.ContestedMake;
            }

            return targetError <= contestedRadius ? BasketballShotGrade.GoodMake : BasketballShotGrade.Miss;
        }

        private static string BuildReason(BasketballShotGrade grade, float targetError, float defenderContest01)
        {
            int contestPercent = Mathf.RoundToInt(defenderContest01 * 100f);
            return grade switch
            {
                BasketballShotGrade.GreenMake => $"绿色热区命中：落点锁定篮筐，防守压力 {contestPercent}%，规则层确认有效。",
                BasketballShotGrade.GoodMake => $"命中：落点误差 {targetError:0.00}m，防守压力 {contestPercent}%，路线规划有效。",
                BasketballShotGrade.ContestedMake => $"顶着防守命中：落点误差 {targetError:0.00}m，防守压力 {contestPercent}%，未获得任何数值加成。",
                BasketballShotGrade.Miss => $"偏出：落点误差 {targetError:0.00}m，防守压力 {contestPercent}%，需要把偏移调回绿色区。",
                _ => "投篮计划未通过规则复核。"
            };
        }
    }
}
