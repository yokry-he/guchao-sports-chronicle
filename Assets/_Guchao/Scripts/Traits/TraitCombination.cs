using System.Collections.Generic;
using System.Linq;

namespace GuchaoSportsChronicle.Traits
{
    /// <summary>
    /// 单个账号的命格组合快照。Signature 可用于收藏、展示和私有彩蛋条件，不得写入竞技结算。
    /// </summary>
    public sealed class TraitCombination
    {
        private readonly IReadOnlyList<TraitFacet> facets;

        public TraitCombination(FateSeed seed, IReadOnlyList<TraitFacet> facets)
        {
            Seed = seed;
            this.facets = facets ?? new List<TraitFacet>();
            Signature = string.Join("+", this.facets.Select(facet => facet.FacetId));
        }

        public FateSeed Seed { get; }
        public string Signature { get; }
        public bool AffectsCompetitiveStats => false;
        public string PrimaryFacetId => facets.Count > 0 ? facets[0].FacetId : string.Empty;

        public bool HasFacet(string facetId)
        {
            if (string.IsNullOrWhiteSpace(facetId))
            {
                return true;
            }

            return facets.Any(facet => facet.FacetId == facetId);
        }
    }
}
