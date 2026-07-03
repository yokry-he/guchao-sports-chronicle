#if UNITY_EDITOR
using System.IO;
using GuchaoSportsChronicle.DynamicEvents;
using GuchaoSportsChronicle.Gameplay;
using GuchaoSportsChronicle.Rules;
using GuchaoSportsChronicle.Scenes;
using GuchaoSportsChronicle.UI;
using GuchaoSportsChronicle.AI;
using GuchaoSportsChronicle.Match;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuchaoSportsChronicle.Editor
{
    /// <summary>
    /// 工程初始化入口。用于命令行批处理创建第一版训练场景和 iOS 构建配置。
    /// </summary>
    public static class GuchaoProjectBootstrapper
    {
        private const string MainMenuScenePath = "Assets/_Guchao/Content/Scenes/MainMenu.unity";
        private const string TrainingScenePath = "Assets/_Guchao/Content/Scenes/BasketballTraining.unity";
        private const string RuleSetPath = "Assets/_Guchao/Content/Rules/BasketballTrainingRuleSet.asset";
        private const string IosBundleIdentifier = "com.yokry.guchao.sportschronicle";

        public static void ConfigureForIos()
        {
            Directory.CreateDirectory("Assets/_Guchao/Content/Scenes");
            Directory.CreateDirectory("Assets/_Guchao/Content/Rules");

            MatchRuleSet ruleSet = EnsureBasketballTrainingRuleSet();
            RebuildMainMenuScene();
            RebuildBasketballTrainingScene(ruleSet);

            PlayerSettings.companyName = "Yokry";
            PlayerSettings.productName = "Guchao Sports Chronicle";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, IosBundleIdentifier);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(TrainingScenePath, true)
            };

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void BuildIosSmokeTest()
        {
            ConfigureForIos();

            string outputPath = "Build/iOSSmoke";
            if (Directory.Exists(outputPath))
            {
                Directory.Delete(outputPath, true);
            }

            BuildPlayerOptions options = new()
            {
                scenes = new[] { MainMenuScenePath, TrainingScenePath },
                locationPathName = outputPath,
                target = BuildTarget.iOS,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.InvalidOperationException(
                    $"iOS smoke build failed: {report.summary.result}");
            }
        }

        public static void CaptureTrainingPreview()
        {
            ConfigureForIos();

            Directory.CreateDirectory("Build/Previews");
            EditorSceneManager.OpenScene(TrainingScenePath, OpenSceneMode.Single);
            PrimeTrainingAimingPreview();
            CaptureActiveCamera("Build/Previews/BasketballTraining.png");
        }

        public static void CaptureMainMenuPreview()
        {
            ConfigureForIos();

            Directory.CreateDirectory("Build/Previews");
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            CaptureActiveCamera("Build/Previews/MainMenuBattleModes.png");
        }

        private static void CaptureActiveCamera(string outputPath)
        {
            Camera camera = Object.FindFirstObjectByType<Camera>();
            if (camera == null)
            {
                throw new System.InvalidOperationException("Active scene has no camera to render.");
            }

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 0.35f;
                }
            }

            RenderTexture renderTexture = new(390, 844, 24);
            Texture2D screenshot = new(390, 844, TextureFormat.RGB24, false);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;

            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            camera.Render();
            screenshot.ReadPixels(new Rect(0, 0, 390, 844), 0, 0);
            screenshot.Apply();

            File.WriteAllBytes(outputPath, screenshot.EncodeToPNG());

            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(screenshot);
            Object.DestroyImmediate(renderTexture);
        }

        private static void PrimeTrainingAimingPreview()
        {
            PlannedActionPreview preview = Object.FindAnyObjectByType<PlannedActionPreview>();
            if (preview == null)
            {
                return;
            }

            preview.TryPreview(
                new GuchaoSportsChronicle.Input.TouchPlanCommand(
                    new Vector2(195f, 260f),
                    new Vector2(195f, 760f),
                    1d,
                    2d),
                BasketballCourtSpec.DefaultShooterPosition);

            Image powerFill = GameObject.Find("Power Fill")?.GetComponent<Image>();
            if (powerFill != null)
            {
                powerFill.fillAmount = 1f;
                powerFill.color = new Color(0.35f, 1f, 0.28f, 0.95f);
            }

            Image aimKnob = GameObject.Find("Aim Knob")?.GetComponent<Image>();
            if (aimKnob != null)
            {
                aimKnob.color = new Color(0.35f, 1f, 0.28f, 0.95f);
                aimKnob.rectTransform.anchoredPosition = Vector2.zero;
            }

            GameObject shotMeterPanel = GameObject.Find("Shot Meter Panel");
            Text shotMeterText = shotMeterPanel != null ? shotMeterPanel.GetComponentInChildren<Text>() : null;
            if (shotMeterText != null)
            {
                shotMeterText.text = "绿色必进｜力度100%";
            }
        }

        private static MatchRuleSet EnsureBasketballTrainingRuleSet()
        {
            MatchRuleSet existing = AssetDatabase.LoadAssetAtPath<MatchRuleSet>(RuleSetPath);
            if (existing != null)
            {
                return existing;
            }

            MatchRuleSet ruleSet = ScriptableObject.CreateInstance<MatchRuleSet>();
            AssetDatabase.CreateAsset(ruleSet, RuleSetPath);
            return ruleSet;
        }

        private static void RebuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObject = new("Menu Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.07f, 0.05f);

            GameObject controllerObject = new("Main Menu Controller");
            MainMenuController controller = controllerObject.AddComponent<MainMenuController>();

            Canvas canvas = CreateCanvas("Main Menu Canvas");
            CreateEventSystem();

            Text title = CreateText(canvas.transform, "Title", "古潮运动纪", 44, TextAnchor.MiddleCenter);
            SetStretch(title.rectTransform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.92f));

            Text subtitle = CreateText(canvas.transform, "Subtitle", "公平双模式｜古风运动轻竞技", 20, TextAnchor.MiddleCenter);
            SetStretch(subtitle.rectTransform, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.78f));

            Button startButton = CreateButton(canvas.transform, "Start Training Button", "开始训练", 24);
            SetStretch(startButton.GetComponent<RectTransform>(), new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.18f));
            SetObjectReference(controller, "startTrainingButton", startButton);

            BattleModeSelectionState aiState = BattleModeSelectionState.CreateDefault()
                .SelectMode(MatchMode.HumanVsAI)
                .SelectAIDifficulty(AIDifficulty.Normal);
            BattleModeSelectionState playerState = BattleModeSelectionState.CreateDefault()
                .SelectMode(MatchMode.HumanVsPlayer)
                .BeginMatchmaking("casual-duel");

            Text aiCard = CreatePanelText(
                canvas.transform,
                "Human Vs AI Card",
                "人机对战\n难度：普通\n状态：可开始\n无数值加成",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.18f, 0.18f, 0.13f, 0.92f));
            SetStretch((RectTransform)aiCard.transform.parent, new Vector2(0.08f, 0.45f), new Vector2(0.47f, 0.66f));

            Text playerCard = CreatePanelText(
                canvas.transform,
                "Human Vs Player Card",
                "玩家对战\n匹配：等待中\n房间：可创建\n服务端复核",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.18f, 0.14f, 0.11f, 0.92f));
            SetStretch((RectTransform)playerCard.transform.parent, new Vector2(0.53f, 0.45f), new Vector2(0.92f, 0.66f));

            Text fairness = CreateText(
                canvas.transform,
                "Fairness Note",
                "外观、赛季、彩蛋、图鉴\n均不影响命中、速度、体力或判罚",
                16,
                TextAnchor.MiddleCenter);
            SetStretch(fairness.rectTransform, new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.42f));

            Text social = CreateText(
                canvas.transform,
                "Social Commerce Note",
                "好友组队｜休闲房间｜收藏奖励｜轻排行榜",
                17,
                TextAnchor.MiddleCenter);
            SetStretch(social.rectTransform, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.3f));

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void RebuildBasketballTrainingScene(MatchRuleSet ruleSet)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneDefinition bambooScene = SceneCatalog.CreateLaunchCatalog().GetRequired(SceneKind.BambooForestCourt);
            DynamicEventDefinition leafEvent = DynamicEventDeck.CreateLaunchDeck().GetRequired(DynamicEventKind.BambooLeafWhirl);
            DynamicEventDefinition rippleEvent = DynamicEventDeck.CreateLaunchDeck().GetRequired(DynamicEventKind.TerrainFloatRipple);

            GameObject cameraObject = new("First Person Preview Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 1.7f, -5.15f);
            cameraObject.transform.LookAt(BasketballCourtSpec.HoopCenter + Vector3.up * 0.15f);
            camera.fieldOfView = 68f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.45f, 0.64f, 0.58f);
            RenderSettings.ambientLight = new Color(0.46f, 0.43f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.62f);
            RenderSettings.fogDensity = 0.014f;

            GameObject lightObject = new("Court Sun");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Material courtMaterial = CreateColorMaterial("Bamboo Court Green Stone", new Color(0.36f, 0.48f, 0.36f));
            Material lineMaterial = CreateColorMaterial("Official Court Rice Line", new Color(0.96f, 0.88f, 0.62f));
            Material goldMaterial = CreateColorMaterial("Bamboo Hoop Gold", new Color(1f, 0.74f, 0.26f));
            Material woodMaterial = CreateColorMaterial("Bamboo Wood", new Color(0.54f, 0.36f, 0.16f));
            Material bambooMaterial = CreateColorMaterial("Bamboo Pole", new Color(0.42f, 0.62f, 0.27f));
            Material leafMaterial = CreateColorMaterial("Bamboo Leaf", new Color(0.18f, 0.55f, 0.22f));
            Material vermilionMaterial = CreateColorMaterial("Vermilion Basketball", new Color(0.9f, 0.28f, 0.12f));
            Material cyanMaterial = CreateColorMaterial("Planning Cyan", new Color(0.15f, 0.95f, 0.82f));
            Material inkMaterial = CreateColorMaterial("Ink Cloth", new Color(0.12f, 0.11f, 0.09f));
            Material playerMaterial = CreateColorMaterial("Player Basketball Outfit", new Color(0.88f, 0.18f, 0.12f));
            Material skinMaterial = CreateColorMaterial("Warm Skin", new Color(0.92f, 0.72f, 0.56f));

            GameObject court = CreateBox(
                "FIBA Half Court Bamboo Planning Surface",
                new Vector3(0f, -0.025f, 0f),
                new Vector3(BasketballCourtSpec.CourtWidthMeters, 0.05f, BasketballCourtSpec.HalfCourtLengthMeters),
                courtMaterial);

            BuildOfficialHalfCourtLines(lineMaterial);

            GameObject hoop = CreateHoop(goldMaterial);
            CreateBackboardAndBambooSupport(woodMaterial, bambooMaterial);

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "First Person Vermilion Basketball";
            ball.transform.position = new Vector3(0f, 1.17f, -4.2f);
            ball.transform.localScale = Vector3.one * 0.36f;
            ball.GetComponent<Renderer>().sharedMaterial = vermilionMaterial;

            GameObject playerAnchor = new("Player Real Shooter Anchor");
            playerAnchor.transform.position = BasketballCourtSpec.DefaultShooterPosition;
            CreateFirstPersonHands(playerAnchor.transform, skinMaterial, playerMaterial, cyanMaterial);
            GameObject aiDefender = CreateAiDefender(skinMaterial, inkMaterial, bambooMaterial);

            GameObject landingMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            landingMarker.name = "Shot Landing Target Marker";
            landingMarker.transform.localScale = new Vector3(0.62f, 0.018f, 0.62f);
            landingMarker.GetComponent<Renderer>().sharedMaterial = CreateColorMaterial("Landing Marker", new Color(1f, 0.78f, 0.22f, 0.9f));
            landingMarker.SetActive(false);

            GameObject madeEffect = CreateFeedbackRing("Made Basket Feedback Ring", BasketballCourtSpec.HoopProjection + Vector3.up * 0.12f, cyanMaterial);
            GameObject missEffect = CreateFeedbackRing("Miss Feedback Ring", new Vector3(1.25f, 0.12f, 3.05f), CreateColorMaterial("Miss Vermilion", new Color(1f, 0.2f, 0.12f)));
            madeEffect.SetActive(false);
            missEffect.SetActive(false);

            GameObject bambooEnvironment = BuildBambooEnvironment(bambooMaterial, leafMaterial, woodMaterial);
            GameObject leafRoot = BuildBambooLeafWhirl(leafEvent, leafMaterial);
            GameObject rippleRoot = BuildTerrainFloatRipple(rippleEvent, cyanMaterial);
            GameObject dynamicRoot = new("BambooForestCourt Dynamic Events");
            leafRoot.transform.SetParent(dynamicRoot.transform, true);
            rippleRoot.transform.SetParent(dynamicRoot.transform, true);
            BambooCourtDynamicPresentation dynamicPresentation = dynamicRoot.AddComponent<BambooCourtDynamicPresentation>();
            SetObjectReference(dynamicPresentation, "leafRoot", leafRoot.transform);
            SetObjectReference(dynamicPresentation, "rippleRoot", rippleRoot.transform);

            CreateSceneTitle("竹林轻羽场", new Vector3(0f, 4.15f, 5.95f), new Color(0.98f, 0.88f, 0.62f));
            CreateSceneTitle("真实半场训练｜拖动规划 + 点击确认", new Vector3(0f, 3.55f, 5.85f), new Color(0.9f, 1f, 0.78f), 24, 0.055f);

            GameObject actionPreview = new("Planned Action Preview");
            LineRenderer lineRenderer = actionPreview.AddComponent<LineRenderer>();
            lineRenderer.widthMultiplier = 0.032f;
            lineRenderer.positionCount = 12;
            lineRenderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.startColor = new Color(0.2f, 0.95f, 0.8f);
            lineRenderer.endColor = new Color(1f, 0.78f, 0.22f);
            PlannedActionPreview preview = actionPreview.AddComponent<PlannedActionPreview>();
            SetObjectReference(preview, "playCamera", camera);
            SetObjectReference(preview, "ruleSet", ruleSet);
            SetObjectReference(preview, "landingMarker", landingMarker.transform);

            Canvas canvas = CreateCanvas("Training HUD Canvas");
            CreateEventSystem();

            Text sceneBadge = CreatePanelText(
                canvas.transform,
                "Scene Physics Badge",
                $"{bambooScene.DisplayName}\n摩擦 {bambooScene.Physics.GroundFriction:0.00}｜风向 {bambooScene.Physics.PrevailingWind.x:0.00},{bambooScene.Physics.PrevailingWind.z:0.00}｜表现层不改判罚",
                14,
                TextAnchor.MiddleCenter,
                new Color(0.08f, 0.16f, 0.1f, 0.74f));
            SetStretch((RectTransform)sceneBadge.transform.parent, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));

            Text score = CreatePanelText(
                canvas.transform,
                "Basketball Duel Score Panel",
                "1v1 攻框｜R1\n玩家 0:0 AI｜目标7",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.05f, 0.08f, 0.08f, 0.82f));
            SetStretch((RectTransform)score.transform.parent, new Vector2(0.05f, 0.735f), new Vector2(0.5f, 0.845f));

            Text instruction = CreateText(canvas.transform, "Instruction Text", "从球的位置向上拖动：上拖控制力度，左右控制偏移。", 18, TextAnchor.MiddleCenter);
            SetStretch(instruction.rectTransform, new Vector2(0.06f, 0.645f), new Vector2(0.94f, 0.715f));

            Text result = CreateText(canvas.transform, "Result Text", "竹林轻羽场｜第一人称 1v1 攻框训练", 20, TextAnchor.MiddleCenter);
            SetStretch(result.rectTransform, new Vector2(0.06f, 0.555f), new Vector2(0.94f, 0.635f));

            Text ruleStatus = CreatePanelText(
                canvas.transform,
                "Rule Status Panel",
                "规则复核：等待出手计划",
                15,
                TextAnchor.MiddleCenter,
                new Color(0.12f, 0.09f, 0.06f, 0.76f));
            SetStretch((RectTransform)ruleStatus.transform.parent, new Vector2(0.57f, 0.185f), new Vector2(0.96f, 0.285f));

            Text contest = CreatePanelText(
                canvas.transform,
                "AI Contest Panel",
                "AI 防守：站位观察中，不提供数值加成。",
                14,
                TextAnchor.MiddleCenter,
                new Color(0.11f, 0.12f, 0.16f, 0.78f));
            SetStretch((RectTransform)contest.transform.parent, new Vector2(0.57f, 0.295f), new Vector2(0.96f, 0.37f));

            Text shotMeterText = CreatePanelText(
                canvas.transform,
                "Shot Meter Panel",
                "拖动后显示力度和左右偏移",
                14,
                TextAnchor.MiddleCenter,
                new Color(0.06f, 0.12f, 0.08f, 0.78f));
            RectTransform shotMeterPanel = (RectTransform)shotMeterText.transform.parent;
            SetStretch(shotMeterPanel, new Vector2(0.04f, 0.185f), new Vector2(0.43f, 0.285f));

            Image powerFill = CreateMeterFill(shotMeterPanel, "Power Fill");
            SetStretch(powerFill.rectTransform, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.34f));

            Image aimTrack = CreateMeterTrack(shotMeterPanel, "Aim Track", new Color(0.9f, 0.86f, 0.62f, 0.55f));
            SetStretch(aimTrack.rectTransform, new Vector2(0.2f, 0.47f), new Vector2(0.8f, 0.58f));

            Image aimSweetZone = CreateMeterTrack(shotMeterPanel, "Aim Green Zone", new Color(0.35f, 1f, 0.28f, 0.78f));
            SetStretch(aimSweetZone.rectTransform, new Vector2(0.42f, 0.44f), new Vector2(0.58f, 0.61f));

            Image aimKnob = CreateMeterTrack(shotMeterPanel, "Aim Knob", new Color(1f, 0.78f, 0.22f, 0.95f));
            RectTransform aimKnobRect = aimKnob.rectTransform;
            aimKnobRect.anchorMin = new Vector2(0.5f, 0.525f);
            aimKnobRect.anchorMax = new Vector2(0.5f, 0.525f);
            aimKnobRect.sizeDelta = new Vector2(16f, 24f);
            aimKnobRect.anchoredPosition = Vector2.zero;
            shotMeterText.transform.SetAsLastSibling();

            Button confirm = CreateButton(canvas.transform, "Confirm Shot Button", "确认出手", 22);
            SetStretch(confirm.GetComponent<RectTransform>(), new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.16f));

            GameObject controllerObject = new("Basketball Training Controller");
            BasketballTrainingController controller = controllerObject.AddComponent<BasketballTrainingController>();
            SetObjectReference(controller, "playCamera", camera);
            SetObjectReference(controller, "actionPreview", preview);
            SetObjectReference(controller, "hoopTarget", hoop.transform);
            SetObjectReference(controller, "instructionText", instruction);
            SetObjectReference(controller, "resultText", result);
            SetObjectReference(controller, "confirmButton", confirm);
            SetObjectReference(controller, "shotBall", ball.transform);
            SetObjectReference(controller, "playerAnchor", playerAnchor.transform);
            SetObjectReference(controller, "aiDefender", aiDefender.transform);
            SetObjectReference(controller, "ruleStatusText", ruleStatus);
            SetObjectReference(controller, "scoreText", score);
            SetObjectReference(controller, "contestText", contest);
            SetObjectReference(controller, "powerFill", powerFill);
            SetObjectReference(controller, "aimKnob", aimKnob);
            SetObjectReference(controller, "shotMeterText", shotMeterText);
            SetObjectReference(controller, "madeEffectRoot", madeEffect);
            SetObjectReference(controller, "missEffectRoot", missEffect);
            SetFloatValue(controller, "ballArcVisualScale", bambooScene.Physics.BallArcVisualScale);

            bambooEnvironment.name = "BambooForestCourt Theme Environment";

            EditorSceneManager.SaveScene(scene, TrainingScenePath);
        }

        private static void BuildOfficialHalfCourtLines(Material lineMaterial)
        {
            float w = BasketballCourtSpec.LineWidthMeters;
            float halfWidth = BasketballCourtSpec.SidelineX;
            float endZ = BasketballCourtSpec.EndLineZ;
            float centerZ = BasketballCourtSpec.CenterLineZ;

            CreateLineSegment("Official End Line", new Vector3(-halfWidth, 0.03f, endZ), new Vector3(halfWidth, 0.03f, endZ), w, lineMaterial);
            CreateLineSegment("Official Center Line", new Vector3(-halfWidth, 0.03f, centerZ), new Vector3(halfWidth, 0.03f, centerZ), w, lineMaterial);
            CreateLineSegment("Official Left Sideline", new Vector3(-halfWidth, 0.031f, centerZ), new Vector3(-halfWidth, 0.031f, endZ), w, lineMaterial);
            CreateLineSegment("Official Right Sideline", new Vector3(halfWidth, 0.031f, centerZ), new Vector3(halfWidth, 0.031f, endZ), w, lineMaterial);

            float laneHalfWidth = BasketballCourtSpec.RestrictedAreaWidthMeters * 0.5f;
            float freeThrowZ = endZ - BasketballCourtSpec.FreeThrowLineFromEndLineMeters;
            CreateLineSegment("Official Free Throw Line", new Vector3(-BasketballCourtSpec.FreeThrowLineWidthMeters * 0.5f, 0.035f, freeThrowZ), new Vector3(BasketballCourtSpec.FreeThrowLineWidthMeters * 0.5f, 0.035f, freeThrowZ), w, lineMaterial);
            CreateLineSegment("Official Left Lane Line", new Vector3(-laneHalfWidth, 0.034f, freeThrowZ), new Vector3(-laneHalfWidth, 0.034f, endZ), w, lineMaterial);
            CreateLineSegment("Official Right Lane Line", new Vector3(laneHalfWidth, 0.034f, freeThrowZ), new Vector3(laneHalfWidth, 0.034f, endZ), w, lineMaterial);

            Vector3 hoop = BasketballCourtSpec.HoopProjection;
            CreateArcSegments("Official Three Point Arc", hoop, BasketballCourtSpec.ThreePointRadiusMeters, 205f, 335f, 36, w, lineMaterial);
            CreateArcSegments("Official Free Throw Semi Circle", new Vector3(0f, 0f, freeThrowZ), BasketballCourtSpec.FreeThrowCircleRadiusMeters, 180f, 360f, 18, w, lineMaterial);
            CreateArcSegments("Official No Charge Semi Circle", hoop, BasketballCourtSpec.NoChargeSemiCircleRadiusMeters, 205f, 335f, 18, w, lineMaterial);
        }

        private static GameObject CreateHoop(Material goldMaterial)
        {
            GameObject hoopRoot = new("Basketball Hoop Target");
            hoopRoot.transform.position = BasketballCourtSpec.HoopCenter;

            int segments = 20;
            float radius = BasketballCourtSpec.HoopInnerDiameterMeters * 0.5f;
            for (int index = 0; index < segments; index++)
            {
                float angle = index / (float)segments * Mathf.PI * 2f;
                Vector3 position = BasketballCourtSpec.HoopCenter + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bead.name = $"Hoop Rim Bead {index:00}";
                bead.transform.SetParent(hoopRoot.transform, true);
                bead.transform.position = position;
                bead.transform.localScale = Vector3.one * 0.055f;
                bead.GetComponent<Renderer>().sharedMaterial = goldMaterial;
            }

            return hoopRoot;
        }

        private static void CreateBackboardAndBambooSupport(Material woodMaterial, Material bambooMaterial)
        {
            CreateBox(
                "Official Backboard 1.8m x 1.05m",
                BasketballCourtSpec.BackboardCenter,
                new Vector3(BasketballCourtSpec.BackboardWidthMeters, BasketballCourtSpec.BackboardHeightMeters, 0.08f),
                woodMaterial);

            CreateBox("Backboard Target Square", BasketballCourtSpec.BackboardCenter + new Vector3(0f, -0.08f, -0.046f), new Vector3(0.62f, 0.44f, 0.02f), bambooMaterial);
            CreateBox("Bamboo Hoop Support Post", new Vector3(0f, 1.55f, BasketballCourtSpec.EndLineZ + 0.48f), new Vector3(0.24f, 3.1f, 0.24f), bambooMaterial);
            CreateBox("Bamboo Hoop Support Arm", new Vector3(0f, 3.08f, BasketballCourtSpec.EndLineZ - 0.42f), new Vector3(0.18f, 0.18f, 1.8f), bambooMaterial);
        }

        private static GameObject BuildBambooEnvironment(Material bambooMaterial, Material leafMaterial, Material woodMaterial)
        {
            GameObject root = new("BambooForestCourt Theme Environment");
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (6.65f + (i % 3) * 0.22f);
                float z = BasketballCourtSpec.CenterLineZ + 0.8f + i * 0.9f;
                GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = $"Bamboo Pole {i:00}";
                pole.transform.SetParent(root.transform, true);
                pole.transform.position = new Vector3(x, 1.65f, z);
                pole.transform.localScale = new Vector3(0.09f, 1.65f + (i % 4) * 0.16f, 0.09f);
                pole.GetComponent<Renderer>().sharedMaterial = bambooMaterial;

                for (int leaf = 0; leaf < 3; leaf++)
                {
                    GameObject blade = CreateBox(
                        $"Bamboo Pole {i:00} Leaf {leaf}",
                        new Vector3(x + side * (0.2f + leaf * 0.08f), 2.75f + leaf * 0.16f, z + leaf * 0.12f),
                        new Vector3(0.52f, 0.025f, 0.12f),
                        leafMaterial);
                    blade.transform.SetParent(root.transform, true);
                    blade.transform.rotation = Quaternion.Euler(0f, side < 0 ? 28f : -28f, 12f);
                }
            }

            for (int i = 0; i < 6; i++)
            {
                float x = -6f + i * 2.4f;
                CreateBox($"Bamboo Rail {i:00}", new Vector3(x, 0.45f, BasketballCourtSpec.CenterLineZ - 0.45f), new Vector3(1.25f, 0.12f, 0.12f), woodMaterial).transform.SetParent(root.transform, true);
            }

            CreateStoneLantern("Left Stone Lantern", new Vector3(-6.6f, 0.55f, 5.8f), root.transform, woodMaterial);
            CreateStoneLantern("Right Stone Lantern", new Vector3(6.6f, 0.55f, 5.8f), root.transform, woodMaterial);
            return root;
        }

        private static GameObject BuildBambooLeafWhirl(DynamicEventDefinition eventDefinition, Material leafMaterial)
        {
            GameObject root = new("BambooLeafWhirl Dynamic Event");
            for (int i = 0; i < 28; i++)
            {
                float angle = i / 28f * Mathf.PI * 2f;
                float radius = 1.8f + (i % 5) * 0.55f;
                GameObject leaf = CreateBox(
                    $"{eventDefinition.DisplayName} Leaf {i:00}",
                    new Vector3(Mathf.Cos(angle) * radius, 1.15f + (i % 4) * 0.05f, 0.25f + Mathf.Sin(angle) * radius),
                    new Vector3(0.22f, 0.018f, 0.08f),
                    leafMaterial);
                leaf.transform.SetParent(root.transform, true);
                leaf.transform.rotation = Quaternion.Euler(15f, -angle * Mathf.Rad2Deg, 8f);
            }

            return root;
        }

        private static GameObject BuildTerrainFloatRipple(DynamicEventDefinition eventDefinition, Material material)
        {
            GameObject root = new("TerrainFloatRipple Dynamic Event");
            for (int i = 0; i < 4; i++)
            {
                GameObject ripple = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ripple.name = $"{eventDefinition.DisplayName} Ring {i:00}";
                ripple.transform.SetParent(root.transform, true);
                ripple.transform.position = new Vector3(0f, 0.045f + i * 0.004f, -0.5f + i * 0.22f);
                ripple.transform.localScale = new Vector3(1f + i * 0.55f, 0.012f, 1f + i * 0.55f);
                ripple.GetComponent<Renderer>().sharedMaterial = material;
            }

            return root;
        }

        private static void CreateFirstPersonHands(Transform playerAnchor, Material skinMaterial, Material outfitMaterial, Material braceletMaterial)
        {
            GameObject root = new("First Person Player Hands - 古风交领篮球套");
            root.transform.position = playerAnchor.position;
            root.transform.SetParent(playerAnchor, true);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject sleeve = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sleeve.name = side < 0 ? "Left Red Basketball Sleeve" : "Right Red Basketball Sleeve";
                sleeve.transform.SetParent(root.transform, true);
                sleeve.transform.position = new Vector3(side * 0.36f, 1.05f, -4.45f);
                sleeve.transform.rotation = Quaternion.Euler(74f, 0f, side * 12f);
                sleeve.transform.localScale = new Vector3(0.09f, 0.46f, 0.09f);
                sleeve.GetComponent<Renderer>().sharedMaterial = outfitMaterial;

                GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hand.name = side < 0 ? "Left First Person Hand" : "Right First Person Hand";
                hand.transform.SetParent(root.transform, true);
                hand.transform.position = new Vector3(side * 0.24f, 1.18f, -4.18f);
                hand.transform.localScale = new Vector3(0.16f, 0.11f, 0.18f);
                hand.GetComponent<Renderer>().sharedMaterial = skinMaterial;

                GameObject bracelet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bracelet.name = side < 0 ? "Left Guofeng Wrist Guard" : "Right Guofeng Wrist Guard";
                bracelet.transform.SetParent(root.transform, true);
                bracelet.transform.position = new Vector3(side * 0.3f, 1.1f, -4.32f);
                bracelet.transform.rotation = sleeve.transform.rotation;
                bracelet.transform.localScale = new Vector3(0.11f, 0.04f, 0.11f);
                bracelet.GetComponent<Renderer>().sharedMaterial = braceletMaterial;
            }

            CreateShotGuideOrb("Shooter Foot Position Ring", BasketballCourtSpec.DefaultShooterPosition + Vector3.up * 0.04f, braceletMaterial, 0.28f);
        }

        private static GameObject CreateAiDefender(Material skinMaterial, Material outfitMaterial, Material accentMaterial)
        {
            GameObject root = new("AI Defender Q版古风防守者");
            root.transform.position = new Vector3(0f, 0f, 2.65f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "AI Defender Outfit Body";
            body.transform.SetParent(root.transform, true);
            body.transform.position = new Vector3(0f, 0.85f, 2.65f);
            body.transform.localScale = new Vector3(0.62f, 0.62f, 0.62f);
            body.GetComponent<Renderer>().sharedMaterial = outfitMaterial;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "AI Defender Q版 Head";
            head.transform.SetParent(root.transform, true);
            head.transform.position = new Vector3(0f, 1.65f, 2.65f);
            head.transform.localScale = Vector3.one * 0.42f;
            head.GetComponent<Renderer>().sharedMaterial = skinMaterial;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                arm.name = side < 0 ? "AI Left Blocking Arm" : "AI Right Blocking Arm";
                arm.transform.SetParent(root.transform, true);
                arm.transform.position = new Vector3(side * 0.5f, 1.25f, 2.62f);
                arm.transform.rotation = Quaternion.Euler(0f, 0f, side * 62f);
                arm.transform.localScale = new Vector3(0.06f, 0.46f, 0.06f);
                arm.GetComponent<Renderer>().sharedMaterial = accentMaterial;
            }

            GameObject stance = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stance.name = "AI Defender Fair Stance Range";
            stance.transform.SetParent(root.transform, true);
            stance.transform.position = new Vector3(0f, 0.035f, 2.65f);
            stance.transform.localScale = new Vector3(0.9f, 0.012f, 0.9f);
            stance.GetComponent<Renderer>().sharedMaterial = accentMaterial;
            return root;
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static void CreateLineSegment(string name, Vector3 start, Vector3 end, float width, Material material)
        {
            Vector3 midpoint = (start + end) * 0.5f;
            Vector3 direction = end - start;
            float length = direction.magnitude;
            GameObject segment = CreateBox(name, midpoint, new Vector3(width, 0.02f, length), material);
            segment.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private static void CreateArcSegments(string name, Vector3 center, float radius, float startDegrees, float endDegrees, int segments, float width, Material material)
        {
            Vector3 previous = ArcPoint(center, radius, startDegrees);
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(startDegrees, endDegrees, t);
                Vector3 next = ArcPoint(center, radius, angle);
                CreateLineSegment($"{name} {i:00}", previous + Vector3.up * 0.036f, next + Vector3.up * 0.036f, width, material);
                previous = next;
            }
        }

        private static Vector3 ArcPoint(Vector3 center, float radius, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(center.x + Mathf.Cos(radians) * radius, 0f, center.z + Mathf.Sin(radians) * radius);
        }

        private static void CreateStoneLantern(string name, Vector3 position, Transform parent, Material material)
        {
            GameObject root = new(name);
            root.transform.SetParent(parent, true);
            CreateBox(name + " Base", position + Vector3.up * 0.05f, new Vector3(0.48f, 0.1f, 0.48f), material).transform.SetParent(root.transform, true);
            CreateBox(name + " Pillar", position + Vector3.up * 0.34f, new Vector3(0.18f, 0.52f, 0.18f), material).transform.SetParent(root.transform, true);
            CreateBox(name + " Cap", position + Vector3.up * 0.68f, new Vector3(0.54f, 0.12f, 0.54f), material).transform.SetParent(root.transform, true);
        }

        private static void CreateCourtLine(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = name;
            line.transform.position = position;
            line.transform.localScale = scale;
            line.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateShotGuideOrb(string name, Vector3 position, Material material, float size)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = name;
            marker.transform.position = position;
            marker.transform.localScale = Vector3.one * size;
            marker.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static GameObject CreateFeedbackRing(string name, Vector3 position, Material material)
        {
            GameObject root = new(name);
            for (int index = 0; index < 16; index++)
            {
                float angle = index / 16f * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.85f;
                GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bead.name = $"{name} Bead {index:00}";
                bead.transform.SetParent(root.transform, false);
                bead.transform.position = position + offset;
                bead.transform.localScale = Vector3.one * 0.08f;
                bead.GetComponent<Renderer>().sharedMaterial = material;
            }

            return root;
        }

        private static void CreatePillarPair(Material woodMaterial, Material inkMaterial, Material bannerMaterial)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.7f;
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = side < 0 ? "Left Court Pillar" : "Right Court Pillar";
                pillar.transform.position = new Vector3(x, 1.25f, 3.9f);
                pillar.transform.localScale = new Vector3(0.22f, 1.25f, 0.22f);
                pillar.GetComponent<Renderer>().sharedMaterial = inkMaterial;

                GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beam.name = side < 0 ? "Left Banner Beam" : "Right Banner Beam";
                beam.transform.position = new Vector3(x, 2.55f, 3.9f);
                beam.transform.localScale = new Vector3(0.85f, 0.12f, 0.12f);
                beam.GetComponent<Renderer>().sharedMaterial = woodMaterial;

                GameObject banner = GameObject.CreatePrimitive(PrimitiveType.Cube);
                banner.name = side < 0 ? "Left Training Banner" : "Right Training Banner";
                banner.transform.position = new Vector3(x + side * 0.28f, 2.05f, 3.86f);
                banner.transform.localScale = new Vector3(0.36f, 0.72f, 0.04f);
                banner.GetComponent<Renderer>().sharedMaterial = bannerMaterial;
            }
        }

        private static void CreateSceneTitle(string content, Vector3 position, Color color)
        {
            CreateSceneTitle(content, position, color, 42, 0.08f);
        }

        private static void CreateSceneTitle(string content, Vector3 position, Color color, int fontSize, float characterSize)
        {
            GameObject title = new("World Title Text");
            title.transform.position = position;
            title.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
            TextMesh textMesh = title.AddComponent<TextMesh>();
            textMesh.text = content;
            textMesh.fontSize = fontSize;
            textMesh.characterSize = characterSize;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = color;
        }

        private static Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new(name);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390f, 844f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment)
        {
            GameObject textObject = new(name);
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = new Color(0.98f, 0.93f, 0.82f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, int fontSize)
        {
            GameObject buttonObject = new(name);
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.78f, 0.18f, 0.12f);
            Button button = buttonObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.3f, 0.16f);
            colors.pressedColor = new Color(0.52f, 0.1f, 0.08f);
            colors.disabledColor = new Color(0.24f, 0.22f, 0.2f);
            button.colors = colors;

            Text text = CreateText(buttonObject.transform, "Label", label, fontSize, TextAnchor.MiddleCenter);
            SetStretch(text.rectTransform, Vector2.zero, Vector2.one);
            return button;
        }

        private static Image CreateMeterFill(Transform parent, string name)
        {
            GameObject imageObject = new(name);
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = new Color(1f, 0.78f, 0.22f, 0.95f);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 0f;
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateMeterTrack(Transform parent, string name, Color color)
        {
            GameObject imageObject = new(name);
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreatePanelText(Transform parent, string name, string content, int fontSize, TextAnchor alignment, Color backgroundColor)
        {
            GameObject panelObject = new(name);
            panelObject.transform.SetParent(parent, false);
            Image image = panelObject.AddComponent<Image>();
            image.color = backgroundColor;
            image.raycastTarget = false;

            Text text = CreateText(panelObject.transform, "Text", content, fontSize, alignment);
            SetStretch(text.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
            return text;
        }

        private static void SetStretch(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private static Material CreateColorMaterial(string name, Color color)
        {
            Material material = new(Shader.Find("Standard"))
            {
                name = name,
                color = color
            };
            return material;
        }

        private static void SetObjectReference(Object target, string propertyName, Object value)
        {
            SerializedObject serializedObject = new(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetFloatValue(Object target, string propertyName, float value)
        {
            SerializedObject serializedObject = new(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            property.floatValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
#endif
