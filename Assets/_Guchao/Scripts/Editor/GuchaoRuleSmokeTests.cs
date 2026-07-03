#if UNITY_EDITOR
using GuchaoSportsChronicle.Rules;
using UnityEditor;
using UnityEngine;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// 轻量 Editor 验证入口，避免早期项目在没有完整测试框架时失去规则回归保护。
    /// </summary>
    public static class GuchaoRuleSmokeTests
    {
        public static void RunAll()
        {
            BasketballShotRuleEvaluator evaluator = new(new BasketballShotRuleConfig(
                maxShotDistance: 12f,
                hoopRadius: 0.75f,
                minPlanningSeconds: 0.2f,
                maxPlanningSeconds: 5f));

            BasketballShotResult cleanShot = evaluator.Evaluate(new BasketballShotPlan(
                shooterPosition: new Vector3(0f, 0f, -4f),
                plannedLandingPoint: new Vector3(0.1f, 0f, 0.1f),
                hoopPosition: Vector3.zero,
                planningSeconds: 1.2f));

            Require(cleanShot.IsValid, "合理投篮计划应被接受。");
            Require(cleanShot.IsMadeBasket, "目标点接近篮筐时应判定命中。");
            Require(cleanShot.FunScore >= 80, "干净命中应获得较高趣味分。");

            BasketballShotResult overDistance = evaluator.Evaluate(new BasketballShotPlan(
                shooterPosition: new Vector3(0f, 0f, -24f),
                plannedLandingPoint: Vector3.zero,
                hoopPosition: Vector3.zero,
                planningSeconds: 1f));

            Require(!overDistance.IsValid, "超过最大出手距离的计划应被拒绝。");
            Require(!overDistance.IsMadeBasket, "非法计划不能命中。");

            BasketballShotResult rushedShot = evaluator.Evaluate(new BasketballShotPlan(
                shooterPosition: new Vector3(0f, 0f, -4f),
                plannedLandingPoint: Vector3.zero,
                hoopPosition: Vector3.zero,
                planningSeconds: 0.05f));

            Require(!rushedShot.IsValid, "规划时间过短应被拒绝，避免连点微操。");

            UnityEngine.Debug.Log("Guchao rule smoke tests passed.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new System.InvalidOperationException(message);
            }
        }
    }
}
#endif
