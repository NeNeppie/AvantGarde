using System;
using Lumina.Excel.Sheets;
using LuminaSupplemental.Excel.Model;

namespace AvantGarde.Managers;

public abstract class ItemSource
{
    public SourceType SourceType { get; protected init; }
    public uint DisplayIcon { get; protected init; }

    public abstract string AsText();
    // public abstract void OnHover();
    public abstract void OnClick();
}

public class ItemSourceCrafting : ItemSource
{
    private readonly uint _recipeId;
    private readonly uint _recipeLevel;
    private readonly string _craftType;
    private readonly string? _recipeMasterBook;

    public ItemSourceCrafting(Recipe recipe)
    {
        SourceType = SourceType.Crafting;
        DisplayIcon = SourceIcons.SourceTypeIconCrafting;
        _recipeId = recipe.RowId;
        _recipeLevel = recipe.RecipeLevelTable.Value.ClassJobLevel;
        _craftType = recipe.CraftType.Value.Name.ExtractText();
        
        var secretRecipeBook = recipe.SecretRecipeBook.Value.Name.ExtractText();
        _recipeMasterBook = string.IsNullOrEmpty(secretRecipeBook) ? null : secretRecipeBook;
    }

    public override string AsText() =>
#if DEBUG
        $"Made via {_craftType}\n[{_recipeId}] {_recipeMasterBook ?? $"Recipe Lv. {_recipeLevel}"}";
#else
        $"Made via {_craftType}\n{_recipeMasterBook ?? $"Recipe Lv. {_recipeLevel}"}";
#endif

    public override void OnClick()
    {
        throw new NotImplementedException(); // Open crafting menu on recipe
    }
}

public class ItemSourceExchange : ItemSource
{
    private readonly uint _shopId;
    private readonly uint _cost;
    private readonly string _npcName;
    private readonly string _location;
    private readonly string _currencyName;

    public ItemSourceExchange(uint shopId, Item currency, uint cost, string npcName, string zoneName)
    {
        SourceType = SourceType.Exchange;
        DisplayIcon = currency.RowId switch
        {
            29 or 41629 or 52322 => SourceIcons.SourceTypeIconMGP,
            27 or 10307 or 26533 => SourceIcons.SourceTypeIconHunt,
            20 or 21 or 22 => SourceIcons.SourceTypeIconGrandCompany,
            _ => currency.Icon
        };

        _shopId = shopId;
        _cost = cost;
        _npcName = npcName;
        _location = zoneName;
        
        var str = currency.Plural.ExtractText();
        _currencyName = string.Concat(str[0].ToString().ToUpper(), str.AsSpan(1));
    }

    public override string AsText()
    {
#if DEBUG
        return $"Exchanged for: {_currencyName} x{_cost}\n[{_shopId}] {_location} - {_npcName}";
#else
        return $"Exchanged for: {_currencyName} x{_cost}\n{_location} - {_npcName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceGilShop : ItemSource
{
    private readonly uint _shopId;
    private readonly uint _cost;
    private readonly string _npcName;
    private readonly string _location;

    public ItemSourceGilShop(uint shopId, uint cost, string npcName, string zoneName)
    {
        SourceType = SourceType.GilShop;
        DisplayIcon = SourceIcons.SourceTypeIconGil;
        _shopId = shopId;
        _cost = cost;
        _npcName = npcName;
        _location = zoneName;
    }

    public override string AsText()
    {
#if DEBUG
        return $"Sold for {_cost}\xE049\n[{_shopId}] {_location} - {_npcName}";
#else
        return $"Sold for {_cost}\xE049\n{_location} - {_npcName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceDesynth : ItemSource
{
    private readonly uint _desynthSourceId;
    private readonly string _desynthSourceName;

    public ItemSourceDesynth(Item desynthSource)
    {
        SourceType = SourceType.Desynth;
        DisplayIcon = desynthSource.Icon;
        _desynthSourceId = desynthSource.RowId;
        _desynthSourceName = desynthSource.Name.ExtractText();
    }

    public override string AsText()
    {
#if DEBUG
        return $"Chance from Desynthesis:\n[{_desynthSourceId}] {_desynthSourceName}";
#else
        return $"Chance from Desynthesis:\n{_desynthSourceName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceLoot : ItemSource
{
    private readonly uint _cofferId;
    private readonly string _cofferName;

    // "Sub-source" to link coffers and currencies to duties? or displayed OnHover?
    public ItemSourceLoot(Item cofferItem)
    {
        SourceType = SourceType.Loot;
        DisplayIcon = cofferItem.Icon;
        _cofferId = cofferItem.RowId;
        _cofferName = cofferItem.Name.ExtractText();
    }

    public override string AsText()
    {
#if DEBUG
        return $"Obtained from:\n[{_cofferId}] {_cofferName}";
#else
        return $"Obtained from:\n{_cofferName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceDrop : ItemSource
{
    private readonly uint _contentId;
    private readonly string? _contentName = null;

    public ItemSourceDrop(ContentFinderCondition contentFinderCondition)
    {
        SourceType = SourceType.Drop;
        DisplayIcon = contentFinderCondition.ContentType.Value.Icon;
        _contentId = contentFinderCondition.RowId;

        var str = contentFinderCondition.Name.ExtractText();
        _contentName = string.Concat(str[0].ToString().ToUpper(), str.AsSpan(1));
    }

    public override string AsText()
    {
#if DEBUG
        return $"Drops from: [{_contentId}]\n{_contentName}";
#else
        return $"Drops from:\n{_contentName}";
#endif
    }

    public override void OnClick()
    {
        throw new NotImplementedException(); // Open duty finder tab?
    }
}

public class ItemSourceAchievement : ItemSource
{
    private readonly uint _achievementId;
    private readonly string _achievementName;
    private readonly string _achievementDesc; // Draw achievement description OnHover

    public ItemSourceAchievement(Achievement achievement)
    {
        SourceType = SourceType.Achievement;
        DisplayIcon = SourceIcons.SourceTypeIconAchievement;
        _achievementId = achievement.RowId;
        _achievementName = achievement.Name.ExtractText();
        _achievementDesc = achievement.Description.ExtractText();
    }

    public override string AsText()
    {
#if DEBUG
        return $"Achievement Reward:\n[{_achievementId}] \"{_achievementName}\"";
#else
        return $"Achievement Reward:\n\"{_achievementName}\"";
#endif
    }

    public override void OnClick()
    {
        throw new NotImplementedException(); // Open achievement tab?
    }
}

public class ItemSourceVenture : ItemSource
{
    private readonly uint _ventureType;
    private readonly string _ventureName;
    private readonly decimal _pct;

    public ItemSourceVenture(RetainerTaskRandom retainerTaskRandom, decimal probability)
    {
        SourceType = SourceType.Venture;
        DisplayIcon = SourceIcons.SourceTypeIconVenture;
        _ventureType = retainerTaskRandom.RowId;
        _ventureName = retainerTaskRandom.Name.ExtractText();
        _pct = probability;
    }

    // Drop chance should probably be exposed via a different method (OnHover?)
    public override string AsText()
    {
#if DEBUG
        return $"Possible reward from:\n[{_ventureType}] {_ventureName} Ventures ({_pct}%)";
#else
        return $"Possible reward from:\n{_ventureName} Ventures ({_pct}%)";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceCoffer : ItemSource
{
    private readonly uint _cofferId;
    private readonly string _cofferName;

    public ItemSourceCoffer(Item cofferItem)
    {
        SourceType = SourceType.Coffer;
        DisplayIcon = cofferItem.Icon;
        _cofferId = cofferItem.RowId;
        _cofferName = cofferItem.Name.ExtractText();
    }

    public override string AsText()
    {
#if DEBUG
        return $"Chance to obtain from:\n[{_cofferId}] {_cofferName}";
#else
        return $"Chance to obtain from:\n{_cofferName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceAppraisal : ItemSource
{
    private readonly uint _containerId;
    private readonly uint _contentId;
    private readonly string _containerName;
    private readonly string _contentName;

    public ItemSourceAppraisal(Item containerItem, ContentFinderCondition contentFinderCondition)
    {
        SourceType = SourceType.Appraisal;
        DisplayIcon = contentFinderCondition.ContentType.Value.Icon;
        _containerId = containerItem.RowId;
        _containerName = containerItem.Name.ExtractText();
        _contentId = contentFinderCondition.RowId;
        _contentName = contentFinderCondition.TerritoryType.Value.PlaceName.Value.Name.ExtractText();
    }

    public override string AsText()
    {
#if DEBUG
        return $"[{_containerId}] {_containerName}\nFound in: [{_contentId}] {_contentName}";
#else
        return $"{_containerName}\nFound in: {_contentName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceTreasure : ItemSource
{
    private readonly uint _contentId;
    private readonly decimal _pct; // Show on hover?
    private readonly string _chestTier;
    private readonly string _chestSourceName;
    private readonly string _contentName;

    public ItemSourceTreasure(FieldOpType fieldOpType, FieldOpCofferType chestTier, ContentFinderCondition contentFinderCondition, decimal probability)
    {
        SourceType = SourceType.Treasure;
        DisplayIcon = SourceIcons.SourceTypeIconTreasure;
        _chestTier = chestTier.ToString();
        _contentId = contentFinderCondition.RowId;
        _pct = probability;

        _chestSourceName = fieldOpType switch
        {
            FieldOpType.OccultTreasure or FieldOpType.OccultNorthHornTreasure => "treasure chests",
            FieldOpType.OccultPot or FieldOpType.OccultNorthHornPot => "Persistent Pots",
            _ => "Happy Bunnies"
        };

        var str = contentFinderCondition.Name.ExtractText();
        _contentName = string.Concat(str[0].ToString().ToUpper(), str.AsSpan(1));
    }

    public override string AsText()
    {
#if DEBUG
        return $"Possible reward from {_chestSourceName} - {_chestTier}\n[{_contentId}] {_contentName}";
#else
        return $"Possible reward from {_chestSourceName} - {_chestTier}\n{_contentName}";
#endif
    }

    public override void OnClick() { }
}

public class ItemSourceMarketboard : ItemSource
{
    public ItemSourceMarketboard()
    {
        SourceType = SourceType.Marketboard;
        DisplayIcon = SourceIcons.SourceTypeIconSearch;
    }

    public override string AsText()
    {
        return "Sold on the Marketboard";
    }

    public override void OnClick() { } // Can include data from Universalis in the future
}

public class ItemSourceMogstore : ItemSource
{
    private readonly uint _productId;

    public ItemSourceMogstore(uint productId)
    {
        SourceType = SourceType.Mogstore;
        DisplayIcon = SourceIcons.SourceTypeIconMogstore;
        _productId = productId;
    }

    public override string AsText()
    {
        return $"Bought on the\nFFXIV Online Store";
    }

    public override void OnClick()
    {
        throw new NotImplementedException(); // Include widget functionality to open link to store
    }
}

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

    // There's also like a singular item that can directly drop from overworld enemies :/
}

#pragma warning disable format
// TEMP: Not all icons are used here, and some sources might need icons that aren't here rn
internal class SourceIcons
{
    public const ushort SourceTypeIconGil           = 061758;
    public const ushort SourceTypeIconAchievement   = 061767;
    public const ushort SourceTypeIconDungeon       = 061801;
    public const ushort SourceTypeIconRaid          = 061802;
    public const ushort SourceTypeIconTrial         = 061804;
    public const ushort SourceTypeIconQuestionMark  = 061807;
    public const ushort SourceTypeIconTreasure      = 061808;
    public const ushort SourceTypeIconGrandCompany  = 061812;
    public const ushort SourceTypeIconGathering     = 061815;
    public const ushort SourceTypeIconCrafting      = 061816;
    public const ushort SourceTypeIconVenture       = 061818;
    public const ushort SourceTypeIconHunt          = 061819;
    public const ushort SourceTypeIconMGP           = 061820;
    public const ushort SourceTypeIconSpecial       = 061830;
    public const ushort SourceTypeIconFieldOps      = 061837;
    public const ushort SourceTypeIconQuest         = 061839;
    public const ushort SourceTypeIconExchange      = 061843;
    public const ushort SourceTypeIconSearch        = 061845;
    public const ushort SourceTypeIconMogstore      = 061849;
}
#pragma warning restore format
