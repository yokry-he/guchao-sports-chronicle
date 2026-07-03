using System;
using UnityEngine;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 当前设备屏幕与系统安全区快照。
    /// 这里只描述布局事实，不直接修改 Canvas 或玩法视图，方便 UI 层和启动层按需接入。
    /// </summary>
    public readonly struct DeviceSafeAreaProfile
    {
        public DeviceSafeAreaProfile(
            Vector2Int screenSize,
            Rect safeArea,
            ScreenOrientation orientation,
            bool hasDisplayCutout,
            bool isFoldable)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(screenSize), "屏幕尺寸必须为正数。");
            }

            ScreenSize = screenSize;
            SafeArea = ClampSafeArea(screenSize, safeArea);
            Orientation = orientation;
            HasDisplayCutout = hasDisplayCutout;
            IsFoldable = isFoldable;
        }

        public Vector2Int ScreenSize { get; }
        public Rect SafeArea { get; }
        public ScreenOrientation Orientation { get; }
        public bool HasDisplayCutout { get; }
        public bool IsFoldable { get; }
        public float AspectRatio => ScreenSize.y == 0 ? 0f : ScreenSize.x / (float)ScreenSize.y;
        public bool IsPortrait => ScreenSize.y >= ScreenSize.x;

        public static DeviceSafeAreaProfile FullScreen(Vector2Int screenSize, ScreenOrientation orientation)
        {
            return new DeviceSafeAreaProfile(
                screenSize,
                new Rect(0f, 0f, screenSize.x, screenSize.y),
                orientation,
                hasDisplayCutout: false,
                isFoldable: false);
        }

        private static Rect ClampSafeArea(Vector2Int screenSize, Rect safeArea)
        {
            float xMin = Mathf.Clamp(safeArea.xMin, 0f, screenSize.x);
            float yMin = Mathf.Clamp(safeArea.yMin, 0f, screenSize.y);
            float xMax = Mathf.Clamp(safeArea.xMax, xMin, screenSize.x);
            float yMax = Mathf.Clamp(safeArea.yMax, yMin, screenSize.y);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
