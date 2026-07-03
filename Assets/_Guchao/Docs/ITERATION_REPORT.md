# 《古潮运动纪》本轮迭代报告

## 阶段范围

本轮按 `1 主 Agent + 6 Subagent` 调度完成首轮可编译骨架与最终发布门禁。当前重点是验证首发核心约束：现实规则优先、无竞技数值氪金、AI 与玩家对战均服务端权威、弱网不补偿、表现层优化不改变比赛结果。

## 2026-06-28 竖切片纠偏

用户明确指出上一版训练场景“完全玩不了、场景不符合文档”。本轮已将篮球训练从占位骨架重做为可阶段反馈的 `竹林轻羽场` 竖切片：

- 场地：使用 `BasketballCourtSpec` 固化真实半场尺寸，篮筐高度 3.05m，生成边线、端线、中线、罚球线、限制区、三分弧和合理冲撞区。
- 场景：生成竹林环境、竹叶回旋和地表浮纹动态事件，采用 `BambooForestCourt` 物理表现参数，并在 HUD 明示“表现层不改判罚”。
- 角色：第一人称视野中加入玩家双手、护腕、篮球服袖口和持球篮球；场内加入 Q 版古风 AI 防守者、防守范围和出手反应。
- 交互：触摸起点不再作为球员站位，拖拽只决定出手目标；确认按钮不会再被规划输入误清空；规划失败、锁定、确认、命中/偏出都有文本和场景反馈。
- 验证：`GuchaoSceneSystemsSmokeTests` 增加真实场景对象检查，覆盖 FIBA 半场、3.05m 篮筐、竹林环境、动态事件、玩家手、AI 防守者和关键交互绑定。

仍未完成的资产级差距：当前角色、竹林、篮架和动态事件仍由 Unity 内置几何体搭建，能验证玩法和方向，但还不是最终商业美术品质。后续需要接入正式 Q 版角色模型、贴图、动画和场景资产。

## 2026-06-28 1v1 操控与公平反馈增强

针对“没有操控感、根本不可能投进”的问题，已继续把篮球竖切片从纯训练投篮推进到第一人称 `1v1 攻框训练`：

- 操控：保留“上拖控制力度、左右控制偏移、松手锁定、点击确认”的低手速策略操作；绿色热区仍稳定锁定篮筐，保证玩家能通过反馈学会投进。
- 对局感：新增 `BasketballDuelScoringService` 和 `BasketballDuelState`，HUD 展示 1v1 回合、玩家/AI 比分和目标分，避免空场投点感。
- 防守压力：`BasketballTrainingController` 根据 AI 防守者到出手线和篮筐的距离计算 `defenderContest01`，UI 显示压力百分比；该压力只进入规则解释，不给予 AI 数值战力。
- 规则解释：`BasketballShotRuleEvaluator` 输出绿色命中、良好命中、抗干扰命中、偏出、规则拒绝，并记录落点误差、防守压力和可解释原因。
- 场景 HUD：新增比分板、AI 防守压力面板，并重新截图验证手机竖屏下可读。
- 验证：`GuchaoFinalValidationSmokeTests.RunAll` 在 `-nographics` 下通过，摘要为 `ReleaseGateReport[2026.06.subagent-f] PASS checks=6`；最新阶段图为 `Build/Previews/BasketballTraining.png`。

## A-F 模块汇总

### Subagent_A：框架、适配、网络与合规

- 已交付移动端安全区、折叠屏/刘海屏布局策略、三档性能降载、网络心跳、重连退避、弱网缓冲队列、隐私协议和未成年人保护模型。
- 核心公平边界：性能和弱网模型只影响表现层、重连节奏和指令缓冲，不改变竞技规则。

### Subagent_B：规则、对局、人机 AI 与实时同步

- 已交付篮球训练规则、判罚溯源、计分/违例事件、对局指令、状态快照、服务端权威结果、AI 难度和帧同步 checksum。
- 核心公平边界：AI 难度只改变风险偏好；最终比分、违例和命中结果以服务端权威快照为准。

### Subagent_C：场景、动态事件与资源调度

- 已交付 13 套首发场景、动态事件牌组、确定性事件 token、场景运动表现适配和资源预加载预算。
- 核心公平边界：动态事件和场景运动只提供可复核环境输入和表现层变化，不直接改判罚。

### Subagent_D：命格、彩蛋、成长与图鉴

- 已交付万级命格组合、合规个人技能、私有彩蛋解锁、自适应成长轨道和图鉴进度。
- 核心公平边界：账号唯一内容只进入叙事、探索、收藏和展示，不进入 `MatchCommand` 或竞技数值。

### Subagent_E：UI、商业化、社交与表现层

- 已交付 UI 流程模型、双对战模式选择、人机难度、玩家匹配/房间草稿、外观穿戴、赛季收藏奖励、休闲榜、好友组队和音效/特效预算。
- 核心公平边界：商业化和表现层奖励不包含胜率、战力、命中率、体力、速度或判罚窗口。

### Subagent_F：测试、安全与优化

- 已交付 `ReleaseGateReport` 发布门禁、`ValidationResult` 检查模型、HMAC/SHA256 风格签名占位、payload 防篡改检查、性能/包体预算、弱网压力模型、AI 平衡探针和帧同步稳定性探针。
- 已新增最终 Editor smoke test：`GuchaoFinalValidationSmokeTests.RunAll`，串联 A-E 并覆盖 F 的公平性、安全、性能、弱网和同步稳定性。

## 验证命令

最终发布门禁：

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoFinalValidationSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-f-final-validation-smoke.log
```

本轮 F 代理本地 RED/GREEN 记录：

- RED：`/Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-f-final-validation-red.log`，预期失败原因为 F 命名空间和模型尚不存在。
- GREEN：`/Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-f-final-validation-green-1.log`，Unity 退出码为 0，最终门禁摘要为 `ReleaseGateReport[2026.06.subagent-f] PASS checks=6`。

## 当前剩余风险

- 当前安全签名是开发期接口占位，未接入真实服务端密钥管理、重放窗口、nonce、会话绑定和密钥轮换。
- 当前弱网压力是模型级测试，尚未接入真实网络代理、丢包注入、延迟抖动、断线重连和多客户端并发。
- 当前性能和包体预算尚未读取 Unity build report、Profiler、真机温度、电量和内存采样。
- 当前规则 smoke test 只覆盖篮球训练骨架，足球、排球、田径完整规则仍需后续按真实规则补齐。
- 当前联机同步测试验证 deterministic checksum 和权威优先，尚未做长局回放、多端漂移、乱序包和服务器快照回滚压测。

## 主 Agent 下一步

1. 运行最终 F smoke test，并归档日志。
2. 运行普通 Unity 编译和 iOS 冒烟导出。
3. 将真实构建大小、内存、帧耗、温度和网络压测数据接入 F 的预算模型。
4. 追加真机移动端竖屏预览图和阶段反馈图。
5. 在服务端接入阶段替换 `AuthoritativePayloadSigner` 的测试 secret，并补重放防护和密钥轮换策略。
