using System;
using System.Diagnostics;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;
using LuminaSupplemental.Excel.Model;

using AvantGarde.Utilities;

namespace AvantGarde.Models;

public class ItemSourceCrafting : PlainItemSource
{
    private readonly uint _recipeId;
    private readonly uint _recipeLevel;
    private readonly string _craftType;
    private readonly string? _recipeMasterBook;

    public ItemSourceCrafting(Recipe recipe) : base(SourceType.Crafting)
    {
        Icon = SourceIcons.ContentIconCrafting;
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
            29 or 41629 or 52322 => SourceIcons.ContentIconMGP,
            27 or 10307 or 26533 => SourceIcons.ContentIconHunt,
            20 or 21 or 22 => SourceIcons.ContentIconGrandCompany,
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
}

public class ItemSourceGilShop : PlainItemSource
{
    private readonly uint _shopId;
    private readonly uint _cost;
    private readonly string _npcName;
    private readonly string _location;

    public ItemSourceGilShop(uint shopId, uint cost, string npcName, string zoneName) : base(SourceType.GilShop)
    {
        Icon = SourceIcons.ContentIconGil;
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
}

public class ItemSourceDesynth : PlainItemSource
{
    private readonly uint _desynthSourceId;
    private readonly string _desynthSourceName;
    private readonly decimal _pct;

    public ItemSourceDesynth(Item desynthSource, decimal probability) : base(SourceType.Desynth)
    {
        Icon = desynthSource.Icon;
        _desynthSourceId = desynthSource.RowId;
        _desynthSourceName = desynthSource.Name.ExtractText();
        _pct = probability;
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Chance from Desynthesis:\n[{_desynthSourceId}] {_desynthSourceName}";
#else
        return $"Chance from Desynthesis:\n{_desynthSourceName}";
#endif
    }

    public override string? GetTooltip() => $"Probability: {_pct}%";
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
    private readonly string _contentName;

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
        Icon = SourceIcons.ContentIconAchievement;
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
        Icon = SourceIcons.ContentIconVenture;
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
    private readonly decimal _pct;

    public ItemSourceCoffer(Item cofferItem, decimal probability) : base(SourceType.Coffer)
    {
        Icon = cofferItem.Icon;
        _cofferId = cofferItem.RowId;
        _cofferName = cofferItem.Name.ExtractText();
        _pct = probability;
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"Chance to obtain from:\n[{_cofferId}] {_cofferName}";
#else
        return $"Chance to obtain from:\n{_cofferName}";
#endif
    }

    public override string? GetTooltip() => $"Probability: {_pct}%";
}

public class ItemSourceAppraisal : PlainItemSource
{
    private readonly uint _containerId;
    private readonly uint _contentId;
    private readonly string _containerName;
    private readonly string _contentName;
    private readonly decimal _pct;

    public ItemSourceAppraisal(Item containerItem, ContentFinderCondition contentFinderCondition, decimal probability) : base(SourceType.Appraisal)
    {
        Icon = contentFinderCondition.ContentType.Value.Icon;
        _containerId = containerItem.RowId;
        _containerName = containerItem.Name.ExtractText();
        _contentId = contentFinderCondition.RowId;
        _contentName = contentFinderCondition.TerritoryType.Value.PlaceName.Value.Name.ExtractText();
        _pct = probability;
    }

    public override string GetInfo()
    {
#if DEBUG
        return $"[{_containerId}] {_containerName}\nFound in: [{_contentId}] {_contentName}";
#else
        return $"{_containerName}\nFound in: {_contentName}";
#endif
    }

    public override string? GetTooltip() => $"Probability: {_pct}%";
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
        Icon = SourceIcons.ContentIconTreasure;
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
        Icon = SourceIcons.ContentIconSearch;
    }

    public override string GetInfo() => "Sold on the Marketboard";
}

public class ItemSourceMogstore : PlainItemSource, IHyperlinkHoverable
{
    public string Url { get; init; }

    public ItemSourceMogstore(uint productId) : base(SourceType.Mogstore)
    {
        Icon = SourceIcons.ContentIconMogstore;
        Url = $"https://store.finalfantasyxiv.com/ffxivstore/en-us/product/{productId}";
    }

    public override string GetInfo() => "Bought on the\nFFXIV Online Store";

    public override string? GetTooltip() => "Click to open Online Store page";

    public override void OnClick() => Process.Start(new ProcessStartInfo { FileName = Url, UseShellExecute = true });
}
