# Subagent_D 特质、彩蛋与成长接入说明

## 模块定位

Subagent_D 只负责账号唯一的命格、合规个人技能、私有彩蛋、自适应成长倾向和图鉴进度。

硬边界：

- 命格、彩蛋和成长可以账号唯一，但不能提供命中率、速度、体力、碰撞、AI 命中、判罚窗口或计分优势。
- D 模块不修改 `MatchCommand`、`ScoringEvent`、`FairAIDecisionService`、规则判定、碰撞或对局帧同步。
- 行为信号必须来自服务端已校验摘要，客户端只展示叙事、探索提示和收藏进度。
- 技能系统只允许表现、叙事、探索提示、收藏和外观标签；`SkillFairnessTag.CompetitiveStat` 必须被拒绝。

## 文件结构

`Assets/_Guchao/Scripts/Traits`

- `FateSeed`：用账号 ID 和赛季盐派生稳定 SHA-256 seed。
- `TraitAxis` / `TraitFacet`：命格维度与片段，全部为非竞技描述。
- `TraitCombination`：账号命格快照，`Signature` 可用于展示、收藏和私有彩蛋条件。
- `UniqueFateGenerator`：首发默认 5 个维度、每维 8 个片段，共 32768 种组合。
- `PersonalSkillDefinition`：个人技能合规定义，显式拒绝竞技数值标签。

`Assets/_Guchao/Scripts/EasterEggs`

- `PlayerBehaviorSignal`：服务端已校验行为摘要，包含账号、信号 ID、次数和服务端时间。
- `EasterEggDefinition`：私有彩蛋条件，可绑定行为信号与命格片段。
- `PrivateEasterEggUnlocker`：按账号和彩蛋隔离累计进度，输出非竞技解锁结果。

`Assets/_Guchao/Scripts/Progression`

- `AccountFateProgressionModels`：账号命格画像、私有彩蛋画像和账号成长画像。它复用 `UniqueFateGenerator` 的万级公开命格组合，并额外生成账号绑定私有令牌，确保同账号确定性、不同账号不可复刻。
- `GrowthSignalAggregator`：聚合探索、收藏、阅读等行为信号。
- `AdaptiveGrowthTrack`：输出叙事倾向和提示通道，不输出战斗力。
- `CodexCollectionProgress`：记录特质、彩蛋和场景探索度图鉴进度。

## 账号唯一与不可复刻策略

首发命格由 `UniqueFateGenerator.CreateLaunchDefault(...)` 生成，公开组合空间为 `8^5 = 32768`。公开组合用于展示、图鉴和条件匹配；`AccountFateProgressionService` 会在公开组合之外，用账号 ID、赛季盐和公开命格签名派生 `AccountUniqueToken`。

`AccountUniqueToken` 的用途：

- 绑定账号唯一命格，保证同账号、同赛季盐稳定。
- 作为私有彩蛋和成长画像的派生根，避免其他账号仅凭公开命格签名复刻私有内容。
- 仅进入叙事、收藏、探索提示和回放解释，不能进入命中率、速度、体力、AI、碰撞或判罚参数。

私有彩蛋由 `PrivateEasterEggProfileBuilder` 根据 `AccountUniqueToken + 服务端已校验行为信号 + 场景偏好` 派生 `PrivateUnlockToken`。同账号同行为同场景稳定，换账号或换场景都会得到不同令牌。

## E/F 消费方式

Subagent_E 做 UI、图鉴、结算页和提示系统时，可以读取：

```csharp
UniqueFateGenerator generator = UniqueFateGenerator.CreateLaunchDefault("launch-2026");
TraitCombination fate = generator.Generate(accountId);

CodexCollectionProgress codex = new(accountId);
codex.UnlockTrait(fate.PrimaryFacetId);
```

E 可以把 `TraitCombination.Signature` 展示成命格名、把 `PersonalSkillDefinition` 展示成主动/被动的叙事技能，把 `EasterEggUnlockResult.NarrativeText` 展示成私有彩蛋旁白。

Subagent_F 做公平性与回归测试时，应重点验证：

- `UniqueFateGenerator.TotalPossibleCombinations >= 10000`。
- 同账号、同赛季盐生成稳定命格；不同账号高概率不同。
- 所有 `TraitCombination`、`EasterEggUnlockResult`、`AdaptiveGrowthTrack`、`CodexCollectionProgress` 的 `AffectsCompetitiveStats` 必须为 `false`。
- 任意带 `SkillFairnessTag.CompetitiveStat` 的技能不能被 UI 或对局表现层消费。
- 未通过服务端校验的 `PlayerBehaviorSignal` 不应更新彩蛋和成长。

## 禁止接入点

不要把 D 模块输出接入以下字段或流程：

- `MatchCommand` 的坐标、规划时间、指令类型和帧号。
- `ScoringEvent.Points`、违例、犯规、判罚 trace 或规则参数。
- `FairAIDecisionService` 的风险偏好、命中率、速度、体力、碰撞或策略数值。
- 任何本地客户端能单方面决定胜负、命中或排行榜压制的逻辑。

如果 UI 需要在对局中表现命格或彩蛋，只能作为动画、音效、称号、旁白、图鉴提示或探索入口展示；正式结果仍以服务端权威复核为准。

## 验证入口

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoProgressionSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-d-progression-smoke.log
```

当前 smoke test 覆盖：

- 唯一命格稳定生成和万级组合数量。
- 账号命格画像包含公开命格签名和账号绑定唯一令牌，二者分离，且都不影响竞技数值。
- 合规个人技能不会进入竞技数值。
- 私有彩蛋按服务端行为信号和命格条件解锁。
- 私有彩蛋画像按账号、行为、场景偏好生成，不同账号不能复刻同一私有令牌。
- 自适应成长只输出叙事/探索倾向。
- 账号成长画像绑定命格私有令牌和场景偏好，只输出非竞技叙事等级和提示通道。
- 特质、彩蛋和场景探索度图鉴进度可累积并封顶。
