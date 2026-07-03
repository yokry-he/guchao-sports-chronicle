# Subagent_B Match Core 接入说明

## 模块定位

Subagent_B 本轮只交付可编译的对局核心骨架、篮球训练规则扩展和双对战模式接口，不尝试一次性复刻四大运动全部商业规则。

核心原则：

- 所有正式对局结论以服务端权威复核为准。
- 客户端只提交玩家已经确认的意图，并可做 LocalPreview 表现预览。
- 人机 AI 与玩家联机都走同一套规则、计分、违例和帧同步模型。
- AI 难度只能影响风险偏好和决策保守程度，不能增加命中率、速度、体力、碰撞、判罚窗口或任何竞技数值。
- 合规体能夸张只允许动画、滞空观感、速度线和运动平滑表现，不改变真实位移和判罚。

## 文件结构

`Assets/_Guchao/Scripts/Match`

- `MatchMode`：`HumanVsAI`、`HumanVsPlayer`。
- `MatchAuthorityMode`：`ServerAuthoritative`、`LocalPreview`。
- `MatchCommand`：玩家确认后的对局意图，包含操作者、帧号、指令类型、起点、目标和规划时长。
- `MatchStateSnapshot`：同步和回放使用的确定性状态快照。
- `MatchCameraMode`：第一视角锁定和第三人称预览模式。
- `AthleticPresentationProfile`：合规体能夸张表现参数，明确 `AffectsCompetitiveStats == false`。

`Assets/_Guchao/Scripts/Rules`

- `SportRuleBook` / `RuleBookEntry`：规则百科和科普弹窗数据结构。
- `OfficiatingTrace`：判罚溯源，记录规则 ID、证据和帧号。
- `RuleViolation`：违例/犯规事件。
- `ScoringEvent`：服务端确认后的计分事件。
- `BasketballOfficiating`：在不破坏 `BasketballShotRuleEvaluator` API 的前提下，把篮球训练投篮结果转换为计分或违例溯源。

`Assets/_Guchao/Scripts/AI`

- `AIDifficulty`：`Easy`、`Normal`、`Hard`、`Expert`。
- `AIDecisionContext`：AI 读取的当前运动、模式、状态快照和候选指令。
- `AIDecisionResult`：AI 输出的确认意图、风险偏好和解释。
- `FairAIDecisionService`：公平 AI 决策服务，永远返回 `CompetitiveStatModifier.None`。

`Assets/_Guchao/Scripts/Realtime`

- `RealtimeSyncConfig`：tick、输入延迟帧、checksum 间隔和权威模式。
- `FrameSyncChecksum`：基于确定性 payload 的 FNV-1a 校验码，不依赖平台相关 `GetHashCode`。
- `FrameSyncState`：单帧同步状态。
- `AuthoritativeMatchResult`：服务端复核结果，`FinalSnapshot` 始终优先于本地预览。

`Assets/_Guchao/Scripts/Input`

- `TouchPlanMatchCommandFactory`：把现有 `TouchPlanCommand` 转换为 `MatchCommand`，不修改原触控模型。
- `TouchPlanningPhase`：拖拽预览、等待确认、提交权威复核等移动端核心阶段。

## 人机对战接入

Subagent_E 做难度选择 UI 时只需要传入难度，不要写任何数值加成配置：

```csharp
FairAIDecisionService ai = new();
AIDecisionResult result = ai.Decide(
    AIDifficulty.Hard,
    new AIDecisionContext(sport, MatchMode.HumanVsAI, snapshot, candidateCommand));

// result.Command 继续提交给服务端复核；result.StatModifier 必须保持 None。
```

Subagent_F 做平衡性测试时，应验证不同难度只改变 `RiskPreference` 和解释文案，不改变运动规则参数、命中判定、速度、体力和碰撞。

## 玩家联机接入

客户端流程：

1. 使用 `TouchPlanCommand` 做拖拽规划和点击确认。
2. 使用 `TouchPlanMatchCommandFactory.CreateConfirmedCommand(...)` 转成 `MatchCommand`。
3. 弱网时可放入 Subagent_A 的 `BufferedMatchCommandQueue`，队列只缓冲确认意图。
4. 提交服务端，服务端复核后返回 `AuthoritativeMatchResult`。
5. UI 以 `AuthoritativeMatchResult.FinalSnapshot` 为最终状态；`LocalPreviewSnapshot` 只用于回滚动画或解释。

示例：

```csharp
MatchCommand command = TouchPlanMatchCommandFactory.CreateConfirmedCommand(
    touchCommand,
    commandId,
    actorId,
    frameIndex,
    MatchCommandKind.ShootPlan,
    worldStart,
    worldTarget);

FrameSyncChecksum checksum = FrameSyncChecksum.Calculate(snapshot, command);
```

## 篮球训练规则扩展

现有 `BasketballShotRuleEvaluator` 保持不变。新接入点：

```csharp
BasketballOfficiatingResult result = BasketballOfficiating.BuildTrainingShotEvent(
    evaluator,
    shotPlan,
    frameIndex,
    offensiveTeamId);

if (result.ScoringEvent.HasValue)
{
    // 服务端确认计分后更新比分。
}

if (result.Violation.HasValue)
{
    // UI 展示违例说明和 result.Trace。
}
```

当前训练骨架中普通命中记 2 分；后续正式篮球规则应在不破坏此 API 的前提下继续补三分线、罚球、出界、走步、二运、进攻/防守犯规、进攻时间等完整时序。

## C/D/E/F 边界

- Subagent_C：可读取 `AthleticPresentationProfile` 做滞空、跳跃弧线、速度线和流畅度表现，但不能改变真实运动位移或碰撞判罚。
- Subagent_D：命格、彩蛋和成长账号只能影响展示、收藏、叙事或非竞技唯一性，不得写入 `MatchCommand`、`ScoringEvent` 或 AI 数值。
- Subagent_E：模式选择、难度选择、联机房间和规则科普 UI 应消费这些公开模型；服务端拒绝时只做表现层解释。
- Subagent_F：优先补公平性、弱网、帧同步稳定、AI 难度无数值加成和四大运动完整规则覆盖测试。

## 验证入口

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoMatchCoreSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-b-match-core-smoke.log
```

当前 smoke test 覆盖：

- AI 无数值加成，难度只影响风险偏好。
- 同一帧状态和指令生成稳定 checksum。
- 服务端权威结果优先于本地预览。
- 篮球训练投篮可生成计分事件和违例溯源。
