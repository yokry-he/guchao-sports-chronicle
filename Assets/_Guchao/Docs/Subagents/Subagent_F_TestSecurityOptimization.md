# Subagent_F 测试、安全与优化接入说明

## 模块定位

Subagent_F 负责把 A-E 的核心契约收束成上线前可重复运行的发布门禁，覆盖全模块 smoke test、公平性校验、防篡改骨架、性能和包体预算、弱网压力、人机 AI 多难度平衡，以及玩家联机帧同步稳定性。

硬边界：

- F 模块只新增测试、安全、优化和发布验收模型，不修改 Gameplay、Rules、Match、AI、Realtime、Framework、Scenes、DynamicEvents、Traits、EasterEggs、Progression、UI、Commerce、Social、Audio 业务实现。
- 不新增竞技数值加成，不改变判罚、计分、命中、速度、体力、碰撞或同步结论。
- AI、联机、规则判罚继续保持服务端权威语义；F 的探针只能验证该语义是否被保留。
- 安全模型当前是可测试接口和 HMAC/SHA256 风格占位，不做真实密钥管理。

## 文件结构

`Assets/_Guchao/Scripts/Testing`

- `ValidationCheckId`：发布门禁检查项 ID，覆盖全模块 smoke、判罚、服务端权威、安全、性能、弱网、AI 平衡和帧同步。
- `ValidationResult`：单项验收结果，包含检查 ID、是否通过和说明。
- `ReleaseGateReport`：发布门禁报告，聚合检查项并输出可读摘要。
- `WeakNetworkScenario` / `NetworkStressResult`：弱网压力模型，验证 `BufferedMatchCommandQueue` 容量受限且不产生竞技补偿。
- `AIBalanceProbe` / `AIBalanceProbeResult`：AI 多难度平衡探针，验证难度只影响 `RiskPreference`。
- `FrameSyncStabilityProbe` / `FrameSyncStabilityProbeResult`：联机同步稳定性探针，验证同输入 checksum 稳定且服务端权威快照优先。

`Assets/_Guchao/Scripts/Security`

- `MatchIntegrityToken`：对局完整性 token，记录 match、frame、actor 和签名。
- `AuthoritativePayloadSigner`：HMAC/SHA256 风格占位签名器，用于测试服务端 payload 防篡改接口。
- `TamperCheckResult`：防篡改检查结果，区分干净 payload 和签名不匹配风险。

`Assets/_Guchao/Scripts/Optimization`

- `PerformanceBudgetProfile`：移动端发布性能预算画像，读取运行时采样并给出表现层降载建议。
- `RuntimeBudgetAssessment`：运行时预算结果，明确 `AffectsCompetitiveRules == false`。
- `BuildSizeBudget` / `BuildSizeBudgetAssessment`：安装包、首包下载和常驻内存预算模型。

`Assets/_Guchao/Scripts/Editor`

- `GuchaoFinalValidationSmokeTests`：最终发布门禁入口，先串联 A-E smoke tests，再运行 F 的安全、性能、弱网、AI 平衡和帧同步检查。

## 安全接入

当前签名器只适合开发期和自动化测试，正式服务端应替换 secret 来源和签发位置：

```csharp
AuthoritativePayloadSigner signer = new("test-secret");
MatchIntegrityToken token = MatchIntegrityToken.Create(
    "match-001",
    frameIndex: 42,
    actorId: "player-1",
    payload: commandPayload,
    signer: signer);

TamperCheckResult result = signer.Verify(token, commandPayload);
```

接入约束：

- 客户端可以持有 token 和 payload，但不能决定最终对局结果。
- 服务端应使用权威密钥重新验签，并按服务器保存的对局状态复核指令。
- 签名失败只能拒绝或降级处理该指令，不能给玩家任何弱网或安全补偿。

## 性能和包体预算

运行时预算读取 Subagent_A 的 `PerformanceTelemetrySample` 和 `ThermalThrottlePolicy`：

```csharp
PerformanceBudgetProfile profile = PerformanceBudgetProfile.MobileReleaseDefault;
RuntimeBudgetAssessment assessment = profile.AssessRuntime(sample);
```

接入约束：

- `ShouldReducePresentationLoad` 只能映射到画质、粒子、后处理、外观特效、后台下载节奏。
- 不允许把性能降档映射到更宽判罚窗口、更高命中率、更低输入延迟、额外移动距离或体力恢复。
- 包体预算需要主 Agent 后续把 Unity build report 的真实大小数据接入 `BuildSizeBudget.Assess(...)`。

## 弱网和联机同步

弱网压力模型验证缓冲队列容量和服务端权威声明：

```csharp
NetworkStressResult result = scenario.Run(
    queue,
    RealtimeSyncConfig.CompetitiveDefault,
    commands);
```

联机同步稳定性探针验证：

- 同一 `MatchStateSnapshot` + `MatchCommand` 产生稳定 checksum。
- `AuthoritativeMatchResult.FinalSnapshot` 使用服务端快照。
- `LocalPreviewSnapshot` 只用于 UI 回滚和解释，不覆盖最终结果。

## AI 平衡测试

`AIBalanceProbe` 会覆盖 `Easy`、`Normal`、`Hard`、`Expert` 四档：

- 风险偏好应随难度递增。
- 所有难度的 `CompetitiveStatModifier` 必须保持 `None`。
- `GrantsCompetitiveAdvantage` 必须为 false。

## 验证入口

```bash
'/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity' \
  -batchmode -quit \
  -projectPath /Users/yokry/Documents/Codex/2026-06-26/c/guchao-sports-chronicle \
  -executeMethod GuchaoSportsChronicle.Editor.GuchaoFinalValidationSmokeTests.RunAll \
  -logFile /Users/yokry/Documents/Codex/2026-06-26/c/work/subagent-f-final-validation-smoke.log
```

当前最终 smoke test 覆盖：

- A：框架、适配、弱网缓冲、合规状态。
- B：规则判罚、AI 无数值加成、服务端权威、帧同步 checksum。
- C：13 套场景、动态事件确定性、表现运动和资源预算。
- D：命格、技能、彩蛋、成长、图鉴均不影响竞技数值。
- E：模式选择、外观、赛季、社交、休闲榜和表现预算均保持非竞技。
- F：发布门禁报告、安全签名防篡改、性能/包体预算、弱网压力、AI 平衡和帧同步稳定性。

## 主 Agent 接入注意

- F 的 smoke test 可作为阶段合并前的总门禁，但不能替代完整 PlayMode、设备真机、弱网代理和服务端集成测试。
- 主 Agent 后续做 iOS 冒烟导出时，应把 build report 大小、内存采样、帧耗和温度数据落入 `PerformanceBudgetProfile` 与 `BuildSizeBudget`。
- 正式服务端接入前，`AuthoritativePayloadSigner` 只能视为接口占位；不能把测试 secret 带入生产。
- 若后续新增规则、运动项目或商业化奖励，需要同步追加 `ValidationCheckId` 和最终 smoke test 覆盖项。
