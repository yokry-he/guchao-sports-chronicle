# Subagent_A Framework 接入说明

## 模块定位

Subagent_A 只提供移动端底层框架骨架，当前不接入商业 SDK、不真实联网、不执行资源下载，也不修改任何玩法规则文件。

所有框架输出都必须保持对局公平：

- 安全区和自适应布局只影响 UI 摆放。
- 画质和热控策略只影响渲染、特效、后台下载和资源加载节奏。
- 弱网缓冲只保存玩家已经确认的指令，不能在客户端改写规则结果。
- 合规状态只控制隐私、实名、防沉迷和在线服务准入。
- 热更新规划只描述资源包差分，不热更竞技规则或可执行判定逻辑。

## 文件结构

`Assets/_Guchao/Scripts/Framework/Adaptive`

- `DeviceSafeAreaProfile`：设备屏幕、安全区、方向、刘海/挖孔和折叠屏状态快照。
- `AdaptiveLayoutPolicy`：计算安全区后的内容区域、归一化锚点区域、推荐 Canvas 缩放和紧凑导航建议。
- `SafeAreaLayoutMetrics`：UI 层应用到 Canvas、面板或 HUD 的布局结果。
- `SafeAreaRectTransformAdapter`：可直接挂到移动端 UI 根节点或 HUD 面板的组件，自动把 iOS/Android 安全区和横竖屏变化应用到 `RectTransform` 锚点。

`Assets/_Guchao/Scripts/Framework/Performance`

- `PerformanceTier`：`Low`、`Balanced`、`High` 三档画质。
- `QualityTierProfile`：单档画质的数据配置，包括目标帧率、渲染比例、贴图限制、阴影距离、粒子预算、后处理和后台下载开关。
- `QualityTierCatalog`：移动端默认三档画质目录。
- `DeviceQualitySignals`：启动层从 `SystemInfo`、平台 SDK 和玩家设置转换而来的自动选择输入。
- `QualityTierAutoSelector`：根据设备能力、热状态和玩家偏好选择初始画质档位。
- `DeviceThermalState`：平台热状态抽象。
- `PerformanceTelemetrySample`：帧耗、温度、热状态和弱网积压的采样输入。
- `ThermalThrottlePolicy`：移动端热控阈值。
- `PerformanceAdaptationService`：输出推荐画质档、是否减少特效、是否暂停后台下载。

`Assets/_Guchao/Scripts/Framework/Network`

- `NetworkHeartbeatConfig`：心跳间隔、超时和漏心跳重连判断。
- `ReconnectPolicy`：断线重连退避节奏。
- `ClientNetworkState`：未连接、连接中、稳定连接、弱网、重连中和挂起的客户端连接状态。
- `ClientNetworkStateMachine`：心跳超时、弱网、漏心跳计数和重连退避的纯客户端状态机骨架。
- `MatchCommandEnvelope`：一次玩家确认后的对局指令封包。
- `BufferedMatchCommandQueue`：弱网期间有限容量 FIFO 指令缓冲。

`Assets/_Guchao/Scripts/Framework/ContentUpdate`

- `ResourcePackManifestEntry`：单个资源包的版本、体积和渠道。
- `ContentUpdatePlanner`：比较本地/远端 manifest，生成差分资源更新计划。
- `ContentUpdatePlan`：总下载量、必需更新和可选更新的汇总结果。

`Assets/_Guchao/Scripts/Framework/Compliance`

- `ComplianceConsentState`：隐私协议和用户协议接受状态。
- `MinorProtectionProfile`：实名、监护人同意、未成年人每日时长限制和在线匹配准入。

## Subagent_B 调用建议

Subagent_B 负责运动规则和对局核心，建议只依赖以下网络模型：

```csharp
using GuchaoSportsChronicle.Framework;

BufferedMatchCommandQueue queue = new(maxBufferedCommands: 12);
queue.TryEnqueue(new MatchCommandEnvelope(commandId, clientConfirmedAt, serializedCommand));
MatchCommandEnvelope replay = queue.DequeueForReplay();
```

接入边界：

- `MatchCommandEnvelope.Payload` 应保存已经确认的玩家意图，例如投篮落点、传球目标或起跑确认。
- 本地重连回放只能按 FIFO 顺序提交给权威服务复核。
- 不能因为队列积压、延迟或重连次数调整命中率、速度、碰撞、判罚窗口或体力等竞技数值。
- 服务端拒绝或修正结果时，客户端只播放表现层反馈，规则结论以服务端为准。

## Subagent_E 调用建议

Subagent_E 负责 UI、商业化展示、社交房间和表现整合，建议使用以下接口：

```csharp
using GuchaoSportsChronicle.Framework;
using UnityEngine;

// 推荐接入方式：把组件挂在 Canvas 下的 SafeAreaRoot / HudRoot 节点上。
// 组件会在运行时跟随 Screen.safeArea 和 Screen.orientation 更新锚点。
SafeAreaRectTransformAdapter adapter = safeAreaRoot.AddComponent<SafeAreaRectTransformAdapter>();
adapter.ApplyCurrentScreen();

// 如果 UI 层只想读取指标，也可以直接用纯模型计算。
DeviceSafeAreaProfile profile = new(
    new Vector2Int(Screen.width, Screen.height),
    Screen.safeArea,
    Screen.orientation,
    hasDisplayCutout: Screen.safeArea.height < Screen.height,
    isFoldable: false);

SafeAreaLayoutMetrics metrics = AdaptiveLayoutPolicy.MobileDefault.Calculate(profile);
```

UI 接入边界：

- 移动端主导航应根据 `ShouldUseCompactNavigation` 切换为抽屉、弹层、底部导航或紧凑顶部菜单。
- HUD、按钮、头像、图标按钮和状态圆点需要设置稳定宽高和不可压缩行为。
- 不要用宽泛后代选择器污染组件库或 Unity UI 组件内部结构。
- 性能降档时只减少粒子、后处理、阴影、远景密度、贴图清晰度或后台下载，不隐藏关键比赛信息。

## 画质接入建议

启动层可先用设备能力选择初始档位，再在运行中用热控策略做动态降载：

```csharp
QualityTierAutoSelector selector = new(QualityTierCatalog.MobileDefault);
QualityTierSelectionResult selected = selector.Select(new DeviceQualitySignals(
    systemMemoryMegabytes: SystemInfo.systemMemorySize,
    graphicsMemoryMegabytes: SystemInfo.graphicsMemorySize,
    processorCount: SystemInfo.processorCount,
    supportsGpuInstancing: SystemInfo.supportsInstancing,
    thermalState: DeviceThermalState.Nominal,
    userPreferredTier: null));

QualityTierProfile profile = selected.Profile;
Application.targetFrameRate = profile.TargetFrameRate;
```

接入边界：

- `QualityTierProfile.AffectsCompetitiveRules` 固定为 `false`，调用方不得把画质档位写入命中率、速度、碰撞、判罚窗口或奖励倍率。
- 玩家偏好可以覆盖自动选择，但 `Critical` 和 `Serious` 热状态会限制过高档位，避免移动端过热。
- 后续接 URP/Shader/Addressables 时，应集中在启动层映射，不要让玩法脚本直接读取设备档位。

## 网络状态机接入建议

当前状态机只负责客户端心跳与重连节奏，不负责真实后端连接：

```csharp
ClientNetworkStateMachine networkState = new(
    NetworkHeartbeatConfig.MobileDefault,
    ReconnectPolicy.MobileDefault);

networkState.BeginConnect(Time.realtimeSinceStartupAsDouble);
networkState.MarkConnected(Time.realtimeSinceStartupAsDouble);
networkState.RecordHeartbeatSent(Time.realtimeSinceStartupAsDouble);
networkState.Tick(Time.realtimeSinceStartupAsDouble);

if (networkState.State == ClientNetworkState.Degraded)
{
    // UI 可展示弱网提示，已确认指令继续进入有限缓冲队列。
}
```

接入边界：

- `Connected` 和 `Degraded` 允许发送在线指令；`Reconnecting` 应暂停新提交并展示重连 UI。
- 心跳超时先进入 `Degraded`，连续漏心跳达到阈值才进入 `Reconnecting`。
- 重连退避由 `ReconnectPolicy` 输出，真实传输层负责按该节奏发起连接。
- 弱网状态不能改变规则数值，只能影响 UI 提示、后台下载、重试节奏和已确认指令缓冲。

## 资源更新接入建议

`ContentUpdatePlanner` 当前只做 manifest 比较：

```csharp
ContentUpdatePlan plan = ContentUpdatePlanner.BuildPlan(localManifest, remoteManifest);
if (plan.HasRequiredUpdates)
{
    // 后续下载器阻塞进入在线内容；当前骨架不负责下载。
}
```

约束：

- `RequiredGameplay` 只能包含规则无关的场景、表现、音频或 UI 资源。
- 竞技规则、判罚、命中、移动和结算逻辑不能通过资源热更新绕过版本审核。
- 可选外观和活动资源应走 `OptionalCosmetic` 或 `EventContent`，并允许弱网下延后下载。

## 合规接入建议

在线入口应先组合检查：

```csharp
bool canEnterOnline = consent.CanEnterOnlineServices && profile.CanUseOnlineMatchmaking;
```

接入边界：

- `ComplianceConsentState.Pending` 应阻止在线服务、社交和数据上报入口。
- 未成年人缺少实名或监护人同意时不能进入在线匹配。
- `RemainingPlaySeconds` 只用于防沉迷时长提醒和准入，不参与对局能力或奖励倍率。
- 后续真实 SDK 接入时，应把 SDK 回调转换成这些纯模型，再由 UI 和账号层消费。

## 验证入口

Subagent_A 新增 Editor 冒烟测试：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoFrameworkSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-a-framework-smoke.log
```

该测试覆盖：

- iPhone 竖屏刘海安全区内容区域不越界。
- 横屏安全区适配组件会把系统遮挡区域转换为 `RectTransform` 锚点。
- 三档画质目录和低端设备/玩家偏好的自动选择。
- 热状态和帧耗升高时从高档降到均衡档，并且不影响竞技规则。
- 心跳超时进入弱网，连续漏心跳进入断线重连，恢复后清零漏心跳计数。
- 弱网指令缓冲队列容量限制、FIFO 回放和数量维护。
- 隐私协议、防沉迷和未成年人在线匹配准入状态。
