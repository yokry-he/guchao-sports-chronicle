# 古潮运动纪

《古潮运动纪》是一个 Unity 移动端商业休闲运动手游工程。项目目标是把“古风潮玩角色 + 现代正规运动 + 第一人称沉浸对局 + 轻操作重策略 + 千人千面成长和彩蛋”落地为可持续迭代的商业手游。

当前仓库保存 Unity 工程源码、场景、项目设置、模块文档和优化后的产品设计文档。Unity 生成目录和本地构建产物不进入 Git。

## 当前状态

- Unity 版本：`6000.5.1f1`
- 当前主平台：iOS
- 当前可玩竖切片：竹林轻羽场篮球 1v1 攻框训练
- 当前场景：
  - `Assets/_Guchao/Content/Scenes/MainMenu.unity`
  - `Assets/_Guchao/Content/Scenes/BasketballTraining.unity`
- 当前核心能力：
  - 第一人称篮球训练闭环
  - 拖动规划 + 点击确认
  - 真实半场比例、3.05m 篮筐、场景动态表现
  - AI 防守压力展示
  - 本地权威规则占位与服务端替换边界
  - A-F Subagent 模块骨架、smoke test 与文档

## 核心硬约束

- 对局规则必须遵从现实运动规则；视觉、节奏和流畅度可以合规夸张。
- 付费内容只能影响外观、收藏、展示和社交表达，不能影响命中率、速度、体力、判罚窗口、胜负概率或竞技排名。
- 玩家命格、彩蛋、成长账号唯一，但不作为竞技战力。
- 操作模型必须轻操作重策略，禁止手速内卷和微操碾压。
- 所有正式对局逻辑最终由服务端权威校验，客户端只负责预览、表现和离线开发替身。
- 首发需要覆盖人机 AI 对战和玩家联机对战，双模式都必须公平。

## 仓库结构

```text
.
├── Assets/_Guchao
│   ├── Content              # Unity 场景和 ScriptableObject 资源
│   ├── Docs                 # 工程架构、迭代报告、Subagent 接入说明
│   └── Scripts              # 运行时、编辑器、规则、场景、UI、测试代码
├── Packages                 # Unity 包依赖
├── ProjectSettings          # Unity 项目配置
├── docs/design              # 优化后的产品、商业化、落地验收文档
└── README.md
```

未提交目录：

- `Library/`
- `Build/`
- `Logs/`
- `UserSettings/`
- `Temp/`

这些目录由 Unity、Xcode 或本地开发流程生成，不应推送到 GitHub。

## 设计文档

- [设计文档索引](docs/design/README.md)
- [核心开发决策最终确认清单（优化版）](docs/design/core-development-decisions-final.md)
- [完整商业化手游设计方案（优化版）](docs/design/commercial-mobile-game-design.md)
- [落地开发验收清单](docs/design/implementation-acceptance-checklist.md)

Unity 工程内部文档：

- [工程架构说明](Assets/_Guchao/Docs/ARCHITECTURE.md)
- [迭代报告](Assets/_Guchao/Docs/ITERATION_REPORT.md)
- [Subagent 调度说明](Assets/_Guchao/Docs/Subagents/CODEX_SUBAGENT_ORCHESTRATION.md)

## 本地打开工程

1. 打开 Unity Hub。
2. 选择 `Open`。
3. 选择本仓库目录：

```text
/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle
```

4. 使用 Unity `6000.5.1f1` 打开。
5. 打开 `Assets/_Guchao/Content/Scenes/MainMenu.unity` 或 `BasketballTraining.unity`。

## 重新生成场景和 iOS 配置

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoProjectBootstrapper.ConfigureForIos
```

## 运行最终 smoke test

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -nographics -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoFinalValidationSmokeTests.RunAll \
  -logFile '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle/Logs/final-validation.log'
```

预期摘要：

```text
ReleaseGateReport[2026.06.subagent-f] PASS checks=6
```

## 生成阶段预览图

篮球训练场：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoProjectBootstrapper.CaptureTrainingPreview \
  -logFile '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle/Logs/capture-training-preview.log'
```

输出：

```text
Build/Previews/BasketballTraining.png
```

主菜单：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoProjectBootstrapper.CaptureMainMenuPreview \
  -logFile '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle/Logs/capture-main-menu-preview.log'
```

输出：

```text
Build/Previews/MainMenuBattleModes.png
```

## iOS 冒烟导出

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle' \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoProjectBootstrapper.BuildIosSmokeTest \
  -logFile '/Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle/Logs/ios-smoke.log'
```

输出：

```text
Build/iOSSmoke/Unity-iPhone.xcodeproj
```

说明：`Build/` 不进入 Git。需要真机安装时，应在本地重新导出并通过 Xcode 或 `xcrun devicectl` 安装。

## Git 工作流

```bash
git status
git add README.md docs Assets Packages ProjectSettings
git commit -m "Update documentation"
git push
```

提交前确认不要加入：

```bash
git status --ignored
```

`Build/`、`Library/`、`Logs/`、`UserSettings/` 应显示为 ignored。

## 下一阶段重点

- 足球、排球、田径真实规则规格和判罚接口。
- 篮球训练从攻框竖切片扩展到更完整的回合对抗。
- 正式角色模型、动作、贴图、UI 资产接入。
- 服务端权威校验、重放防护、同步回滚和弱网压测。
- 商业化外观、赛季、图鉴、社交房间和休闲榜的完整 UI 实现。
