using UnityEngine;

namespace GuchaoSportsChronicle.Rules
{
    /// <summary>
    /// 单项运动的可调规则参数。
    /// 本地客户端只用它做预览与基础校验，正式结算仍应由权威规则服务复核。
    /// </summary>
    [CreateAssetMenu(menuName = "Guchao/Rules/Match Rule Set", fileName = "MatchRuleSet")]
    public sealed class MatchRuleSet : ScriptableObject
    {
        [SerializeField] private SportKind sport = SportKind.Basketball;
        [SerializeField, Min(120f)] private float matchDurationSeconds = 180f;
        [SerializeField, Min(0.25f)] private float minPlanDistance = 0.5f;
        [SerializeField, Min(1f)] private float maxPlanDistance = 12f;
        [SerializeField, Min(0.1f)] private float targetConfirmRadius = 0.75f;
        [SerializeField, Min(0.1f)] private float previewLineHeight = 0.08f;

        public SportKind Sport => sport;
        public float MatchDurationSeconds => matchDurationSeconds;
        public float MinPlanDistance => minPlanDistance;
        public float MaxPlanDistance => maxPlanDistance;
        public float TargetConfirmRadius => targetConfirmRadius;
        public float PreviewLineHeight => previewLineHeight;

        public bool IsPlanDistanceAllowed(float distance)
        {
            return distance >= minPlanDistance && distance <= maxPlanDistance;
        }

        public float ClampPlanDistance(float distance)
        {
            return Mathf.Clamp(distance, minPlanDistance, maxPlanDistance);
        }
    }
}
