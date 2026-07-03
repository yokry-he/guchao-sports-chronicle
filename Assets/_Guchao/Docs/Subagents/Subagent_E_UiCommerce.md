# Subagent_E UI、商业化、社交与表现层接入说明

## 模块定位

Subagent_E 负责全量 UI 流程模型、模式选择 UI 状态、外观穿戴展示、赛季手册、图鉴收藏奖励、休闲榜、好友组队、休闲联机房间草稿，以及全局音效和特效预算。

硬边界：

- 所有外观、配饰、特效、赛季和收藏奖励只能用于表现、收藏、叙事和个人页展示。
- E 模块不能修改 `MatchCommand`、`ScoringEvent`、`FairAIDecisionService`、速度、体力、命中、碰撞、判罚窗口或 AI 数值。
- 人机对战与玩家对战 UI 都必须标记 `RequiresServerValidation == true`，正式结果等待服务端权威复核。
- UI 和弹窗不得隐藏比分、计时、犯规、服务端判定提示等关键比赛信息。
- 性能降档只能降低粒子密度、可选外观特效数量和音频并发，不能改变公平对局。

## 文件结构

`Assets/_Guchao/Scripts/UI`

- `UiFlowModels`：定义 `UIScreenId`、`NavigationRoute`、`OnboardingStep`、`DialogDefinition`。
- `BattleModeSelectionModels`：定义 `BattleModeSelectionState` 和 `MatchmakingStatus`，支持 `HumanVsAI`、`HumanVsPlayer`、AI 难度、匹配和房间草稿。
- `MainMenuController`：保留原有训练场入口 API，主 Agent 后续可在不破坏 `LoadTrainingScene()` 的前提下追加模式选择入口。

`Assets/_Guchao/Scripts/Commerce`

- `CosmeticModels`：定义 `CosmeticItemDefinition`、`CosmeticEquipSlot`、`CosmeticLoadout`，所有实例 `AffectsCompetitiveStats == false`。
- `SeasonCollectionModels`：定义 `SeasonPassTrack`、`SeasonPassRewardNode`、`CollectionRewardDefinition`，奖励只允许外观、称号、展示资源和叙事条目。

`Assets/_Guchao/Scripts/Social`

- `SocialModels`：定义 `FriendSummary`、`PartyLobbyState`、`RealtimeRoomDraft`、`CasualLeaderboardEntry`。
- `CasualLeaderboardEntry` 只统计彩蛋数量、探索度和策略创意分；不包含胜率、战力、命中率、付费等级或竞技压制指标。

`Assets/_Guchao/Scripts/Audio`

- `PresentationModels`：定义 `PresentationEffectBudget`、`AudioCueDefinition` 和 `AudioCueLayer`。
- `PresentationEffectBudget.ReduceForTier()` 只减少表现层负载，并保持 `PreservesCriticalMatchInformation == true`。

## 主 Agent 接入主菜单

主菜单当前只暴露训练入口：

```csharp
public void LoadTrainingScene()
{
    SceneManager.LoadScene(trainingSceneName);
}
```

建议主 Agent 后续新增一个独立的“对战”按钮，不改动现有 `LoadTrainingScene()` API：

```csharp
BattleModeSelectionState state = BattleModeSelectionState.CreateDefault();
state = state.SelectMode(MatchMode.HumanVsAI).SelectAIDifficulty(AIDifficulty.Normal);
```

玩家对战房间创建入口：

```csharp
RealtimeRoomDraft draft = RealtimeRoomDraft.CreatePrivate(
    roomId: "client-draft-room",
    hostAccountId: accountId,
    displayName: "休闲练习房",
    maxPlayers: 2);

BattleModeSelectionState state = BattleModeSelectionState.CreateDefault()
    .SelectMode(MatchMode.HumanVsPlayer)
    .AttachRoomDraft(draft);
```

接入注意：

- UI 层可以展示 `SelectedMode`、`SelectedAIDifficulty`、`MatchmakingStatus` 和 `RoomDraft`。
- 点击开始后只提交选择和房间草稿给服务端；不要在客户端直接创建正式比赛结果。
- 人机和玩家对战都必须经过服务端校验，不要把 `BattleModeSelectionState` 当作权威对局状态。

## F 代理测试重点

Subagent_F 可直接运行 E 的冒烟测试：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoUiCommerceSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-e-ui-commerce-smoke.log
```

当前覆盖：

- UI 跳转、新手引导和弹窗模型。
- 人机对战、AI 难度选择、玩家匹配和房间草稿。
- 外观定义和穿戴方案不影响竞技数值。
- 赛季手册和收藏奖励不包含竞技奖励。
- 休闲榜不包含胜率、战力、命中率等内卷指标。
- 好友、组队大厅和私有房间草稿保留服务端校验声明。
- 性能降档只减少粒子、外观特效和音频并发，并保留关键比赛信息。

## 禁止接入点

不要把 E 模块输出接入以下流程：

- `MatchCommand` 坐标、规划时间、指令类型、帧号或确认 payload。
- `ScoringEvent.Points`、判罚 trace、违例、犯规或规则参数。
- `FairAIDecisionService` 的风险偏好、策略阈值、命中、速度、体力或碰撞参数。
- 任意客户端可单方面决定胜负、命中、排名压制或匹配优势的逻辑。

如果 UI 需要在对局中展示外观、称号、彩蛋、音效或特效，只能进入表现层、图鉴、个人页、结算页和旁白提示；正式比赛结果仍以服务端权威复核为准。
