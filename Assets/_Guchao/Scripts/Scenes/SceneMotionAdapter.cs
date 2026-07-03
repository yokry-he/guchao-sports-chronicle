using System.Globalization;
using GuchaoSportsChronicle.DynamicEvents;
using GuchaoSportsChronicle.Match;
using UnityEngine;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 只给表现层使用的场景运动参数。字段名带 Visual，提醒调用方不得把它们写回真实位移、碰撞或判罚。
    /// </summary>
    public readonly struct ScenePresentationMotion
    {
        public ScenePresentationMotion(
            float hangTimeVisualScale,
            float jumpArcVisualScale,
            float ballArcVisualScale,
            float runStepVisualScale,
            float footingNoiseVisualScale,
            float speedLineIntensity)
        {
            HangTimeVisualScale = Mathf.Clamp(hangTimeVisualScale, 1f, 1.35f);
            JumpArcVisualScale = Mathf.Clamp(jumpArcVisualScale, 1f, 1.3f);
            BallArcVisualScale = Mathf.Clamp(ballArcVisualScale, 0.85f, 1.25f);
            RunStepVisualScale = Mathf.Clamp(runStepVisualScale, 0.9f, 1.18f);
            FootingNoiseVisualScale = Mathf.Clamp01(footingNoiseVisualScale);
            SpeedLineIntensity = Mathf.Clamp01(speedLineIntensity);
        }

        public float HangTimeVisualScale { get; }
        public float JumpArcVisualScale { get; }
        public float BallArcVisualScale { get; }
        public float RunStepVisualScale { get; }
        public float FootingNoiseVisualScale { get; }
        public float SpeedLineIntensity { get; }
    }

    /// <summary>
    /// 需要服务端复核的环境信封。它只记录输入来源，不在客户端给出规则结论。
    /// </summary>
    public readonly struct SceneServerReviewEnvelope
    {
        public SceneServerReviewEnvelope(string environmentPayload, bool requiresAuthoritativeReview)
        {
            EnvironmentPayload = environmentPayload ?? string.Empty;
            RequiresAuthoritativeReview = requiresAuthoritativeReview;
        }

        public string EnvironmentPayload { get; }
        public bool RequiresAuthoritativeReview { get; }
    }

    /// <summary>
    /// 场景运动适配结果。ChangesRealDisplacement 和 ChangesOfficiating 必须保持 false，保障现实运动规则 1:1。
    /// </summary>
    public readonly struct SceneMotionAdapterResult
    {
        public SceneMotionAdapterResult(ScenePresentationMotion presentation, SceneServerReviewEnvelope serverReview)
        {
            Presentation = presentation;
            ServerReview = serverReview;
        }

        public ScenePresentationMotion Presentation { get; }
        public SceneServerReviewEnvelope ServerReview { get; }
        public bool ChangesRealDisplacement => false;
        public bool ChangesOfficiating => false;
        public bool GrantsCompetitiveAdvantage => false;
    }

    /// <summary>
    /// 将场景物理、动态事件和 Subagent_B 的 AthleticPresentationProfile 合成为表现层运动参数。
    /// 真实跑动距离、球体碰撞、出界和犯规仍由规则层及服务端权威结果决定。
    /// </summary>
    public static class SceneMotionAdapter
    {
        public static SceneMotionAdapterResult Adapt(
            SceneDefinition scene,
            DynamicEventDefinition dynamicEvent,
            AthleticPresentationProfile athleticPresentation)
        {
            ScenePhysicsTuning physics = scene.Physics;
            float eventIntensity = dynamicEvent.VisualIntensity;

            ScenePresentationMotion presentation = new(
                hangTimeVisualScale: athleticPresentation.HangTimeVisualScale,
                jumpArcVisualScale: athleticPresentation.JumpArcVisualScale,
                ballArcVisualScale: physics.BallArcVisualScale + (eventIntensity * 0.03f),
                runStepVisualScale: physics.RunStepVisualScale,
                footingNoiseVisualScale: 1f - physics.FootingVisualStability + (eventIntensity * 0.2f),
                speedLineIntensity: Mathf.Max(athleticPresentation.SpeedLineIntensity, eventIntensity * 0.45f));

            string payload = string.Concat(
                physics.ToServerReviewPayload(scene.Kind),
                ";",
                dynamicEvent.BuildReviewPayload(scene.Kind, frameIndex: 0),
                ";presentationOnly=true",
                ";realDisplacementScale=", 1f.ToString("0.000", CultureInfo.InvariantCulture),
                ";officiatingChange=false");

            return new SceneMotionAdapterResult(
                presentation,
                new SceneServerReviewEnvelope(payload, physics.IsRuleReviewOnly || dynamicEvent.RequiresServerReview));
        }
    }
}
