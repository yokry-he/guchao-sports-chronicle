using System;
using System.Collections.Generic;
using GuchaoSportsChronicle.Framework;

namespace GuchaoSportsChronicle.Scenes
{
    /// <summary>
    /// 场景资源预算。当前以移动端首发包为目标，后续可按设备档位注入不同预算。
    /// </summary>
    public readonly struct SceneResourceBudget
    {
        public SceneResourceBudget(int maxResidentMegabytes, int maxPreloadMegabytes, int maxAdditiveScenes, float unloadGraceSeconds)
        {
            MaxResidentMegabytes = Math.Max(64, maxResidentMegabytes);
            MaxPreloadMegabytes = Math.Max(32, maxPreloadMegabytes);
            MaxAdditiveScenes = Math.Max(1, maxAdditiveScenes);
            UnloadGraceSeconds = Math.Max(0f, unloadGraceSeconds);
        }

        public int MaxResidentMegabytes { get; }
        public int MaxPreloadMegabytes { get; }
        public int MaxAdditiveScenes { get; }
        public float UnloadGraceSeconds { get; }

        public static SceneResourceBudget MobileDefault => new(
            maxResidentMegabytes: 220,
            maxPreloadMegabytes: 140,
            maxAdditiveScenes: 2,
            unloadGraceSeconds: 1.5f);
    }

    /// <summary>
    /// 单个预加载条目。RequiredGameplay 只代表场景资源不可缺失，不允许热更竞技判定代码。
    /// </summary>
    public readonly struct ScenePreloadEntry
    {
        public ScenePreloadEntry(
            SceneKind scene,
            string additiveSceneAddress,
            string packId,
            int residentMegabytes,
            bool includesOptionalCosmetics,
            ResourcePackChannel channel)
        {
            Scene = scene;
            AdditiveSceneAddress = additiveSceneAddress ?? string.Empty;
            PackId = packId ?? string.Empty;
            ResidentMegabytes = Math.Max(0, residentMegabytes);
            IncludesOptionalCosmetics = includesOptionalCosmetics;
            Channel = channel;
        }

        public SceneKind Scene { get; }
        public string AdditiveSceneAddress { get; }
        public string PackId { get; }
        public int ResidentMegabytes { get; }
        public bool IncludesOptionalCosmetics { get; }
        public ResourcePackChannel Channel { get; }
    }

    /// <summary>
    /// 场景预加载计划。它描述资源调度意图，不直接执行 Addressables 或 SceneManager 操作。
    /// </summary>
    public sealed class ScenePreloadPlan
    {
        public ScenePreloadPlan(
            IReadOnlyList<ScenePreloadEntry> preloadEntries,
            IReadOnlyList<SceneKind> unloadScenes,
            int totalResidentMegabytes,
            bool shouldUnloadPreviousScene)
        {
            PreloadEntries = preloadEntries ?? Array.Empty<ScenePreloadEntry>();
            UnloadScenes = unloadScenes ?? Array.Empty<SceneKind>();
            TotalResidentMegabytes = Math.Max(0, totalResidentMegabytes);
            ShouldUnloadPreviousScene = shouldUnloadPreviousScene;
        }

        public IReadOnlyList<ScenePreloadEntry> PreloadEntries { get; }
        public IReadOnlyList<SceneKind> UnloadScenes { get; }
        public int TotalResidentMegabytes { get; }
        public bool ShouldUnloadPreviousScene { get; }
    }

    /// <summary>
    /// 场景资源调度规划器。它优先保留当前场景和下一场景核心资源，可选外观只有在预算允许时才进入预加载。
    /// </summary>
    public sealed class SceneStreamingPlanner
    {
        private readonly SceneResourceBudget budget;

        public SceneStreamingPlanner(SceneResourceBudget budget)
        {
            this.budget = budget;
        }

        public ScenePreloadPlan BuildPreloadPlan(SceneDefinition activeScene, SceneDefinition nextScene, bool includeOptionalCosmetics)
        {
            List<ScenePreloadEntry> entries = new();
            List<SceneKind> unloadScenes = new();
            int totalMb = 0;

            AddEntry(entries, activeScene, includeOptionalCosmetics, ref totalMb);

            bool hasDifferentNextScene = activeScene.Kind != nextScene.Kind;
            if (hasDifferentNextScene && entries.Count < budget.MaxAdditiveScenes)
            {
                AddEntry(entries, nextScene, includeOptionalCosmetics, ref totalMb);
                unloadScenes.Add(activeScene.Kind);
            }

            return new ScenePreloadPlan(
                entries,
                unloadScenes,
                totalMb,
                shouldUnloadPreviousScene: hasDifferentNextScene);
        }

        private void AddEntry(List<ScenePreloadEntry> entries, SceneDefinition scene, bool includeOptionalCosmetics, ref int totalMb)
        {
            int residentMb = scene.Resources.CoreMegabytes;
            bool includesOptional = false;
            int optionalMb = scene.Resources.OptionalCosmeticMegabytes;

            if (includeOptionalCosmetics &&
                optionalMb > 0 &&
                residentMb + optionalMb <= budget.MaxPreloadMegabytes &&
                totalMb + residentMb + optionalMb <= budget.MaxResidentMegabytes)
            {
                residentMb += optionalMb;
                includesOptional = true;
            }

            if (totalMb + residentMb > budget.MaxResidentMegabytes)
            {
                residentMb = Math.Max(0, budget.MaxResidentMegabytes - totalMb);
                includesOptional = false;
            }

            entries.Add(new ScenePreloadEntry(
                scene.Kind,
                scene.AdditiveSceneAddress,
                scene.Resources.PackId,
                residentMb,
                includesOptional,
                ResourcePackChannel.RequiredGameplay));

            totalMb += residentMb;
        }
    }
}
