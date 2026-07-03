using System.Collections.Generic;
using System.Linq;

namespace GuchaoSportsChronicle.Traits
{
    /// <summary>
    /// 技能触发模式。主动/被动只影响提示时机，不代表任何竞技强度。
    /// </summary>
    public enum SkillActivationMode
    {
        Passive = 0,
        Active = 1
    }

    /// <summary>
    /// 合规技能标签。只有 CompetitiveStat 被视为硬禁止，其他标签都只能服务表现、叙事、探索或收藏。
    /// </summary>
    public enum SkillFairnessTag
    {
        Narrative = 0,
        Presentation = 1,
        ExplorationHint = 2,
        Collection = 3,
        Cosmetic = 4,
        CompetitiveStat = 99
    }

    /// <summary>
    /// 个人专属技能定义。该系统不提供命中、速度、体力、碰撞、AI 或判罚窗口等任何数值加成。
    /// </summary>
    public sealed class PersonalSkillDefinition
    {
        private readonly IReadOnlyList<SkillFairnessTag> fairnessTags;

        public PersonalSkillDefinition(string skillId, string displayName, SkillActivationMode activationMode, IEnumerable<SkillFairnessTag> fairnessTags)
        {
            SkillId = skillId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            ActivationMode = activationMode;
            this.fairnessTags = fairnessTags?.ToArray() ?? new[] { SkillFairnessTag.Narrative };
        }

        public string SkillId { get; }
        public string DisplayName { get; }
        public SkillActivationMode ActivationMode { get; }
        public bool IsCompetitiveSafe => !fairnessTags.Contains(SkillFairnessTag.CompetitiveStat);
        public bool AffectsCompetitiveStats => !IsCompetitiveSafe;
        public bool CanBeUsedInMatchPresentation => IsCompetitiveSafe && fairnessTags.Any(tag => tag != SkillFairnessTag.Collection);

        public static PersonalSkillDefinition CreateNarrativeSkill(
            string skillId,
            string displayName,
            SkillActivationMode activationMode,
            IEnumerable<SkillFairnessTag> fairnessTags)
        {
            return new PersonalSkillDefinition(skillId, displayName, activationMode, fairnessTags);
        }
    }
}
