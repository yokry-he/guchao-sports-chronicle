# Subagent_C 场景物理与动态事件接入说明

## 模块定位

Subagent_C 本轮交付首发 13 套场景配置、单局确定性动态事件、场景运动表现适配和资源预加载/卸载规划骨架。

核心边界：

- 场景物理参数只能作为表现层调校或服务端可复核环境输入，不能在客户端直接改真实位移、碰撞、出界、计分或犯规。
- 动态事件支持天气、NPC、光影和地形浮动，但事件本身不生成判罚结论，也不授予竞技数值优势。
- `AthleticPresentationProfile` 只用于表现夸张，例如滞空观感、跳跃弧线、速度线和运动平滑，不改变真实对局结果。
- 资源调度只输出预加载/卸载计划，不直接执行 Addressables、AssetBundle、SceneManager 或热更下载。

## 文件结构

`Assets/_Guchao/Scripts/Scenes`

- `SceneCatalog`：首发 13 场景目录，集中维护 `SceneKind`、展示名、主运动、Additive Scene 地址、物理调校和资源体量。
- `ScenePhysicsTuning`：地表摩擦、球体回弹、空气阻力、主风向、跑动/球路表现缩放。`IsRuleReviewOnly == true`，客户端不得直接消费它改判罚。
- `LaunchSceneEnvironmentCatalog`：首发 13 场景的完整环境配置，覆盖摩擦、气流、视野、地表和异变标签。该目录服务场景选择、表现调校、回放解释和服务端环境记录，不直接改变真实位移、碰撞或判罚。
- `DynamicEventSceneParameterCatalog`：为每个首发动态事件补充表现参数 delta，例如视觉摩擦变化、气流强度变化、可见距离变化和地表特效强度。delta 只允许影响镜头、粒子、音频、轨迹预览和解释 payload。
- `SceneMotionAdapter`：把 `SceneDefinition`、`DynamicEventDefinition` 和 Subagent_B 的 `AthleticPresentationProfile` 合成为表现层运动参数和服务端复核信封。
- `SceneStreamingPlanner`：根据移动端预算生成当前场景和下一场景的预加载计划，并标记切换时需要卸载旧场景。

`Assets/_Guchao/Scripts/DynamicEvents`

- `DynamicEventKind`：首发动态事件类型，覆盖薄雨、横风、人潮、灯影、地形浮纹、雪光、沙幕、潮雾、竹叶回旋。
- `DynamicEventDefinition`：事件定义，包含时长、视觉强度、环境向量、复核 key 和允许场景。
- `DynamicEventDeck`：首发事件牌组，统一维护事件清单。
- `DynamicEventRoller`：基于 `SceneKind + matchSeed + frameIndex` 的确定性滚动器，不使用 `UnityEngine.Random`。

`Assets/_Guchao/Scripts/Editor`

- `GuchaoSceneSystemsSmokeTests`：覆盖 13 场景完整性、同 seed 事件稳定、事件不直接修改竞技规则、运动适配边界和资源预算。

## B 接入方式

Subagent_B 的对局核心可以把 `AthleticPresentationProfile` 传给场景运动适配器，用于展示夸张：

```csharp
SceneCatalog catalog = SceneCatalog.CreateLaunchCatalog();
SceneDefinition scene = catalog.GetRequired(SceneKind.BambooForestCourt);
DynamicEventDefinition activeEvent = DynamicEventDeck.CreateLaunchDeck()
    .GetRequired(DynamicEventKind.BambooLeafWhirl);

SceneMotionAdapterResult result = SceneMotionAdapter.Adapt(
    scene,
    activeEvent,
    AthleticPresentationProfile.MobileDefault);

// 只给动画、镜头、粒子和轨迹预览使用。
ScenePresentationMotion visual = result.Presentation;

// 需要进入服务端日志或环境快照，不能由客户端直接给出判罚结论。
string reviewPayload = result.ServerReview.EnvironmentPayload;
```

注意：`result.ChangesRealDisplacement`、`result.ChangesOfficiating` 和 `result.GrantsCompetitiveAdvantage` 必须保持 `false`。B 的规则服务如果要让环境参数影响正式结果，需要服务端显式读取 `reviewPayload` 并在规则层留下可解释溯源。

## E 接入方式

Subagent_E 做模式选择、场景选择和赛前加载 UI 时优先读取 `SceneCatalog`：

```csharp
SceneCatalog catalog = SceneCatalog.CreateLaunchCatalog();
foreach (SceneDefinition scene in catalog.OrderedScenes)
{
    // UI 展示 scene.DisplayName、scene.PrimarySport 和资源预加载状态。
}
```

场景切换前可调用资源规划器：

```csharp
SceneStreamingPlanner planner = new(SceneResourceBudget.MobileDefault);
ScenePreloadPlan plan = planner.BuildPreloadPlan(activeScene, nextScene, includeOptionalCosmetics: true);
```

UI 可以展示 `plan.PreloadEntries` 的加载进度，并在 `plan.ShouldUnloadPreviousScene` 为 `true` 时触发后续资源系统卸载旧场景。当前骨架不直接调用具体加载 API，避免 Subagent_C 越界修改运行时场景管理。

## F 接入方式

Subagent_F 做公平性和稳定性测试时应重点覆盖：

- `SceneCatalog.CreateLaunchCatalog().Count == 13`，并且所有 `SceneKind` 都能被 `GetRequired` 找到。
- 同一 `matchSeed + frameIndex + SceneKind` 下，`DynamicEventRoller.Roll(...)` 的 `EventId` 和 `DeterministicToken` 必须稳定。
- 所有 `DynamicEventDefinition` 都满足 `DirectlyChangesOfficiating == false` 和 `CompetitiveEffect == CompetitiveEffect.None`。
- 所有 `SceneMotionAdapterResult` 都满足 `ChangesRealDisplacement == false`、`ChangesOfficiating == false`。
- `SceneStreamingPlanner` 在移动端默认预算下不会让 `TotalResidentMegabytes` 超过 `SceneResourceBudget.MobileDefault.MaxResidentMegabytes`。

## 服务端复核边界

场景层能产生两类输出：

1. 表现层字段：`ScenePresentationMotion`，用于镜头、动画、轨迹线、粒子、脚步和手感预览。
2. 复核字段：`SceneServerReviewEnvelope.EnvironmentPayload`，用于服务端或回放日志记录环境输入。

客户端不得根据场景或动态事件直接修改：

- `MatchCommand` 的真实起终点。
- 真实球速、跑速、碰撞体、犯规窗口、出界线或计分。
- `ScoringEvent`、`RuleViolation`、`OfficiatingTrace` 的结论。
- AI 难度、账号成长、付费外观或命格对应的任何竞技数值。

## 验证入口

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoSceneSystemsSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-c-scene-systems-smoke.log
```

当前 smoke test 覆盖：

- 13 套首发场景完整且差异化。
- 13 套首发场景都有独立环境配置，且每套都包含摩擦、气流、视野、地表和至少一个异变标签。
- 同 seed 动态事件稳定可复核。
- 动态事件不直接修改判罚，不授予竞技数值优势。
- 每个动态事件都有表现参数 delta，并且 delta 只改变可解释的场景表现参数，不改变真实位移或规则结论。
- 场景运动适配读取 Subagent_B 的表现夸张，但不改变真实位移或判罚。
- 移动端资源预加载计划不超预算，并会在场景切换时规划卸载旧场景。
