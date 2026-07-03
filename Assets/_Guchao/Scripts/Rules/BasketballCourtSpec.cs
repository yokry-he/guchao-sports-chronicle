using UnityEngine;

namespace GuchaoSportsChronicle.Rules
{
    /// <summary>
    /// 篮球场地规格。当前竖切片采用 FIBA 全场尺寸裁出的进攻半场，1 Unity unit = 1 meter。
    /// 这些数据只描述场地和规则线位，外观、命格、动态事件不得修改它们。
    /// </summary>
    public readonly struct BasketballCourtSpec
    {
        public const float CourtLengthMeters = 28f;
        public const float CourtWidthMeters = 15f;
        public const float HalfCourtLengthMeters = CourtLengthMeters * 0.5f;
        public const float LineWidthMeters = 0.05f;
        public const float EndLineZ = HalfCourtLengthMeters * 0.5f;
        public const float CenterLineZ = -HalfCourtLengthMeters * 0.5f;
        public const float SidelineX = CourtWidthMeters * 0.5f;
        public const float BasketCenterFromEndLineMeters = 1.575f;
        public const float BackboardFromEndLineMeters = 1.2f;
        public const float HoopHeightMeters = 3.05f;
        public const float HoopInnerDiameterMeters = 0.45f;
        public const float BackboardWidthMeters = 1.8f;
        public const float BackboardHeightMeters = 1.05f;
        public const float FreeThrowLineFromEndLineMeters = 5.8f;
        public const float FreeThrowLineWidthMeters = 3.6f;
        public const float RestrictedAreaWidthMeters = 4.9f;
        public const float FreeThrowCircleRadiusMeters = 1.8f;
        public const float ThreePointRadiusMeters = 6.75f;
        public const float ThreePointSideOffsetFromSidelineMeters = 0.9f;
        public const float NoChargeSemiCircleRadiusMeters = 1.3f;

        public static Vector3 HoopCenter => new(0f, HoopHeightMeters, EndLineZ - BasketCenterFromEndLineMeters);
        public static Vector3 HoopProjection => new(HoopCenter.x, 0f, HoopCenter.z);
        public static Vector3 BackboardCenter => new(0f, HoopHeightMeters + 0.28f, EndLineZ - BackboardFromEndLineMeters);
        public static Vector3 DefaultShooterPosition => new(0f, 0f, -3.35f);

        public static bool IsInBounds(Vector3 courtPoint)
        {
            return Mathf.Abs(courtPoint.x) <= SidelineX && courtPoint.z >= CenterLineZ && courtPoint.z <= EndLineZ;
        }

        public static bool IsThreePointAttempt(Vector3 shooterPosition)
        {
            Vector3 flatShooter = new(shooterPosition.x, 0f, shooterPosition.z);
            float distanceToHoop = Vector3.Distance(flatShooter, HoopProjection);
            bool outsideArc = distanceToHoop > ThreePointRadiusMeters;
            bool outsideCornerLine = Mathf.Abs(shooterPosition.x) <= SidelineX - ThreePointSideOffsetFromSidelineMeters;
            return outsideArc || !outsideCornerLine;
        }
    }
}
