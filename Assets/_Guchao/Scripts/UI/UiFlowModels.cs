using System;

namespace GuchaoSportsChronicle.UI
{
    /// <summary>
    /// Subagent_E 负责的一级界面枚举。它只描述 UI 导航目标，不承载对局规则或结果。
    /// </summary>
    public enum UIScreenId
    {
        Unknown = 0,
        MainMenu = 1,
        BattleModeSelect = 2,
        AIDifficultySelect = 3,
        Matchmaking = 4,
        RoomLobby = 5,
        SeasonPass = 6,
        CollectionCodex = 7,
        CosmeticWardrobe = 8,
        Friends = 9,
        CasualLeaderboard = 10,
        Settings = 11,
        MatchHud = 12
    }

    public enum DialogKind
    {
        Info = 0,
        Confirm = 1,
        Warning = 2
    }

    /// <summary>
    /// 一条 UI 跳转定义。RequiresServerValidation 只提示目标流程会等待服务端复核，不能在客户端代替判定。
    /// </summary>
    public readonly struct NavigationRoute
    {
        public NavigationRoute(UIScreenId from, UIScreenId to, bool requiresServerValidation, string reason)
        {
            From = from;
            To = to;
            RequiresServerValidation = requiresServerValidation;
            Reason = reason ?? string.Empty;
        }

        public UIScreenId From { get; }
        public UIScreenId To { get; }
        public bool RequiresServerValidation { get; }
        public string Reason { get; }
        public bool IsValid => From != UIScreenId.Unknown && To != UIScreenId.Unknown && From != To;
    }

    /// <summary>
    /// 新手引导步骤。BlocksCompetitiveInput 只能用于非对局界面教学，比赛 HUD 必须保留关键输入与信息。
    /// </summary>
    public readonly struct OnboardingStep
    {
        public OnboardingStep(string stepId, UIScreenId targetScreen, string title, string body, bool blocksCompetitiveInput)
        {
            StepId = stepId ?? string.Empty;
            TargetScreen = targetScreen;
            Title = title ?? string.Empty;
            Body = body ?? string.Empty;
            BlocksCompetitiveInput = blocksCompetitiveInput && targetScreen != UIScreenId.MatchHud;
        }

        public string StepId { get; }
        public UIScreenId TargetScreen { get; }
        public string Title { get; }
        public string Body { get; }
        public bool BlocksCompetitiveInput { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(StepId) && TargetScreen != UIScreenId.Unknown;
    }

    /// <summary>
    /// 弹窗定义。弹窗可用于离房、奖励展示和错误提示，但不能隐藏比分、计时、犯规和服务端判定状态。
    /// </summary>
    public readonly struct DialogDefinition
    {
        public DialogDefinition(string dialogId, DialogKind kind, string title, string body, UIScreenId returnScreen)
        {
            DialogId = dialogId ?? string.Empty;
            Kind = kind;
            Title = title ?? string.Empty;
            Body = body ?? string.Empty;
            ReturnScreen = returnScreen;
        }

        public string DialogId { get; }
        public DialogKind Kind { get; }
        public string Title { get; }
        public string Body { get; }
        public UIScreenId ReturnScreen { get; }
        public bool PreservesCriticalMatchInformation => ReturnScreen != UIScreenId.MatchHud || Kind != DialogKind.Info;
        public bool IsValid => !string.IsNullOrWhiteSpace(DialogId) && ReturnScreen != UIScreenId.Unknown;

        public static DialogDefinition Confirm(string dialogId, string title, string body, UIScreenId returnScreen)
        {
            return new DialogDefinition(dialogId, DialogKind.Confirm, title, body, returnScreen);
        }
    }
}
