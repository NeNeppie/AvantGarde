using System;
using System.Diagnostics;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;
using LuminaSupplemental.Excel.Model;

using AvantGarde.Utilities;

namespace AvantGarde.Managers;

public abstract class PlainItemSource(SourceType sourceType)
{
    public SourceType SourceType { get; protected init; } = sourceType;
    public uint Icon { get; protected init; }

    public abstract string GetInfo();
    public virtual string? GetTooltip() => null;
    public virtual void OnClick() { }
}

public class ItemSourceCrafting : PlainItemSource
{
    private readonly uint _recipeId;
    private readonly uint _recipeLevel;
    private readonly string _craftType;
    private readonly string? _recipeMasterBook;

    public ItemSourceCrafting(Recipe recipe) : base(SourceType.Crafting)
    {
        Icon = SourceIcons.SourceTypeIconCrafting;
        _recipeId = recipe.RowId;
        _recipeLevel = recipe.RecipeLevelTable.Value.ClassJobLevel;
        _craftType = recipe.CraftType.Value.Name.ExtractText();
        
        var secretRecipeBook = recipe.SecretRecipeBook.Value.Name.ExtractText();
        _recipeMasterBook = string.IsNullOrEmpty(secretRecipeBook) ? null : secretRecipeBook;
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Made via {_craftType}\n[{_recipeId}] {_recipeMasterBook ?? $"Recipe Lv. {_recipeLevel}"}";
#else
        return $"Made via {_craftType}\n{_recipeMasterBook ?? $"Recipe Lv. {_recipeLevel}"}";
#endif
    }

    public override string? GetTooltip() => "Click to open in crafting window";

    public override unsafe void OnClick()
    {
        var agentRecipeNote = AgentRecipeNote.Instance();
        if (agentRecipeNote->IsActivatable())
            agentRecipeNote->OpenRecipeByRecipeId(_recipeId);
    }
}

public class ItemSourceExchange : PlainItemSource
{
    private readonly uint _shopId;
    private readonly uint _cost;
    private readonly string _npcName;
    private readonly string _location;
    private readonly string _currencyName;

    public ItemSourceExchange(uint shopId, Item currency, uint cost, string npcName, string zoneName) : base(SourceType.Exchange)
    {
        Icon = currency.RowId switch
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

    public override string GetInfo()
    {
#if DEBUG
        return $"Exchanged for: {_currencyName} x{_cost}\n[{_shopId}] {_location} - {_npcName}";
#else
        return $"Exchanged for: {_currencyName} x{_cost}\n{_location} - {_npcName}";
#endif
    }

    // TODO: Item Vendor Location IPC
}

public class ItemSourceGilShop : PlainItemSource
{
    private readonly uint _shopId;
    private readonly uint _cost;
    private readonly string _npcName;
    private readonly string _location;

    public ItemSourceGilShop(uint shopId, uint cost, string npcName, string zoneName) : base(SourceType.GilShop)
    {
        Icon = SourceIcons.SourceTypeIconGil;
        _shopId = shopId;
        _cost = cost;
        _npcName = npcName;
        _location = zoneName;
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Sold for {_cost}\xE049\n[{_shopId}] {_location} - {_npcName}";
#else
        return $"Sold for {_cost}\xE049\n{_location} - {_npcName}";
#endif
    }

    // TODO: Item Vendor Location IPC
}

public class ItemSourceDesynth : PlainItemSource
{
    private readonly uint _desynthSourceId;
    private readonly string _desynthSourceName;

    public ItemSourceDesynth(Item desynthSource) : base(SourceType.Desynth)
    {
        Icon = desynthSource.Icon;
        _desynthSourceId = desynthSource.RowId;
        _desynthSourceName = desynthSource.Name.ExtractText();
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Chance from Desynthesis:\n[{_desynthSourceId}] {_desynthSourceName}";
#else
        return $"Chance from Desynthesis:\n{_desynthSourceName}";
#endif
    }

    public override string? GetTooltip() => null; // Probability?
}

public class ItemSourceLoot : PlainItemSource
{
    private readonly uint _cofferId;
    private readonly string _cofferName;

    // "Sub-source" to link coffers and currencies to duties? or displayed OnHover?
    public ItemSourceLoot(Item cofferItem) : base(SourceType.Loot)
    {
        Icon = cofferItem.Icon;
        _cofferId = cofferItem.RowId;
        _cofferName = cofferItem.Name.ExtractText();
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Obtained from:\n[{_cofferId}] {_cofferName}";
#else
        return $"Obtained from:\n{_cofferName}";
#endif
    }
}

public class ItemSourceDrop : PlainItemSource
{
    private readonly uint _contentId;
    private readonly string? _contentName = null;

    public ItemSourceDrop(ContentFinderCondition contentFinderCondition) : base(SourceType.Drop)
    {
        Icon = contentFinderCondition.ContentType.Value.Icon;
        _contentId = contentFinderCondition.RowId;

        var str = contentFinderCondition.Name.ExtractText();
        _contentName = string.Concat(str[0].ToString().ToUpper(), str.AsSpan(1));
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Drops from: [{_contentId}]\n{_contentName}";
#else
        return $"Drops from:\n{_contentName}";
#endif
    }

    public override string? GetTooltip() => "Click to open duty in Duty Finder";

    public override unsafe void OnClick()
    {
        var agentContentsFinder = AgentContentsFinder.Instance();
        if (agentContentsFinder->IsActivatable())
            agentContentsFinder->OpenRegularDuty(_contentId);
    }
}

public class ItemSourceAchievement : PlainItemSource
{
    private readonly uint _achievementId;
    private readonly string _achievementName;
    private readonly string _achievementDesc;

    public ItemSourceAchievement(Achievement achievement) : base(SourceType.Achievement)
    {
        Icon = SourceIcons.SourceTypeIconAchievement;
        _achievementId = achievement.RowId;
        _achievementName = achievement.Name.ExtractText();
        _achievementDesc = achievement.Description.ExtractText();
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Achievement Reward:\n[{_achievementId}] \"{_achievementName}\"";
#else
        return $"Achievement Reward:\n\"{_achievementName}\"";
#endif
    }

    public override string? GetTooltip() => $"{_achievementDesc}\nClick for more info...";

    public override unsafe void OnClick()
    {
        var agentAchievement = AgentAchievement.Instance();
        if (agentAchievement->IsActivatable())
            agentAchievement->OpenById(_achievementId);
    }
}

public class ItemSourceVenture : PlainItemSource
{
    private readonly uint _ventureType;
    private readonly string _ventureName;
    private readonly decimal _pct;

    public ItemSourceVenture(RetainerTaskRandom retainerTaskRandom, decimal probability) : base(SourceType.Venture)
    {
        Icon = SourceIcons.SourceTypeIconVenture;
        _ventureType = retainerTaskRandom.RowId;
        _ventureName = retainerTaskRandom.Name.ExtractText();
        _pct = probability;
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Possible reward from:\n[{_ventureType}] {_ventureName} Ventures";
#else
        return $"Possible reward from:\n{_ventureName} Ventures";
#endif
    }

    public override string? GetTooltip() => $"Probability: {_pct}%";
}

public class ItemSourceCoffer : PlainItemSource
{
    private readonly uint _cofferId;
    private readonly string _cofferName;

    public ItemSourceCoffer(Item cofferItem) : base(SourceType.Coffer)
    {
        Icon = cofferItem.Icon;
        _cofferId = cofferItem.RowId;
        _cofferName = cofferItem.Name.ExtractText();
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Chance to obtain from:\n[{_cofferId}] {_cofferName}";
#else
        return $"Chance to obtain from:\n{_cofferName}";
#endif
    }

    public override string? GetTooltip() => null; // Probability?
}

public class ItemSourceAppraisal : PlainItemSource
{
    private readonly uint _containerId;
    private readonly uint _contentId;
    private readonly string _containerName;
    private readonly string _contentName;

    public ItemSourceAppraisal(Item containerItem, ContentFinderCondition contentFinderCondition) : base(SourceType.Appraisal)
    {
        Icon = contentFinderCondition.ContentType.Value.Icon;
        _containerId = containerItem.RowId;
        _containerName = containerItem.Name.ExtractText();
        _contentId = contentFinderCondition.RowId;
        _contentName = contentFinderCondition.TerritoryType.Value.PlaceName.Value.Name.ExtractText();
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"[{_containerId}] {_containerName}\nFound in: [{_contentId}] {_contentName}";
#else
        return $"{_containerName}\nFound in: {_contentName}";
#endif
    }

    public override string? GetTooltip() => null; // Probability?
}

public class ItemSourceTreasure : PlainItemSource
{
    private readonly uint _contentId;
    private readonly decimal _pct;
    private readonly string _chestTier;
    private readonly string _chestSourceName;
    private readonly string _contentName;

    public ItemSourceTreasure(FieldOpType fieldOpType, FieldOpCofferType chestTier, ContentFinderCondition contentFinderCondition, decimal probability) : base(SourceType.Treasure)
    {
        Icon = SourceIcons.SourceTypeIconTreasure;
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

    public override string GetInfo()
    {
#if DEBUG
        return $"Possible reward from {_chestSourceName} - {_chestTier}\n[{_contentId}] {_contentName}";
#else
        return $"Possible reward from {_chestSourceName} - {_chestTier}\n{_contentName}";
#endif
    }

    public override string? GetTooltip() => $"Probability: {_pct}%";
}

public class ItemSourceMarketboard : PlainItemSource
{
    public ItemSourceMarketboard() : base(SourceType.Marketboard)
    {
        Icon = SourceIcons.SourceTypeIconSearch;
    }

    public override string GetInfo() => "Sold on the Marketboard";
}

public class ItemSourceMogstore : PlainItemSource, IHyperlinkHoverable
{
    public string Url { get; init; }

    public ItemSourceMogstore(uint productId) : base(SourceType.Mogstore)
    {
        Icon = SourceIcons.SourceTypeIconMogstore;
        Url = $"https://store.finalfantasyxiv.com/ffxivstore/en-us/product/{productId}";
    }

    public override string GetInfo() => "Bought on the\nFFXIV Online Store";

    public override string? GetTooltip() => "Click to open Online Store page";

    public override void OnClick() => Process.Start(new ProcessStartInfo { FileName = Url, UseShellExecute = true });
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
