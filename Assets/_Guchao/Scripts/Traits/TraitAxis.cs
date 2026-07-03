using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Traits
{
    /// <summary>
    /// 命格维度中的单个可选片段。它只能描述叙事、外观和探索偏好，不携带竞技数值。
    /// </summary>
    public readonly struct TraitFacet
    {
        public TraitFacet(string facetId, string displayName, string flavorText)
        {
            FacetId = facetId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            FlavorText = flavorText ?? string.Empty;
        }

        public string FacetId { get; }
        public string DisplayName { get; }
        public string FlavorText { get; }
        public bool AffectsCompetitiveStats => false;
    }

    /// <summary>
    /// 命格生成维度。每个维度提供若干片段，组合后形成账号唯一但非竞技的个人命格。
    /// </summary>
    public sealed class TraitAxis
    {
        private readonly List<TraitFacet> facets;

        public TraitAxis(string axisId, string displayName, IEnumerable<TraitFacet> facets)
        {
            AxisId = axisId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            this.facets = new List<TraitFacet>();

            if (facets == null)
            {
                return;
            }

            foreach (TraitFacet facet in facets)
            {
                if (!string.IsNullOrWhiteSpace(facet.FacetId))
                {
                    this.facets.Add(facet);
                }
            }
        }

        public string AxisId { get; }
        public string DisplayName { get; }
        public int Count => facets.Count;

        public TraitFacet GetFacet(int index)
        {
            if (facets.Count == 0)
            {
                throw new InvalidOperationException("Trait axis must contain at least one facet.");
            }

            int safeIndex = Math.Abs(index % facets.Count);
            return facets[safeIndex];
        }
    }
}
