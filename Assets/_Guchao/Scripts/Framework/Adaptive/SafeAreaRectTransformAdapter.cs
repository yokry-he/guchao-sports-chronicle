using UnityEngine;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 可挂到移动端 UI 根节点或 HUD 面板上的安全区适配组件。
    /// 组件只调整自身 RectTransform 的锚点和 offset，不改变玩法镜头、规则判定或输入语义。
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaRectTransformAdapter : MonoBehaviour
    {
        [SerializeField] private float basePaddingPixels;
        [SerializeField] private float cutoutExtraPaddingPixels;
        [SerializeField] private float foldableInnerMarginPixels = 18f;
        [SerializeField] private bool applyOnEnable = true;
        [SerializeField] private bool applyEveryFrameInPlayMode = true;

        private RectTransform rectTransformCache;
        private Vector2Int lastScreenSize;
        private Rect lastSafeArea;
        private ScreenOrientation lastOrientation;

        public SafeAreaLayoutMetrics LastMetrics { get; private set; }

        private RectTransform RectTransform
        {
            get
            {
                if (rectTransformCache == null)
                {
                    rectTransformCache = GetComponent<RectTransform>();
                }

                return rectTransformCache;
            }
        }

        private AdaptiveLayoutPolicy Policy => new(
            basePaddingPixels,
            cutoutExtraPaddingPixels,
            foldableInnerMarginPixels);

        private void OnEnable()
        {
            if (applyOnEnable)
            {
                ApplyCurrentScreen();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || !applyEveryFrameInPlayMode)
            {
                return;
            }

            DeviceSafeAreaProfile profile = CaptureCurrentScreenProfile();
            if (profile.ScreenSize != lastScreenSize ||
                profile.SafeArea != lastSafeArea ||
                profile.Orientation != lastOrientation)
            {
                Apply(profile);
            }
        }

        public void ApplyCurrentScreen()
        {
            Apply(CaptureCurrentScreenProfile());
        }

        public void Apply(DeviceSafeAreaProfile profile)
        {
            LastMetrics = Policy.Calculate(profile);

            RectTransform target = RectTransform;
            target.anchorMin = LastMetrics.SafeAreaNormalized.min;
            target.anchorMax = LastMetrics.SafeAreaNormalized.max;
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;

            lastScreenSize = profile.ScreenSize;
            lastSafeArea = profile.SafeArea;
            lastOrientation = profile.Orientation;
        }

        private static DeviceSafeAreaProfile CaptureCurrentScreenProfile()
        {
            Vector2Int screenSize = new(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            Rect safeArea = Screen.safeArea.width <= 0f || Screen.safeArea.height <= 0f
                ? new Rect(0f, 0f, screenSize.x, screenSize.y)
                : Screen.safeArea;
            bool hasDisplayCutout = safeArea.xMin > 0f ||
                                    safeArea.yMin > 0f ||
                                    safeArea.xMax < screenSize.x ||
                                    safeArea.yMax < screenSize.y;

            return new DeviceSafeAreaProfile(
                screenSize,
                safeArea,
                ResolveOrientation(screenSize),
                hasDisplayCutout,
                isFoldable: false);
        }

        private static ScreenOrientation ResolveOrientation(Vector2Int screenSize)
        {
            if (Screen.orientation == ScreenOrientation.AutoRotation ||
                Screen.orientation == ScreenOrientation.Unknown)
            {
                return screenSize.y >= screenSize.x
                    ? ScreenOrientation.Portrait
                    : ScreenOrientation.LandscapeLeft;
            }

            return Screen.orientation;
        }
    }
}
