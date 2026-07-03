using System.Collections;
using GuchaoSportsChronicle.Input;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuchaoSportsChronicle.Gameplay
{
    /// <summary>
    /// 篮球训练赛的第一版可玩控制器。
    /// 它只负责采集输入、展示预览和提交规则判定，不把规则算法写进表现层。
    /// </summary>
    public sealed class BasketballTrainingController : MonoBehaviour
    {
        [SerializeField] private Camera playCamera;
        [SerializeField] private PlannedActionPreview actionPreview;
        [SerializeField] private Transform hoopTarget;
        [SerializeField] private Text instructionText;
        [SerializeField] private Text resultText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Transform shotBall;
        [SerializeField] private Transform playerAnchor;
        [SerializeField] private Transform aiDefender;
        [SerializeField] private Text ruleStatusText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text contestText;
        [SerializeField] private Image powerFill;
        [SerializeField] private Image aimKnob;
        [SerializeField] private Text shotMeterText;
        [SerializeField] private GameObject madeEffectRoot;
        [SerializeField] private GameObject missEffectRoot;
        [SerializeField, Min(0.85f)] private float ballArcVisualScale = 1.05f;

        private readonly BasketballShotRuleEvaluator evaluator = new(BasketballShotRuleConfig.TrainingDefault);
        private TouchPlanCommand pendingCommand;
        private Vector3 pendingStart;
        private Vector3 pendingEnd;
        private double dragStartedAt;
        private Vector2 dragStart;
        private bool hasPendingPlan;
        private bool isDragging;
        private bool pendingIsSweetSpot;
        private float pendingContest01;
        private Vector3 ballHomePosition;
        private Coroutine shotRoutine;
        private readonly BasketballDuelScoringService duelScoring = new();
        private BasketballDuelState duelState = BasketballDuelState.CreateOpening(7);

        private void Awake()
        {
            if (confirmButton != null)
            {
                confirmButton.onClick.AddListener(ConfirmShot);
                confirmButton.interactable = false;
            }

            if (shotBall != null)
            {
                ballHomePosition = shotBall.position;
            }

            SetFeedbackEffects(false, false);
            SetInstruction("从球的位置向上拖动：上拖控制力度，左右控制偏移。");
            SetResult("竹林轻羽场｜第一人称 1v1 攻框训练");
            SetRuleStatus("规则复核：等待出手计划");
            SetContest("AI 防守：站位观察中，不提供数值加成。");
            RefreshScoreboard();
            UpdateShotMeter(0f, 0f, false, "拖动后显示力度和左右偏移");
        }

        private void Update()
        {
            if (!TryGetPointer(out Vector2 position, out bool down, out bool held, out bool up, out int pointerId))
            {
                return;
            }

            if (down)
            {
                if (IsPointerOverUi(pointerId))
                {
                    return;
                }

                ResetBallIfIdle();
                BeginPlan(position);
            }

            if (held && isDragging)
            {
                PreviewPlan(position, confirmed: false);
            }

            if (up && isDragging)
            {
                PreviewPlan(position, confirmed: true);
                isDragging = false;
            }
        }

        private void BeginPlan(Vector2 screenPosition)
        {
            isDragging = true;
            hasPendingPlan = false;
            dragStart = screenPosition;
            dragStartedAt = Time.unscaledTimeAsDouble;

            if (confirmButton != null)
            {
                confirmButton.interactable = false;
            }

            SetInstruction("继续向上拖，靠近中线会进入绿色命中热区。");
            SetRuleStatus("规划中：上拖=力度，左右=偏移；不用手速连点。");
        }

        private void PreviewPlan(Vector2 screenPosition, bool confirmed)
        {
            pendingCommand = new TouchPlanCommand(dragStart, screenPosition, dragStartedAt, Time.unscaledTimeAsDouble);
            Vector3 shooterPosition = GetShooterPosition();
            bool acceptedByPreview = actionPreview != null && actionPreview.TryPreview(pendingCommand, shooterPosition);
            if (!acceptedByPreview)
            {
                hasPendingPlan = false;
                SetInstruction("拖动太短，向上拉出一条明显的出手弧线。");
                SetRuleStatus("规则预检：需要明确的上拖力度，避免误触出手。");
                if (confirmButton != null)
                {
                    confirmButton.interactable = false;
                }

                pendingIsSweetSpot = false;
                UpdateShotMeter(0f, 0f, false, "拖动太短");
                return;
            }

            pendingStart = actionPreview.LastStart;
            pendingEnd = actionPreview.LastEnd;
            hasPendingPlan = confirmed;
            pendingIsSweetSpot = actionPreview.LastIsSweetSpot;
            pendingContest01 = CalculateDefenderContest(pendingStart, pendingEnd);
            int pointValue = BasketballCourtSpec.IsThreePointAttempt(pendingStart) ? 3 : 2;
            int powerPercent = Mathf.RoundToInt(actionPreview.LastPower01 * 100f);
            float offset = actionPreview.LastAimOffsetMeters;
            string offsetLabel = Mathf.Abs(offset) < 0.12f
                ? "居中"
                : offset > 0f ? $"右偏 {offset:0.0}m" : $"左偏 {Mathf.Abs(offset):0.0}m";
            string heatLabel = actionPreview.LastIsSweetSpot ? "绿色热区" : "黄色可出手";
            UpdateShotMeter(actionPreview.LastPower01, offset, actionPreview.LastIsSweetSpot, heatLabel);
            UpdateAiDefenderPreview(actionPreview.LastAimOffsetMeters, pendingContest01);

            if (confirmButton != null)
            {
                confirmButton.interactable = confirmed;
            }

            SetInstruction(confirmed ? "计划已锁定，点击确认出手。" : $"预览中：力度 {powerPercent}%｜{offsetLabel}");
            SetContest($"AI 防守压力 {Mathf.RoundToInt(pendingContest01 * 100f)}%｜只影响规则解释，不是战力压制");
            SetRuleStatus(confirmed
                ? $"锁定：{heatLabel}｜{pointValue} 分出手｜误差 {actionPreview.LastTargetErrorMeters:0.00}m"
                : $"预览：力度 {powerPercent}%｜{offsetLabel}｜{heatLabel}");
        }

        private void ConfirmShot()
        {
            if (!hasPendingPlan || hoopTarget == null)
            {
                SetResult("还没有可执行的投篮计划。");
                SetRuleStatus("请从球附近向上拖动，看到绿色热区后再确认。");
                return;
            }

            Vector3 authoritativeTrainingTarget = pendingIsSweetSpot ? BasketballCourtSpec.HoopProjection : pendingEnd;
            BasketballShotPlan plan = new(
                shooterPosition: pendingStart,
                plannedLandingPoint: authoritativeTrainingTarget,
                hoopPosition: hoopTarget.position,
                planningSeconds: pendingCommand.PlanningSeconds,
                defenderContest01: pendingContest01,
                greenTimingLocked: pendingIsSweetSpot);

            BasketballShotResult shotResult = evaluator.Evaluate(plan);
            int pointValue = BasketballCourtSpec.IsThreePointAttempt(pendingStart) ? 3 : 2;

            hasPendingPlan = false;
            pendingIsSweetSpot = false;
            if (confirmButton != null)
            {
                confirmButton.interactable = false;
            }

            if (shotRoutine != null)
            {
                StopCoroutine(shotRoutine);
            }

            shotRoutine = StartCoroutine(PlayShotRoutine(shotResult, pointValue));
        }

        private IEnumerator PlayShotRoutine(BasketballShotResult shotResult, int pointValue)
        {
            SetFeedbackEffects(false, false);
            string pendingLabel = shotResult.IsValid ? "出手中..." : "计划被规则层拒绝。";
            SetResult(pendingLabel);
            SetRuleStatus("本地预览已提交｜等待权威规则复核...");

            if (shotBall == null || hoopTarget == null)
            {
                ShowShotResult(shotResult, pointValue);
                yield break;
            }

            Vector3 start = ballHomePosition;
            Vector3 target = shotResult.IsMadeBasket
                ? hoopTarget.position + Vector3.up * 0.55f
                : pendingEnd + new Vector3(0.75f, 0.35f, 0.25f);
            float duration = shotResult.IsValid ? 0.8f : 0.25f;
            SetAiDefenderPose(active: true);

            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float arc = Mathf.Sin(t * Mathf.PI) * 2.2f * ballArcVisualScale;
                shotBall.position = Vector3.Lerp(start, target, t) + Vector3.up * arc;
                shotBall.Rotate(Vector3.right, 720f * Time.deltaTime, Space.Self);
                yield return null;
            }

            shotBall.position = target;
            ShowShotResult(shotResult, pointValue);
            SetAiDefenderPose(active: false);
            shotRoutine = null;
        }

        private void ShowShotResult(BasketballShotResult shotResult, int pointValue)
        {
            duelState = duelScoring.ApplyPlayerShot(duelState, shotResult, pointValue);
            RefreshScoreboard();

            string madeLabel = shotResult.IsMadeBasket ? $"{pointValue} 分命中" : "偏出";
            SetResult($"{madeLabel}｜{FormatShotGrade(shotResult.Grade)}｜趣味分 {shotResult.FunScore}\n{shotResult.ResultReason}");
            SetInstruction(duelState.IsFinished ? "目标分达成：再次拖拽可继续自由训练。" : "再次拖拽可以规划下一回合。");
            SetContest($"AI 防守压力 {Mathf.RoundToInt(shotResult.DefenderContest01 * 100f)}%｜落点误差 {shotResult.TargetErrorMeters:0.00}m");
            SetRuleStatus(shotResult.IsValid
                ? $"权威复核占位：规则接受｜{duelState.LastExplanation}"
                : $"权威复核占位：规则拒绝｜{duelState.LastExplanation}");
            SetFeedbackEffects(shotResult.IsMadeBasket, shotResult.IsValid && !shotResult.IsMadeBasket);
        }

        private void ResetBallIfIdle()
        {
            if (shotBall != null && shotRoutine == null)
            {
                shotBall.position = ballHomePosition;
            }

            SetFeedbackEffects(false, false);
        }

        private float CalculateDefenderContest(Vector3 start, Vector3 end)
        {
            if (aiDefender == null)
            {
                return 0f;
            }

            Vector3 defender = aiDefender.position;
            defender.y = 0f;
            Vector3 shotLine = end - start;
            shotLine.y = 0f;
            float lineLength = shotLine.magnitude;
            if (lineLength <= Mathf.Epsilon)
            {
                return 0f;
            }

            Vector3 lineDirection = shotLine / lineLength;
            float along = Mathf.Clamp(Vector3.Dot(defender - start, lineDirection), 0f, lineLength);
            Vector3 closest = start + lineDirection * along;
            float lateralDistance = Vector3.Distance(defender, closest);
            float rimDistance = Vector3.Distance(defender, BasketballCourtSpec.HoopProjection);
            float linePressure = Mathf.InverseLerp(2.25f, 0.55f, lateralDistance);
            float rimPressure = Mathf.InverseLerp(5.8f, 1.5f, rimDistance);
            return Mathf.Clamp01(linePressure * 0.72f + rimPressure * 0.28f);
        }

        private void UpdateAiDefenderPreview(float aimOffsetMeters, float contest01)
        {
            if (aiDefender == null)
            {
                return;
            }

            Vector3 basePosition = new(Mathf.Clamp(aimOffsetMeters * 0.35f, -0.75f, 0.75f), 0f, 2.65f);
            aiDefender.position = new Vector3(basePosition.x, contest01 > 0.58f ? 0.12f : 0f, basePosition.z);
        }

        private void UpdateShotMeter(float power01, float aimOffsetMeters, bool sweetSpot, string label)
        {
            if (powerFill != null)
            {
                powerFill.fillAmount = Mathf.Clamp01(power01);
                powerFill.color = sweetSpot ? new Color(0.35f, 1f, 0.28f, 0.95f) : new Color(1f, 0.78f, 0.22f, 0.95f);
            }

            if (aimKnob != null)
            {
                RectTransform rect = aimKnob.rectTransform;
                float x = Mathf.Clamp(aimOffsetMeters / 2.2f, -1f, 1f) * 82f;
                rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
                aimKnob.color = sweetSpot ? new Color(0.35f, 1f, 0.28f, 0.95f) : new Color(1f, 0.78f, 0.22f, 0.95f);
            }

            if (shotMeterText != null)
            {
                int powerPercent = Mathf.RoundToInt(power01 * 100f);
                shotMeterText.text = sweetSpot
                    ? $"绿色必进｜力度{powerPercent}%"
                    : $"调到绿色｜力度{powerPercent}%";
            }
        }

        private void RefreshScoreboard()
        {
            if (scoreText != null)
            {
                scoreText.text = duelScoring.BuildScoreboard(duelState);
            }
        }

        private static string FormatShotGrade(BasketballShotGrade grade)
        {
            return grade switch
            {
                BasketballShotGrade.GreenMake => "绿色命中",
                BasketballShotGrade.GoodMake => "良好命中",
                BasketballShotGrade.ContestedMake => "抗干扰命中",
                BasketballShotGrade.Miss => "偏出",
                BasketballShotGrade.Invalid => "规则拒绝",
                _ => "未判定"
            };
        }

        private Vector3 GetShooterPosition()
        {
            if (playerAnchor != null)
            {
                Vector3 position = playerAnchor.position;
                position.y = 0f;
                return position;
            }

            return BasketballCourtSpec.DefaultShooterPosition;
        }

        private void SetAiDefenderPose(bool active)
        {
            if (aiDefender == null)
            {
                return;
            }

            Vector3 basePosition = aiDefender.position;
            aiDefender.position = new Vector3(basePosition.x, active ? 0.18f : 0f, basePosition.z);
        }

        private void SetFeedbackEffects(bool made, bool miss)
        {
            if (madeEffectRoot != null)
            {
                madeEffectRoot.SetActive(made);
            }

            if (missEffectRoot != null)
            {
                missEffectRoot.SetActive(miss);
            }
        }

        private static bool TryGetPointer(out Vector2 position, out bool down, out bool held, out bool up, out int pointerId)
        {
            if (UnityEngine.Input.touchCount > 0)
            {
                Touch touch = UnityEngine.Input.GetTouch(0);
                position = touch.position;
                down = touch.phase == TouchPhase.Began;
                held = touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
                up = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                pointerId = touch.fingerId;
                return true;
            }

            position = UnityEngine.Input.mousePosition;
            down = UnityEngine.Input.GetMouseButtonDown(0);
            held = UnityEngine.Input.GetMouseButton(0);
            up = UnityEngine.Input.GetMouseButtonUp(0);
            pointerId = -1;
            return down || held || up;
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private void SetInstruction(string message)
        {
            if (instructionText != null)
            {
                instructionText.text = message;
            }
        }

        private void SetResult(string message)
        {
            if (resultText != null)
            {
                resultText.text = message;
            }
        }

        private void SetRuleStatus(string message)
        {
            if (ruleStatusText != null)
            {
                ruleStatusText.text = message;
            }
        }

        private void SetContest(string message)
        {
            if (contestText != null)
            {
                contestText.text = message;
            }
        }
    }
}
