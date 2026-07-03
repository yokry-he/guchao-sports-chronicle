using GuchaoSportsChronicle.Match;
using UnityEngine;

namespace GuchaoSportsChronicle.Input
{
    /// <summary>
    /// 将移动端拖拽规划转换为对局确认意图。它不改变 TouchPlanCommand 本身，便于旧训练控制器继续使用。
    /// </summary>
    public static class TouchPlanMatchCommandFactory
    {
        public static MatchCommand CreateConfirmedCommand(
            TouchPlanCommand touchCommand,
            string commandId,
            string actorId,
            int frameIndex,
            MatchCommandKind kind,
            Vector3 worldStart,
            Vector3 worldTarget)
        {
            double planningSeconds = touchCommand.IsConfirmed ? touchCommand.PlanningSeconds : 0d;
            return new MatchCommand(commandId, actorId, frameIndex, kind, worldStart, worldTarget, planningSeconds);
        }
    }

    /// <summary>
    /// 触控规划阶段。移动端应以拖拽预览和点击确认为核心，避免手速连点成为主要胜负来源。
    /// </summary>
    public enum TouchPlanningPhase
    {
        Idle = 0,
        DraggingPreview = 1,
        AwaitingConfirm = 2,
        SubmittedForAuthorityReview = 3
    }
}
