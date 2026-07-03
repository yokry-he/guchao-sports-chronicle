using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Traits
{
    /// <summary>
    /// 万级命格组合生成器。同账号在同一赛季盐下稳定，不同账号依靠 SHA-256 派生维度选择形成高概率差异。
    /// </summary>
    public sealed class UniqueFateGenerator
    {
        private readonly List<TraitAxis> axes;
        private readonly string seasonSalt;

        public UniqueFateGenerator(string seasonSalt, IEnumerable<TraitAxis> axes)
        {
            this.seasonSalt = string.IsNullOrWhiteSpace(seasonSalt) ? "launch" : seasonSalt.Trim();
            this.axes = new List<TraitAxis>();

            if (axes == null)
            {
                return;
            }

            foreach (TraitAxis axis in axes)
            {
                if (axis != null && axis.Count > 0)
                {
                    this.axes.Add(axis);
                }
            }
        }

        public long TotalPossibleCombinations
        {
            get
            {
                long total = 1;
                foreach (TraitAxis axis in axes)
                {
                    total *= axis.Count;
                }

                return total;
            }
        }

        public TraitCombination Generate(string accountId)
        {
            FateSeed seed = new(accountId, seasonSalt);
            List<TraitFacet> selected = new();

            for (int i = 0; i < axes.Count; i++)
            {
                TraitAxis axis = axes[i];
                ulong value = FateSeed.HashToUInt64(seed.DerivationKey + "|" + axis.AxisId + "|" + i, i % 24);
                selected.Add(axis.GetFacet((int)(value % (ulong)axis.Count)));
            }

            return new TraitCombination(seed, selected);
        }

        public static UniqueFateGenerator CreateLaunchDefault(string seasonSalt)
        {
            return new UniqueFateGenerator(seasonSalt, new[]
            {
                CreateAxis("origin", "来处", "celadon_wind", "river_dawn", "market_drum", "snow_lantern", "desert_bell", "bamboo_shadow", "harbor_mist", "palace_cloud"),
                CreateAxis("temper", "气质", "quiet_focus", "bright_nerve", "patient_spark", "playful_eye", "steady_breath", "bold_curve", "warm_echo", "clear_step"),
                CreateAxis("craft", "手艺", "ink_planner", "rope_keeper", "jade_listener", "map_reader", "drum_marker", "kite_tuner", "tea_observer", "bronze_scribe"),
                CreateAxis("omen", "征兆", "moon_return", "rain_pause", "star_turn", "tide_call", "crane_trace", "firefly_path", "willow_ring", "cloud_gap"),
                CreateAxis("companion", "相伴", "paper_tiger", "wooden_whistle", "silk_knot", "copper_charm", "seed_pouch", "painted_fan", "stone_token", "reed_flute")
            });
        }

        private static TraitAxis CreateAxis(string axisId, string displayName, params string[] facetIds)
        {
            List<TraitFacet> facets = new();
            foreach (string facetId in facetIds)
            {
                string title = facetId.Replace('_', ' ');
                facets.Add(new TraitFacet("facet_" + facetId, title, "仅用于命格叙事、私有彩蛋和图鉴收藏。"));
            }

            return new TraitAxis(axisId, displayName, facets);
        }
    }
}
