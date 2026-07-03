using System.Collections.Generic;
using UnityEngine;

namespace GuchaoSportsChronicle.Progression
{
    /// <summary>
    /// 图鉴收藏进度。它记录特质、彩蛋和场景探索度，只能用于收藏展示和探索总结。
    /// </summary>
    public sealed class CodexCollectionProgress
    {
        private readonly HashSet<string> traitIds = new();
        private readonly HashSet<string> easterEggIds = new();
        private readonly Dictionary<string, float> sceneExploration = new();

        public CodexCollectionProgress(string accountId)
        {
            AccountId = accountId ?? string.Empty;
        }

        public string AccountId { get; }
        public int UnlockedTraitCount => traitIds.Count;
        public int UnlockedEasterEggCount => easterEggIds.Count;
        public bool AffectsCompetitiveStats => false;

        public float TotalDiscoveryScore => UnlockedTraitCount + UnlockedEasterEggCount + SumSceneExploration();

        public bool UnlockTrait(string traitId)
        {
            return !string.IsNullOrWhiteSpace(traitId) && traitIds.Add(traitId);
        }

        public bool UnlockEasterEgg(string easterEggId)
        {
            return !string.IsNullOrWhiteSpace(easterEggId) && easterEggIds.Add(easterEggId);
        }

        public void AddSceneExploration(string sceneId, float amount)
        {
            if (string.IsNullOrWhiteSpace(sceneId) || amount <= 0f)
            {
                return;
            }

            sceneExploration.TryGetValue(sceneId, out float current);
            sceneExploration[sceneId] = Mathf.Clamp01(current + amount);
        }

        public float GetSceneExploration(string sceneId)
        {
            sceneExploration.TryGetValue(sceneId ?? string.Empty, out float value);
            return value;
        }

        private float SumSceneExploration()
        {
            float total = 0f;
            foreach (float value in sceneExploration.Values)
            {
                total += value;
            }

            return total;
        }
    }
}
