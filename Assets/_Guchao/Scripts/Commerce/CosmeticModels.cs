using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Commerce
{
    public enum CosmeticEquipSlot
    {
        Outfit = 0,
        HeadAccessory = 1,
        BackAccessory = 2,
        TrailEffect = 3,
        CelebrationEffect = 4,
        Nameplate = 5
    }

    public enum CosmeticRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Seasonal = 3
    }

    /// <summary>
    /// 外观商品定义。AssetKey 指向展示资源，任何外观都不能写入速度、体力、命中、AI 或判罚参数。
    /// </summary>
    public readonly struct CosmeticItemDefinition
    {
        public CosmeticItemDefinition(
            string itemId,
            string displayName,
            CosmeticEquipSlot slot,
            CosmeticRarity rarity,
            string narrativeDescription,
            string assetKey)
        {
            ItemId = itemId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Slot = slot;
            Rarity = rarity;
            NarrativeDescription = narrativeDescription ?? string.Empty;
            AssetKey = assetKey ?? string.Empty;
        }

        public string ItemId { get; }
        public string DisplayName { get; }
        public CosmeticEquipSlot Slot { get; }
        public CosmeticRarity Rarity { get; }
        public string NarrativeDescription { get; }
        public string AssetKey { get; }
        public bool AffectsCompetitiveStats => false;
        public bool IsValid => !string.IsNullOrWhiteSpace(ItemId) && !string.IsNullOrWhiteSpace(AssetKey);
    }

    /// <summary>
    /// 账号外观穿戴方案。按槽位保存展示资源，供角色外观、配饰和特效层读取。
    /// </summary>
    public sealed class CosmeticLoadout
    {
        private readonly Dictionary<CosmeticEquipSlot, CosmeticItemDefinition> equippedBySlot = new();

        public CosmeticLoadout(string accountId)
        {
            AccountId = accountId ?? string.Empty;
        }

        public string AccountId { get; }
        public bool AffectsCompetitiveStats => false;
        public IReadOnlyCollection<CosmeticItemDefinition> EquippedItems => equippedBySlot.Values;

        public bool TryEquip(CosmeticItemDefinition item)
        {
            if (!item.IsValid || item.AffectsCompetitiveStats)
            {
                return false;
            }

            equippedBySlot[item.Slot] = item;
            return true;
        }

        public CosmeticItemDefinition GetEquipped(CosmeticEquipSlot slot)
        {
            if (!equippedBySlot.TryGetValue(slot, out CosmeticItemDefinition item))
            {
                return default;
            }

            return item;
        }
    }
}
