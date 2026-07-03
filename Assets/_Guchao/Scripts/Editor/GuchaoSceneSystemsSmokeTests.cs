#if UNITY_EDITOR
using System;
using GuchaoSportsChronicle.DynamicEvents;
using GuchaoSportsChronicle.Gameplay;
using GuchaoSportsChronicle.Input;
using GuchaoSportsChronicle.Match;
using GuchaoSportsChronicle.Rules;
using GuchaoSportsChronicle.Scenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// Subagent_C 场景系统冒烟测试。它验证首发场景完整性、动态事件确定性、公平边界和资源调度预算。
    /// </summary>
    public static class GuchaoSceneSystemsSmokeTests
    {
        public static void RunAll()
        {
            VerifyLaunchCatalogContainsThirteenDistinctScenes();
            VerifyLaunchEnvironmentConfigsCoverAllScenes();
            VerifyDynamicEventRollerIsDeterministic();
            VerifyDynamicEventsDoNotDirectlyModifyRules();
            VerifyDynamicEventParameterDeltasArePresentationOnly();
            VerifyMotionAdapterKeepsRealMovementSeparateFromPresentation();
            VerifyStreamingPlannerKeepsBudgetControlled();
            VerifyBambooTrainingSceneIsVisibleAndPlayable();
            VerifyShotDragPreviewCanReachMakeZone();

            UnityEngine.Debug.Log("Guchao scene systems smoke tests passed.");
        }

        private static void VerifyLaunchCatalogContainsThirteenDistinctScenes()
        {
            SceneCatalog catalog = SceneCatalog.CreateLaunchCatalog();

            Require(catalog.Count == 13, "首发场景目录必须包含 13 套差异化场景。");
            Require(catalog.TryGet(SceneKind.PalaceCujuGround, out SceneDefinition palace), "首发目录必须包含宫苑蹴鞠场。");
            Require(catalog.TryGet(SceneKind.RiverTownDragonBoatBank, out SceneDefinition riverTown), "首发目录必须包含水乡竞渡岸。");
            Require(palace.Physics.GroundFriction != riverTown.Physics.GroundFriction, "不同场景应提供差异化地表摩擦参数。");
            Require(palace.Physics.IsRuleReviewOnly, "场景物理参数只能作为服务端可复核环境输入，不能在客户端私自改判罚。");
        }

        private static void VerifyLaunchEnvironmentConfigsCoverAllScenes()
        {
            LaunchSceneEnvironmentCatalog catalog = LaunchSceneEnvironmentCatalog.CreateDefault();

            Require(catalog.Count == 13, "首发场景环境配置必须覆盖 13 套文档指定场景。");

            foreach (SceneKind scene in Enum.GetValues(typeof(SceneKind)))
            {
                Require(catalog.TryGet(scene, out LaunchSceneEnvironmentConfig config), "每个 SceneKind 都必须有环境配置：" + scene);
                Require(config.FrictionCoefficient >= 0.3f && config.FrictionCoefficient <= 1.4f, "地表摩擦必须落在可解释调校范围内：" + scene);
                Require(config.Airflow.Strength01 >= 0f && config.Airflow.Strength01 <= 1f, "气流强度必须规范化：" + scene);
                Require(config.Vision.VisibilityMeters > 0f, "视野配置必须包含可解释可见距离：" + scene);
                Require(!string.IsNullOrWhiteSpace(config.Surface.SurfaceId), "地表配置必须包含稳定 SurfaceId：" + scene);
                Require(config.MutationTags.Count > 0, "每个首发场景必须声明至少一个异变标签：" + scene);
                Require(!config.DirectlyChangesOfficiating, "场景环境配置不能直接修改判罚：" + scene);
            }
        }

        private static void VerifyDynamicEventRollerIsDeterministic()
        {
            SceneCatalog catalog = SceneCatalog.CreateLaunchCatalog();
            DynamicEventDeck deck = DynamicEventDeck.CreateLaunchDeck();
            DynamicEventRoller roller = new(deck);

            DynamicEventRoll first = roller.Roll(catalog.GetRequired(SceneKind.DesertSilkRoadArena), matchSeed: 20260627, frameIndex: 128);
            DynamicEventRoll second = roller.Roll(catalog.GetRequired(SceneKind.DesertSilkRoadArena), matchSeed: 20260627, frameIndex: 128);
            DynamicEventRoll otherFrame = roller.Roll(catalog.GetRequired(SceneKind.DesertSilkRoadArena), matchSeed: 20260627, frameIndex: 129);

            Require(first.Definition.EventId == second.Definition.EventId, "同 seed、同帧、同场景必须滚出稳定动态事件。");
            Require(first.DeterministicToken == second.DeterministicToken, "动态事件 token 必须可复核。");
            Require(first.DeterministicToken != otherFrame.DeterministicToken, "不同帧应产生不同复核 token，避免事件输入不可追溯。");
        }

        private static void VerifyDynamicEventsDoNotDirectlyModifyRules()
        {
            DynamicEventDeck deck = DynamicEventDeck.CreateLaunchDeck();

            for (int i = 0; i < deck.Count; i++)
            {
                DynamicEventDefinition definition = deck.GetAt(i);
                Require(!definition.DirectlyChangesOfficiating, "动态事件不能直接修改判罚结果。");
                Require(definition.CompetitiveEffect == CompetitiveEffect.None, "动态事件不能授予竞技数值优势。");
            }
        }

        private static void VerifyDynamicEventParameterDeltasArePresentationOnly()
        {
            DynamicEventSceneParameterCatalog catalog = DynamicEventSceneParameterCatalog.CreateLaunchDefault();
            DynamicEventDeck deck = DynamicEventDeck.CreateLaunchDeck();

            Require(catalog.Count == deck.Count, "每个首发动态事件都必须有表现参数 delta。");

            for (int i = 0; i < deck.Count; i++)
            {
                DynamicEventDefinition definition = deck.GetAt(i);
                DynamicEventSceneParameterDelta delta = catalog.GetRequired(definition.Kind);

                Require(delta.Kind == definition.Kind, "动态事件 delta 必须和事件定义一一对应。");
                Require(!delta.ChangesOfficiating, "动态事件 delta 不能改判罚：" + definition.EventId);
                Require(!delta.ChangesRealDisplacement, "动态事件 delta 不能改真实位移：" + definition.EventId);
                Require(delta.IsPresentationOnly, "动态事件 delta 只能影响表现和可解释环境参数：" + definition.EventId);
                Require(delta.ExplainableParameterKeys.Count > 0, "动态事件 delta 必须声明可解释参数：" + definition.EventId);
            }
        }

        private static void VerifyMotionAdapterKeepsRealMovementSeparateFromPresentation()
        {
            SceneCatalog catalog = SceneCatalog.CreateLaunchCatalog();
            SceneDefinition scene = catalog.GetRequired(SceneKind.SnowfieldArcheryRange);
            AthleticPresentationProfile presentation = new(1.25f, 1.18f, 0.8f, 0.9f);
            SceneMotionAdapterResult result = SceneMotionAdapter.Adapt(
                scene,
                DynamicEventDeck.CreateLaunchDeck().GetRequired(DynamicEventKind.DriftingSnowLight),
                presentation);

            Require(!result.ChangesRealDisplacement, "场景运动适配不能改变真实位移。");
            Require(!result.ChangesOfficiating, "场景运动适配不能改变判罚。");
            Require(result.Presentation.HangTimeVisualScale > 1f, "运动适配应允许读取 B 的表现夸张参数。");
            Require(result.ServerReview.EnvironmentPayload.Contains("scene=", StringComparison.Ordinal), "需要服务端复核的环境参数必须形成可记录 payload。");
        }

        private static void VerifyStreamingPlannerKeepsBudgetControlled()
        {
            SceneCatalog catalog = SceneCatalog.CreateLaunchCatalog();
            SceneStreamingPlanner planner = new(SceneResourceBudget.MobileDefault);
            ScenePreloadPlan plan = planner.BuildPreloadPlan(
                activeScene: catalog.GetRequired(SceneKind.BambooForestCourt),
                nextScene: catalog.GetRequired(SceneKind.HarborBallCourt),
                includeOptionalCosmetics: true);

            Require(plan.TotalResidentMegabytes <= SceneResourceBudget.MobileDefault.MaxResidentMegabytes, "移动端常驻资源不能超过预算。");
            Require(plan.ShouldUnloadPreviousScene, "切换场景时应规划动态卸载旧场景资源。");
            Require(plan.PreloadEntries.Count >= 2, "预加载计划应至少包含当前场景和下一场景资源。");
        }

        private static void VerifyBambooTrainingSceneIsVisibleAndPlayable()
        {
            const string scenePath = "Assets/_Guchao/Content/Scenes/BasketballTraining.unity";
            GuchaoProjectBootstrapper.ConfigureForIos();
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Require(GameObject.Find("FIBA Half Court Bamboo Planning Surface") != null, "篮球竖切片必须生成真实半场规划地面。");
            Require(GameObject.Find("BambooForestCourt Theme Environment") != null, "篮球竖切片必须包含竹林轻羽场主题环境。");
            Require(GameObject.Find("BambooForestCourt Dynamic Events") != null, "篮球竖切片必须包含可见动态事件根节点。");
            Require(GameObject.Find("First Person Player Hands - 古风交领篮球套") != null, "第一人称对局必须看到玩家手臂和篮球外观线索。");
            Require(GameObject.Find("AI Defender Q版古风防守者") != null, "训练场必须有可见 AI 防守者，而不是空场投点。");

            GameObject hoop = GameObject.Find("Basketball Hoop Target");
            Require(hoop != null, "篮球竖切片必须包含篮筐目标。");
            Require(Mathf.Abs(hoop.transform.position.y - BasketballCourtSpec.HoopHeightMeters) < 0.01f, "篮筐高度必须保持 3.05m。");

            PlannedActionPreview preview = UnityEngine.Object.FindFirstObjectByType<PlannedActionPreview>();
            BasketballTrainingController controller = UnityEngine.Object.FindFirstObjectByType<BasketballTrainingController>();
            Require(preview != null, "场景必须包含投篮规划预览组件。");
            Require(controller != null, "场景必须包含篮球训练控制器。");
            Require(GetObjectReference(preview, "landingMarker") != null, "投篮预览必须绑定落点标记，避免玩家拖动无反馈。");
            Require(GetObjectReference(controller, "playerAnchor") != null, "训练控制器必须绑定真实球员站位，不能用触摸起点代替站位。");
            Require(GetObjectReference(controller, "ruleStatusText") != null, "训练控制器必须绑定规则反馈文本。");
            Require(GetObjectReference(controller, "scoreText") != null, "1v1 竖切片必须绑定比分回合文本，避免玩家只是在空场投篮。");
            Require(GetObjectReference(controller, "contestText") != null, "1v1 竖切片必须绑定 AI 防守压力文本，解释为什么进或不进。");
            Require(GetObjectReference(controller, "powerFill") != null, "训练控制器必须绑定力度条，避免玩家只看到抽象轨迹。");
            Require(GetObjectReference(controller, "aimKnob") != null, "训练控制器必须绑定左右偏移指示器。");
            Require(GetObjectReference(controller, "shotMeterText") != null, "训练控制器必须绑定投篮仪表文字状态。");
        }

        private static void VerifyShotDragPreviewCanReachMakeZone()
        {
            PlannedActionPreview preview = UnityEngine.Object.FindFirstObjectByType<PlannedActionPreview>();
            Require(preview != null, "命中热区测试需要投篮预览组件。");

            TouchPlanCommand command = new(
                screenStart: new Vector2(195f, 260f),
                screenEnd: new Vector2(195f, 760f),
                startedAt: 1d,
                confirmedAt: 2d);

            bool accepted = preview.TryPreview(command, BasketballCourtSpec.DefaultShooterPosition);
            Require(accepted, "向上居中拖动应该生成可确认出手计划。");
            Require(preview.LastIsSweetSpot, "向上居中拖动应该进入绿色命中热区。");
            Require(preview.LastTargetErrorMeters <= BasketballShotRuleConfig.TrainingDefault.HoopRadius, "绿色热区目标误差必须小于训练命中半径。");
            Require(Vector3.Distance(preview.LastEnd, BasketballCourtSpec.HoopProjection) < 0.01f, "绿色热区在训练模式下必须直接锁定篮筐投影，保证玩家能稳定投进。");
        }

        private static UnityEngine.Object GetObjectReference(UnityEngine.Object target, string propertyName)
        {
            SerializedObject serializedObject = new(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            return property != null ? property.objectReferenceValue : null;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
