using UnityEngine;

namespace GuchaoSportsChronicle.Input
{
    /// <summary>
    /// 一次低手速规划输入：从起点拖拽到目标点，确认后再交给规则层处理。
    /// </summary>
    public readonly struct TouchPlanCommand
    {
        public TouchPlanCommand(Vector2 screenStart, Vector2 screenEnd, double startedAt, double confirmedAt)
        {
            ScreenStart = screenStart;
            ScreenEnd = screenEnd;
            StartedAt = startedAt;
            ConfirmedAt = confirmedAt;
        }

        public Vector2 ScreenStart { get; }
        public Vector2 ScreenEnd { get; }
        public double StartedAt { get; }
        public double ConfirmedAt { get; }
        public Vector2 ScreenDelta => ScreenEnd - ScreenStart;
        public double PlanningSeconds => ConfirmedAt - StartedAt;
        public bool IsConfirmed => ConfirmedAt >= StartedAt;
    }
}
