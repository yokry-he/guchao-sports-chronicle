using UnityEngine;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 全局移动端布局策略。它只计算安全区后的内容区域，具体 RectTransform 应由 UI 模块应用。
    /// </summary>
    public readonly struct AdaptiveLayoutPolicy
    {
        public AdaptiveLayoutPolicy(float basePaddingPixels, float cutoutExtraPaddingPixels, float foldableInnerMarginPixels)
        {
            BasePaddingPixels = Mathf.Max(0f, basePaddingPixels);
            CutoutExtraPaddingPixels = Mathf.Max(0f, cutoutExtraPaddingPixels);
            FoldableInnerMarginPixels = Mathf.Max(0f, foldableInnerMarginPixels);
        }

        public float BasePaddingPixels { get; }
        public float CutoutExtraPaddingPixels { get; }
        public float FoldableInnerMarginPixels { get; }

        public static AdaptiveLayoutPolicy MobileDefault => new(
            basePaddingPixels: 0f,
            cutoutExtraPaddingPixels: 0f,
            foldableInnerMarginPixels: 18f);

        public SafeAreaLayoutMetrics Calculate(DeviceSafeAreaProfile profile)
        {
            Rect content = profile.SafeArea;
            float horizontalPadding = BasePaddingPixels + (profile.IsFoldable ? FoldableInnerMarginPixels : 0f);
            float verticalPadding = BasePaddingPixels + (profile.HasDisplayCutout ? CutoutExtraPaddingPixels : 0f);

            content.xMin = Mathf.Min(content.xMax, content.xMin + horizontalPadding);
            content.xMax = Mathf.Max(content.xMin, content.xMax - horizontalPadding);
            content.yMin = Mathf.Min(content.yMax, content.yMin + verticalPadding);
            content.yMax = Mathf.Max(content.yMin, content.yMax - verticalPadding);

            float shortEdge = Mathf.Min(profile.ScreenSize.x, profile.ScreenSize.y);
            float scale = Mathf.Clamp(shortEdge / 390f, 1f, 1.3f);

            return new SafeAreaLayoutMetrics(
                contentRect: content,
                safeAreaNormalized: Normalize(profile.ScreenSize, content),
                recommendedCanvasScale: scale,
                shouldUseCompactNavigation: shortEdge < 430f || profile.IsFoldable);
        }

        private static Rect Normalize(Vector2Int screenSize, Rect rect)
        {
            return new Rect(
                rect.xMin / screenSize.x,
                rect.yMin / screenSize.y,
                rect.width / screenSize.x,
                rect.height / screenSize.y);
        }
    }

    /// <summary>
    /// UI 层可直接消费的安全区计算结果。
    /// ContentRect 使用像素坐标，SafeAreaNormalized 方便锚点式布局接入。
    /// </summary>
    public readonly struct SafeAreaLayoutMetrics
    {
        public SafeAreaLayoutMetrics(
            Rect contentRect,
            Rect safeAreaNormalized,
            float recommendedCanvasScale,
            bool shouldUseCompactNavigation)
        {
            ContentRect = contentRect;
            SafeAreaNormalized = safeAreaNormalized;
            RecommendedCanvasScale = recommendedCanvasScale;
            ShouldUseCompactNavigation = shouldUseCompactNavigation;
        }

        public Rect ContentRect { get; }
        public Rect SafeAreaNormalized { get; }
        public float RecommendedCanvasScale { get; }
        public bool ShouldUseCompactNavigation { get; }
    }
}
