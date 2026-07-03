using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Rules
{
    /// <summary>
    /// 规则百科条目。RuleId 必须稳定，可同时用于 UI 科普弹窗、服务端判罚日志和回放溯源。
    /// </summary>
    public readonly struct RuleBookEntry
    {
        public RuleBookEntry(SportKind sport, string ruleId, string title, string officialBasis, string playerExplanation)
        {
            Sport = sport;
            RuleId = ruleId ?? string.Empty;
            Title = title ?? string.Empty;
            OfficialBasis = officialBasis ?? string.Empty;
            PlayerExplanation = playerExplanation ?? string.Empty;
        }

        public SportKind Sport { get; }
        public string RuleId { get; }
        public string Title { get; }
        public string OfficialBasis { get; }
        public string PlayerExplanation { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(RuleId) && !string.IsNullOrWhiteSpace(Title);
    }

    /// <summary>
    /// 面向首发四项运动的规则百科索引。当前只提供稳定数据结构和少量示例条目。
    /// </summary>
    public sealed class SportRuleBook
    {
        private readonly Dictionary<string, RuleBookEntry> entries;

        public SportRuleBook(IEnumerable<RuleBookEntry> entries)
        {
            this.entries = new Dictionary<string, RuleBookEntry>(StringComparer.Ordinal);
            if (entries == null)
            {
                return;
            }

            foreach (RuleBookEntry entry in entries)
            {
                if (entry.IsValid)
                {
                    this.entries[entry.RuleId] = entry;
                }
            }
        }

        public int Count => entries.Count;

        public bool TryGet(string ruleId, out RuleBookEntry entry)
        {
            return entries.TryGetValue(ruleId ?? string.Empty, out entry);
        }

        public static SportRuleBook CreateLaunchSkeleton()
        {
            return new SportRuleBook(new[]
            {
                new RuleBookEntry(
                    SportKind.Basketball,
                    "basketball.training.shot",
                    "篮球训练投篮计分",
                    "遵循篮球投篮命中后按球场区域计分的现实规则；当前训练骨架先采用普通两分示例。",
                    "拖拽规划落点并确认，服务端复核距离、规划时长和篮筐命中关系后再计分。"),
                new RuleBookEntry(
                    SportKind.Basketball,
                    "basketball.shot.distance",
                    "篮球投篮距离复核",
                    "训练玩法中的出手范围是公平操作边界，不受外观、命格或账号成长影响。",
                    "距离超出规则上限时，客户端可以预览，但权威服务会拒绝该次出手。"),
                new RuleBookEntry(
                    SportKind.Football,
                    "football.foul.contact",
                    "足球身体接触犯规骨架",
                    "后续应按足球官方规则处理绊人、推人、拉扯和危险动作。",
                    "服务端记录接触时序、球权和动作方向，用于生成可解释判罚。"),
                new RuleBookEntry(
                    SportKind.Volleyball,
                    "volleyball.rotation.order",
                    "排球轮转顺序骨架",
                    "后续应按排球官方站位、轮转和发球次序规则复核。",
                    "客户端只展示站位提示，轮转是否有效由权威规则服务确认。"),
                new RuleBookEntry(
                    SportKind.TrackAndField,
                    "track.false_start",
                    "田径抢跑骨架",
                    "后续应按田径官方起跑反应和犯规规则复核。",
                    "点击确认只提交起跑意图，服务端根据发令时间线判断是否抢跑。")
            });
        }
    }

    /// <summary>
    /// 单次判罚溯源。SourceSummary 记录服务端为什么得出该结论，便于 UI 和客服回放解释。
    /// </summary>
    public readonly struct OfficiatingTrace
    {
        public OfficiatingTrace(string ruleId, string sourceSummary, string evidence, int frameIndex)
        {
            RuleId = ruleId ?? string.Empty;
            SourceSummary = sourceSummary ?? string.Empty;
            Evidence = evidence ?? string.Empty;
            FrameIndex = Math.Max(0, frameIndex);
        }

        public string RuleId { get; }
        public string SourceSummary { get; }
        public string Evidence { get; }
        public int FrameIndex { get; }

        public static OfficiatingTrace FromRule(string ruleId, string sourceSummary)
        {
            return new OfficiatingTrace(ruleId, sourceSummary, string.Empty, 0);
        }

        public OfficiatingTrace WithFrame(int frameIndex)
        {
            return new OfficiatingTrace(RuleId, SourceSummary, Evidence, frameIndex);
        }
    }

    /// <summary>
    /// 违例或犯规事件。它描述规则结论，不携带任何表现层或数值成长信息。
    /// </summary>
    public readonly struct RuleViolation
    {
        public RuleViolation(SportKind sport, string code, string description, int frameIndex, OfficiatingTrace trace)
        {
            Sport = sport;
            Code = code ?? string.Empty;
            Description = description ?? string.Empty;
            FrameIndex = Math.Max(0, frameIndex);
            Trace = trace.WithFrame(FrameIndex);
        }

        public SportKind Sport { get; }
        public string Code { get; }
        public string Description { get; }
        public int FrameIndex { get; }
        public OfficiatingTrace Trace { get; }

        public static RuleViolation Create(SportKind sport, string code, string description, int frameIndex, OfficiatingTrace trace)
        {
            return new RuleViolation(sport, code, description, frameIndex, trace);
        }
    }

    /// <summary>
    /// 计分事件。分值来自真实运动规则和服务端判定，不允许被付费外观、命格或 AI 难度修改。
    /// </summary>
    public readonly struct ScoringEvent
    {
        public ScoringEvent(SportKind sport, string teamId, int points, int frameIndex, string reason, OfficiatingTrace trace)
        {
            Sport = sport;
            TeamId = teamId ?? string.Empty;
            Points = Math.Max(0, points);
            FrameIndex = Math.Max(0, frameIndex);
            Reason = reason ?? string.Empty;
            Trace = trace.WithFrame(FrameIndex);
        }

        public SportKind Sport { get; }
        public string TeamId { get; }
        public int Points { get; }
        public int FrameIndex { get; }
        public string Reason { get; }
        public OfficiatingTrace Trace { get; }
    }
}
