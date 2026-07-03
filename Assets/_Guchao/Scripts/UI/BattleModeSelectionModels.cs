using GuchaoSportsChronicle.AI;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Social;

namespace GuchaoSportsChronicle.UI
{
    public enum MatchmakingStatus
    {
        Idle = 0,
        Searching = 1,
        RoomDraft = 2,
        Ready = 3,
        Failed = 4
    }

    /// <summary>
    /// 对战模式选择状态。它只记录 UI 选择和房间草稿，正式 AI 与玩家对战结果仍由服务端权威复核。
    /// </summary>
    public readonly struct BattleModeSelectionState
    {
        private BattleModeSelectionState(
            MatchMode selectedMode,
            AIDifficulty selectedAIDifficulty,
            MatchmakingStatus matchmakingStatus,
            string matchmakingQueueId,
            RealtimeRoomDraft? roomDraft)
        {
            SelectedMode = selectedMode;
            SelectedAIDifficulty = selectedAIDifficulty;
            MatchmakingStatus = matchmakingStatus;
            MatchmakingQueueId = matchmakingQueueId ?? string.Empty;
            RoomDraft = roomDraft;
        }

        public MatchMode SelectedMode { get; }
        public AIDifficulty SelectedAIDifficulty { get; }
        public MatchmakingStatus MatchmakingStatus { get; }
        public string MatchmakingQueueId { get; }
        public RealtimeRoomDraft? RoomDraft { get; }
        public bool RequiresServerValidation => true;

        public bool CanStartMatch
        {
            get
            {
                if (SelectedMode == MatchMode.HumanVsAI)
                {
                    return MatchmakingStatus == MatchmakingStatus.Ready;
                }

                return RoomDraft.HasValue && RoomDraft.Value.RequiresServerValidation;
            }
        }

        public static BattleModeSelectionState CreateDefault()
        {
            return new BattleModeSelectionState(
                MatchMode.HumanVsAI,
                AIDifficulty.Normal,
                MatchmakingStatus.Ready,
                string.Empty,
                null);
        }

        public BattleModeSelectionState SelectMode(MatchMode mode)
        {
            MatchmakingStatus status = mode == MatchMode.HumanVsAI ? MatchmakingStatus.Ready : MatchmakingStatus.Idle;
            return new BattleModeSelectionState(mode, SelectedAIDifficulty, status, string.Empty, null);
        }

        public BattleModeSelectionState SelectAIDifficulty(AIDifficulty difficulty)
        {
            return new BattleModeSelectionState(SelectedMode, difficulty, MatchmakingStatus, MatchmakingQueueId, RoomDraft);
        }

        public BattleModeSelectionState BeginMatchmaking(string queueId)
        {
            return new BattleModeSelectionState(
                MatchMode.HumanVsPlayer,
                SelectedAIDifficulty,
                MatchmakingStatus.Searching,
                queueId,
                RoomDraft);
        }

        public BattleModeSelectionState AttachRoomDraft(RealtimeRoomDraft draft)
        {
            return new BattleModeSelectionState(
                MatchMode.HumanVsPlayer,
                SelectedAIDifficulty,
                MatchmakingStatus.RoomDraft,
                MatchmakingQueueId,
                draft);
        }
    }
}
