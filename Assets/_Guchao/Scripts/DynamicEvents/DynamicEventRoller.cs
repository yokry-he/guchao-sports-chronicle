using System;
using System.Collections.Generic;
using System.Globalization;
using GuchaoSportsChronicle.Scenes;

namespace GuchaoSportsChronicle.DynamicEvents
{
    /// <summary>
    /// 单局动态事件滚动器。它不使用 UnityEngine.Random，确保服务端、回放和本地预览能用同一 seed 复核结果。
    /// </summary>
    public sealed class DynamicEventRoller
    {
        private readonly DynamicEventDeck deck;

        public DynamicEventRoller(DynamicEventDeck deck)
        {
            this.deck = deck ?? throw new ArgumentNullException(nameof(deck));
        }

        public DynamicEventRoll Roll(SceneDefinition scene, int matchSeed, int frameIndex)
        {
            IReadOnlyList<DynamicEventDefinition> allowed = deck.GetAllowed(scene.Kind);
            if (allowed.Count == 0)
            {
                throw new InvalidOperationException("场景没有可用动态事件：" + scene.Kind);
            }

            uint hash = StableHash(scene.Kind, matchSeed, frameIndex);
            int index = (int)(hash % (uint)allowed.Count);
            DynamicEventDefinition definition = allowed[index];
            string token = string.Concat(
                definition.EventId,
                ":",
                scene.Kind.ToString(),
                ":",
                frameIndex.ToString(CultureInfo.InvariantCulture),
                ":",
                hash.ToString("X8", CultureInfo.InvariantCulture));

            return new DynamicEventRoll(definition, frameIndex, matchSeed, token);
        }

        private static uint StableHash(SceneKind scene, int matchSeed, int frameIndex)
        {
            unchecked
            {
                uint hash = 2166136261u;
                hash = Append(hash, (int)scene);
                hash = Append(hash, matchSeed);
                hash = Append(hash, Math.Max(0, frameIndex));
                hash = Append(hash, 0x53CE_2026);
                return hash;
            }
        }

        private static uint Append(uint hash, int value)
        {
            unchecked
            {
                uint data = (uint)value;
                hash ^= data & 0xFFu;
                hash *= 16777619u;
                hash ^= (data >> 8) & 0xFFu;
                hash *= 16777619u;
                hash ^= (data >> 16) & 0xFFu;
                hash *= 16777619u;
                hash ^= (data >> 24) & 0xFFu;
                hash *= 16777619u;
                return hash;
            }
        }
    }
}
