using GuchaoSportsChronicle.Rules;
using UnityEngine;

namespace GuchaoSportsChronicle.Core
{
    /// <summary>
    /// 角色命格配置。命格负责叙事、外观和趣味触发，不直接增加竞技数值。
    /// </summary>
    [CreateAssetMenu(menuName = "Guchao/Core/Player Fate Profile", fileName = "PlayerFateProfile")]
    public sealed class PlayerFateProfile : ScriptableObject
    {
        [SerializeField] private string profileId = "fate_scholar_rookie";
        [SerializeField] private string displayName = "寒窗新秀";
        [SerializeField] private SportKind favoredSport = SportKind.Basketball;
        [SerializeField, TextArea(2, 5)] private string flavorText = "袖中藏风，初入球场。";
        [SerializeField] private string cosmeticSetId = "cosmetic_scholar_basic";

        public string ProfileId => profileId;
        public string DisplayName => displayName;
        public SportKind FavoredSport => favoredSport;
        public string FlavorText => flavorText;
        public string CosmeticSetId => cosmeticSetId;
    }
}
