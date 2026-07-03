using System;
using System.Collections.Generic;
using UnityEngine;

namespace GuchaoSportsChronicle.Social
{
    public enum FriendPresenceStatus
    {
        Offline = 0,
        Online = 1,
        InMatch = 2,
        InRoom = 3
    }

    public enum RoomVisibility
    {
        Private = 0,
        FriendsOnly = 1,
        PublicCasual = 2
    }

    /// <summary>
    /// 好友摘要。它只用于社交展示和邀请入口，不能携带战力或胜率压制信息。
    /// </summary>
    public readonly struct FriendSummary
    {
        public FriendSummary(string accountId, string displayName, FriendPresenceStatus status, string featuredTitleId)
        {
            AccountId = accountId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Status = status;
            FeaturedTitleId = featuredTitleId ?? string.Empty;
        }

        public string AccountId { get; }
        public string DisplayName { get; }
        public FriendPresenceStatus Status { get; }
        public string FeaturedTitleId { get; }
        public bool CanInviteToParty => Status == FriendPresenceStatus.Online || Status == FriendPresenceStatus.InRoom;
        public bool AffectsCompetitiveStats => false;
    }

    public readonly struct PartyMemberSummary
    {
        public PartyMemberSummary(string accountId, string displayName, bool isReady)
        {
            AccountId = accountId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            IsReady = isReady;
        }

        public string AccountId { get; }
        public string DisplayName { get; }
        public bool IsReady { get; }
    }

    /// <summary>
    /// 组队大厅状态。成员准备只控制 UI 流程，正式对局仍需要服务端创建房间与校验输入。
    /// </summary>
    public sealed class PartyLobbyState
    {
        private readonly List<PartyMemberSummary> members;

        private PartyLobbyState(string partyId, string hostAccountId, List<PartyMemberSummary> members)
        {
            PartyId = partyId ?? string.Empty;
            HostAccountId = hostAccountId ?? string.Empty;
            this.members = members ?? new List<PartyMemberSummary>();
        }

        public string PartyId { get; }
        public string HostAccountId { get; }
        public IReadOnlyList<PartyMemberSummary> Members => members;
        public int MemberCount => members.Count;
        public bool RequiresServerValidation => true;

        public bool AllMembersReady
        {
            get
            {
                if (members.Count == 0)
                {
                    return false;
                }

                for (int i = 0; i < members.Count; i++)
                {
                    if (!members[i].IsReady)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public static PartyLobbyState Create(string partyId, string hostAccountId)
        {
            return new PartyLobbyState(partyId, hostAccountId, new List<PartyMemberSummary>());
        }

        public PartyLobbyState AddMember(PartyMemberSummary member)
        {
            List<PartyMemberSummary> copy = new(members);
            if (!string.IsNullOrWhiteSpace(member.AccountId))
            {
                copy.Add(member);
            }

            return new PartyLobbyState(PartyId, HostAccountId, copy);
        }
    }

    /// <summary>
    /// 休闲联机房间草稿。客户端只提交草稿，房间 ID、成员和对局结果必须由服务端确认。
    /// </summary>
    public readonly struct RealtimeRoomDraft
    {
        public RealtimeRoomDraft(string roomId, string hostAccountId, string displayName, int maxPlayers, RoomVisibility visibility)
        {
            RoomId = roomId ?? string.Empty;
            HostAccountId = hostAccountId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            MaxPlayers = Math.Max(2, maxPlayers);
            Visibility = visibility;
        }

        public string RoomId { get; }
        public string HostAccountId { get; }
        public string DisplayName { get; }
        public int MaxPlayers { get; }
        public RoomVisibility Visibility { get; }
        public bool RequiresServerValidation => true;
        public bool IsValid => !string.IsNullOrWhiteSpace(RoomId) && !string.IsNullOrWhiteSpace(HostAccountId);

        public static RealtimeRoomDraft CreatePrivate(string roomId, string hostAccountId, string displayName, int maxPlayers)
        {
            return new RealtimeRoomDraft(roomId, hostAccountId, displayName, maxPlayers, RoomVisibility.Private);
        }
    }

    /// <summary>
    /// 休闲榜条目。排序只使用彩蛋、探索度和策略创意，不展示战力、胜率、命中率或付费压制指标。
    /// </summary>
    public readonly struct CasualLeaderboardEntry
    {
        public CasualLeaderboardEntry(
            string accountId,
            string displayName,
            int unlockedEasterEggs,
            float explorationScore,
            float strategyCreativityScore,
            string featuredTitleId)
        {
            AccountId = accountId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            UnlockedEasterEggs = Math.Max(0, unlockedEasterEggs);
            ExplorationScore = Mathf.Clamp01(explorationScore);
            StrategyCreativityScore = Mathf.Clamp01(strategyCreativityScore);
            FeaturedTitleId = featuredTitleId ?? string.Empty;
        }

        public string AccountId { get; }
        public string DisplayName { get; }
        public int UnlockedEasterEggs { get; }
        public float ExplorationScore { get; }
        public float StrategyCreativityScore { get; }
        public string FeaturedTitleId { get; }
        public bool HasCompetitiveRankingMetric => false;
        public bool AffectsCompetitiveStats => false;
        public float SortScore => UnlockedEasterEggs * 10f + ExplorationScore * 100f + StrategyCreativityScore * 60f;
    }
}
