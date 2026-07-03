# 《古潮运动纪》Unity 工程架构说明

## 当前工程目标

本工程先实现可验证的 Unity 移动端基础框架，服务于第一阶段竖切片：

- 主菜单进入篮球训练赛。
- 比赛内使用第一人称视角。
- 玩家通过拖拽规划路线或目标点，再点击确认执行。
- 规则结果由规则层统一判定，后续可替换为服务端权威校验。
- 付费内容只影响外观，不影响角色数值、命中率、速度或胜负概率。
- iOS 是当前优先打包目标，Android 后续再补模块。

## 模块边界

`Assets/_Guchao/Scripts/Core`

保存跨玩法的基础数据，例如角色命格、外观身份、长期成长标签。这里不写具体运动规则。

`Assets/_Guchao/Scripts/Input`

保存移动端输入抽象。当前只允许“拖拽规划 + 确认执行”的低手速操作，不引入摇杆、连点或微操依赖。

`Assets/_Guchao/Scripts/Rules`

保存运动类型、规则参数和判定接口。客户端可本地预览，但最终比赛结算应由权威规则服务确认。

`Assets/_Guchao/Scripts/Scenes`

保存场景物理与镜头体验配置。古代场景可以夸张，但参数必须可控，避免比赛体验不可预测。

`Assets/_Guchao/Scripts/Match`

保存对局状态、同步快照、AI/玩家模式、篮球 1v1 回合与比分模型。它只消费规则层结果，不读取付费外观或成长数值。

`Assets/_Guchao/Scripts/Gameplay`

保存单局运行时行为，例如读取输入计划、生成预览、触发规则判定和播放反馈。

`Assets/_Guchao/Scripts/UI`

保存菜单、赛后结果、外观展示和轻排行榜 UI。排行榜只呈现趣味、探索、彩蛋等非强竞技指标。

## 设计约束

- 比赛主视角固定为第一人称；第三人称只用于主城、训练、换装预览和宣传镜头。
- 单局时长目标为 2 到 4 分钟。
- 首发运动为篮球、足球、排球、田径。
- 付费商业化仅做皮肤、动作、场景装饰、称号、表情等外观内容。
- 不能出现付费提升基础属性、竞技胜率或排行榜压制的设计。
- 规则层必须保留服务端替换点，避免后续从客户端逻辑硬迁移。

## 竹林轻羽场竖切片

1. `SportKind.Basketball` 作为首个验证运动。
2. `BasketballCourtSpec` 采用 FIBA 半场核心尺寸，1 Unity unit = 1 meter，篮筐高度固定为 3.05m。
3. `TouchPlanCommand` 记录一次拖拽规划输入，但触摸起点不再等同于角色站位。
4. `PlannedActionPreview` 从真实球员站位出发，将上拖力度和左右偏移映射为世界空间出手弧线、落点标记和绿色命中热区。
5. `BasketballTrainingController` 负责第一人称 1v1 攻框闭环：拖动目标、锁定计划、确认出手、播放球路、更新比分/回合、展示 AI 防守压力和规则反馈。
6. `BambooCourtDynamicPresentation` 只驱动竹叶回旋和地表浮纹等表现层动态事件，不改变球体碰撞、命中率或判罚。
7. `BasketballDuelScoringService` 只根据 `BasketballShotResult` 更新玩家比分，AI 防守压力不会自动转化为 AI 得分或战力收益。

## 当前可玩闭环

当前工程已经生成两个场景：

- `Assets/_Guchao/Content/Scenes/MainMenu.unity`：主菜单入口，点击“开始训练”进入篮球训练赛。
- `Assets/_Guchao/Content/Scenes/BasketballTraining.unity`：竹林轻羽场篮球 1v1 攻框训练，包含真实半场比例、3.05m 篮筐、竹林环境、动态叶片/地面浮纹、第一人称手臂、AI 防守者、拖拽路线预览、落点标记、比分回合、AI 防守压力、确认出手按钮和规则反馈。

训练赛操作：

1. 按住场地或鼠标左键开始规划，UI 按钮区域不会触发规划。
2. 从球的位置向上拖动：上拖距离控制力度，左右拖动控制偏移。
3. 进入绿色热区时，系统会把训练目标轻量吸附到篮筐附近，让玩家能稳定理解“为什么能进”。
4. 松手锁定规划线，确认按钮变为可执行。
5. 点击“确认出手”提交给 `BasketballShotRuleEvaluator`，当前仍是本地权威占位，服务端接入时替换为网络复核。
6. 规则层输出 `GreenMake`、`GoodMake`、`ContestedMake`、`Miss` 或 `Invalid`，并记录落点误差与 AI 防守压力。
7. UI 显示力度百分比、左右偏移、2/3 分站位、命中或偏出、趣味分、规则原因、比分回合、AI 防守压力和权威复核占位状态。

规则验证入口：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoRuleSmokeTests.RunAll
```

iOS 冒烟导出入口：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoProjectBootstrapper.BuildIosSmokeTest
```
