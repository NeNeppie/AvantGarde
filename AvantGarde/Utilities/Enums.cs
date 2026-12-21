using System;
using Lumina.Excel.Sheets;
using LuminaSupplemental.Excel.Model;

namespace AvantGarde.Utilities;

// [Flags]
public enum SourceType : byte
{
    Crafting = 0,   // Self explanatory.
    Exchange,       // Special Shop - non-gil-currencies, raids tokens, tomestones, etc.
    GilShop,        // Gil Shops (Gridania/Uldah/Limsa etc.)
    Desynth,        // e.g. rare fishing drops
    Loot,           // Guaranteed-loot coffers (e.g. savage gear, paladin arms)
    Drop,           // Direct drops in duties (e.g. dungeon gear, alliance raids, extreme weapons)
    Achievement,    // Items claimed from the achievement menu. Certificates would go under `Exchange`
    Venture,        // e.g. rare ARR gear exclusive to Ventures
    Coffer,         // RNG coffers consumed by hand (e.g. island sanctuary, keyboard minigame)
    Appraisal,      // RNG "lockbox" type containers only openable through npcs (e.g. eureka, bozja, deep dungeon)
    Treasure,       // RNG world drops (e.g. bunny fates, occult crescent)
    Marketboard,    // e.g. old Starlight Celebration set
    Mogstore,       // Items bought at the online store
    Quest,          // TBD. Might exclude due to their one-off nature
}

public enum SortingMode : byte
{
    InternalId = 0,
    PopularityDescending,
    PopularityAscending
}

public enum ItemSlot : byte
{
    Weapon,
    Head,
    Body,
    Hands,
    Legs,
    Feet,
    Ears,
    Neck,
    Wrists,
    RightRing,
    LeftRing
}

internal static class SortingModeEx
{
    public static string GetDescription(this SortingMode value)
    {
        return value switch
        {
            SortingMode.InternalId => "Internal ID",
            SortingMode.PopularityDescending => "Popularity (Descending)",
            SortingMode.PopularityAscending => "Popularity (Ascending)",
            _ => value.ToString()
        };
    }
}

internal static class ItemSlotEx
{
    public static bool IsMatchingSlot(this ItemSlot slot, Item item)
    {
        return slot switch
        {
            ItemSlot.Weapon => item.EquipSlotCategory.Value!.MainHand > 0,
            ItemSlot.Head => item.EquipSlotCategory.Value!.Head > 0,
            ItemSlot.Hands => item.EquipSlotCategory.Value!.Gloves > 0,
            ItemSlot.Body => item.EquipSlotCategory.Value!.Body > 0,
            ItemSlot.Legs => item.EquipSlotCategory.Value!.Legs > 0,
            ItemSlot.Feet => item.EquipSlotCategory.Value!.Feet > 0,
            ItemSlot.Ears => item.EquipSlotCategory.Value!.Ears > 0,
            ItemSlot.Neck => item.EquipSlotCategory.Value!.Neck > 0,
            ItemSlot.Wrists => item.EquipSlotCategory.Value!.Wrists > 0,
            ItemSlot.RightRing => item.EquipSlotCategory.Value!.FingerR > 0,
            ItemSlot.LeftRing => item.EquipSlotCategory.Value!.FingerL > 0,
            _ => false
        };
    }

    public static string GetDescription(this ItemSlot slot)
    {
        return slot switch
        {
            ItemSlot.RightRing => "Right Ring",
            ItemSlot.LeftRing => "Left Ring",
            _ => slot.ToString()
        };
    }
}

internal static class SupplementalEnumEx
{
    extension(FieldOpType enumVal)
    {
        public uint GetContentFinderConditionId()
        {
            return enumVal switch
            {
                FieldOpType.Pagos => 581,
                FieldOpType.Pyros => 598,
                FieldOpType.Hydatos => 639,
                FieldOpType.OccultTreasure or FieldOpType.OccultPot or FieldOpType.OccultGoldenCoffer => 1018,
                FieldOpType.OccultNorthHornTreasure or FieldOpType.OccultNorthHornPot or FieldOpType.OccultNorthHornGoldenCoffer => 1093,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    extension(ItemSupplementSource enumVal)
    {
        public bool IsFromDeepDungeon => enumVal
            is ItemSupplementSource.PalaceOfTheDead or ItemSupplementSource.HeavenOnHigh
            or ItemSupplementSource.EurekaOrthos or ItemSupplementSource.PilgrimsTraverse;

        public bool IsFromEureka => enumVal
            is ItemSupplementSource.Anemos or ItemSupplementSource.Pagos
            or ItemSupplementSource.Pyros or ItemSupplementSource.Hydatos;
    }
}
