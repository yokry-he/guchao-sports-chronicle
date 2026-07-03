using GuchaoSportsChronicle.Input;
using GuchaoSportsChronicle.Rules;
using UnityEngine;

namespace GuchaoSportsChronicle.Gameplay
{
    /// <summary>
    /// 将拖拽规划转换为世界空间预览线。
    /// 后续篮球、足球等具体玩法只消费确认后的计划，不直接读取触摸细节。
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class PlannedActionPreview : MonoBehaviour
    {
        [SerializeField] private Camera playCamera;
        [SerializeField] private MatchRuleSet ruleSet;
        [SerializeField] private LayerMask planningSurfaceMask = ~0;
        [SerializeField] private Transform landingMarker;

        private LineRenderer lineRenderer;
        private Color validStartColor = new(0.2f, 0.95f, 0.8f, 1f);
        private Color validEndColor = new(1f, 0.78f, 0.22f, 1f);
        private Color invalidColor = new(1f, 0.22f, 0.18f, 1f);
        private MatchRuleSet runtimeFallbackRuleSet;

        public Vector3 LastStart { get; private set; }
        public Vector3 LastEnd { get; private set; }
        public float LastPower01 { get; private set; }
        public float LastAimOffsetMeters { get; private set; }
        public float LastTargetErrorMeters { get; private set; }
        public bool LastIsSweetSpot { get; private set; }

        private void Awake()
        {
            EnsureLineRenderer();
            SetMarkerVisible(false);
        }

        public bool TryPreview(TouchPlanCommand command)
        {
            return TryPreview(command, BasketballCourtSpec.DefaultShooterPosition);
        }

        public bool TryPreview(TouchPlanCommand command, Vector3 worldStart)
        {
            EnsureLineRenderer();
            MatchRuleSet activeRuleSet = GetActiveRuleSet();
            if (playCamera == null || activeRuleSet == null)
            {
                lineRenderer.enabled = false;
                SetMarkerVisible(false);
                return false;
            }

            Vector3 start = new(worldStart.x, 0f, worldStart.z);
            Vector2 drag = command.ScreenDelta;
            float dragMagnitude = drag.magnitude;
            if (dragMagnitude < 32f)
            {
                lineRenderer.enabled = false;
                SetMarkerVisible(false);
                return false;
            }

            Vector3 hoopProjection = BasketballCourtSpec.HoopProjection;
            Vector3 hoopDirection = hoopProjection - start;
            hoopDirection.y = 0f;
            float distanceToHoop = hoopDirection.magnitude;
            Vector3 forward = distanceToHoop > Mathf.Epsilon ? hoopDirection.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            float horizontalOffset = Mathf.Clamp(drag.x / screenWidth * 4.2f, -2.2f, 2.2f);
            float power01 = Mathf.Clamp01(drag.y / (screenHeight * 0.28f));
            float distanceScale = Mathf.Lerp(0.55f, 1.08f, power01);
            Vector3 rawEnd = start + forward * distanceToHoop * distanceScale + right * horizontalOffset;

            float targetError = Vector3.Distance(new Vector3(rawEnd.x, 0f, rawEnd.z), hoopProjection);
            bool sweetSpot = power01 >= 0.54f && power01 <= 1f && Mathf.Abs(horizontalOffset) <= 1.05f;
            Vector3 end = sweetSpot
                ? hoopProjection
                : rawEnd;
            float distance = Vector3.Distance(start, end);
            end = start + (end - start).normalized * activeRuleSet.ClampPlanDistance(distance);
            bool allowed = activeRuleSet.IsPlanDistanceAllowed(distance) && BasketballCourtSpec.IsInBounds(end);

            LastStart = start;
            LastEnd = end;
            LastPower01 = power01;
            LastAimOffsetMeters = horizontalOffset;
            LastTargetErrorMeters = Vector3.Distance(new Vector3(end.x, 0f, end.z), hoopProjection);
            LastIsSweetSpot = sweetSpot && LastTargetErrorMeters <= BasketballShotRuleConfig.TrainingDefault.HoopRadius;
            DrawArc(start, end, allowed);
            MoveLandingMarker(end, allowed, LastIsSweetSpot);
            lineRenderer.enabled = true;

            return allowed;
        }

        private void EnsureLineRenderer()
        {
            if (lineRenderer != null)
            {
                return;
            }

            lineRenderer = GetComponent<LineRenderer>();
            lineRenderer.positionCount = 12;
            lineRenderer.enabled = false;
        }

        public void Hide()
        {
            if (lineRenderer != null)
            {
                lineRenderer.enabled = false;
            }

            SetMarkerVisible(false);
        }

        private void DrawArc(Vector3 start, Vector3 end, bool allowed)
        {
            Color startColor = allowed ? validStartColor : invalidColor;
            Color endColor = allowed ? validEndColor : invalidColor;
            lineRenderer.startColor = startColor;
            lineRenderer.endColor = endColor;

            Vector3 elevatedStart = start + Vector3.up * 1.55f;
            Vector3 elevatedEnd = end + Vector3.up * BasketballCourtSpec.HoopHeightMeters;
            int count = Mathf.Max(8, lineRenderer.positionCount);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float arc = Mathf.Sin(t * Mathf.PI) * 1.15f;
                Vector3 point = Vector3.Lerp(elevatedStart, elevatedEnd, t) + Vector3.up * arc;
                lineRenderer.SetPosition(i, point);
            }
        }

        private void MoveLandingMarker(Vector3 end, bool allowed, bool sweetSpot)
        {
            if (landingMarker == null)
            {
                return;
            }

            landingMarker.position = end + Vector3.up * 0.035f;
            float targetScale = allowed ? 0.62f : 0.42f;
            landingMarker.localScale = new Vector3(targetScale, 0.018f, targetScale);
            Renderer renderer = landingMarker.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial.color = sweetSpot
                    ? new Color(0.35f, 1f, 0.28f, 1f)
                    : allowed ? validEndColor : invalidColor;
            }

            SetMarkerVisible(true);
        }

        private void SetMarkerVisible(bool visible)
        {
            if (landingMarker != null)
            {
                landingMarker.gameObject.SetActive(visible);
            }
        }

        private bool TryProject(Vector2 screenPosition, out Vector3 worldPosition)
        {
            Ray ray = playCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 250f, planningSurfaceMask))
            {
                worldPosition = hit.point;
                return true;
            }

            worldPosition = default;
            return false;
        }

        private MatchRuleSet GetActiveRuleSet()
        {
            if (ruleSet != null)
            {
                return ruleSet;
            }

            if (runtimeFallbackRuleSet == null)
            {
                runtimeFallbackRuleSet = ScriptableObject.CreateInstance<MatchRuleSet>();
                runtimeFallbackRuleSet.name = "Runtime Basketball Training RuleSet Fallback";
            }

            return runtimeFallbackRuleSet;
        }
    }
}
