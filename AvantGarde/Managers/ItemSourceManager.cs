using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using LuminaSupplemental.Excel.Model;
using LuminaSupplemental.Excel.Services;

using AvantGarde.Utilities;

namespace AvantGarde.Managers;

public class ItemSourceManager : IDisposable
{
    private readonly ExcelSheet<Achievement> _sAchievement;
    private readonly ExcelSheet<ContentFinderCondition> _sContentFinder;
    private readonly ExcelSheet<CustomTalk> _sCustomTalk;
    private readonly ExcelSheet<ENpcBase> _sENpcBase;
    private readonly ExcelSheet<ENpcResident> _sENpcResident;
    private readonly ExcelSheet<FateShop> _sFateShop;
    private readonly ExcelSheet<InclusionShop> _sInclusionShop;
    private readonly ExcelSheet<Item> _sItem;
    private readonly ExcelSheet<Map> _sMap;
    private readonly ExcelSheet<PreHandler> _sPreHandler;
    private readonly ExcelSheet<RecipeLookup> _sRecipeLookup;
    private readonly ExcelSheet<SpecialShop> _sSpecialShop;
    private readonly ExcelSheet<TopicSelect> _sTopicSelect;

    private readonly SubrowExcelSheet<GilShopItem> _sGilShopItem;

    private readonly ImmutableHashSet<uint> _validGearIds = [];
    private readonly FrozenDictionary<uint, List<PlainItemSource>> _itemSources;

    private readonly Dictionary<uint, RowRef<Map>> _eNpcLocations = [];
    private readonly Dictionary<uint, HashSet<ItemShopRelation>> _itemEnpcRelation = [];
    private readonly Dictionary<uint, RowRef<Item>> _desynthItems = [];
    private readonly Dictionary<uint, RowRef<Item>> _lootCofferItems = [];
    private readonly Dictionary<uint, RowRef<Item>> _rngCofferItems = [];
    private readonly Dictionary<uint, List<(RowRef<Item> Item, RowRef<ContentFinderCondition> Content)>> _appraisedItems = [];

    private static readonly Type[] _customTalkNestTypes = [typeof(GilShop), typeof(SpecialShop)];
    private static readonly int _customTalkNestHash = RowRef.CreateTypeHash(_customTalkNestTypes);

    private static readonly ImmutableHashSet<uint> _currencyBlacklist = ImmutableHashSet.Create(
            12994u, // Gold Chocobo Feather
            12995u  // Silver Chocobo Feather
        );

    private static readonly Dictionary<uint, uint> _inclusionShopCurrencies = new()
        {
            { 1, 28 },    // Poetics
            { 2, 33913 }, // Purple Crafter Scrip
            { 4, 33914 }, // Purple Gatherer Scrip
            { 6, 41784 }, // Orange Crafter Scrip
            { 7, 41785 }, // Orange Gatherer Scrip
        };

    private static readonly Dictionary<uint, uint> _tomestoneCurrencies = LuminaUtils.GetSheet<TomestonesItem>()
        .Where(row => row.Tomestones.RowId != 0)
        .ToDictionary(row => row.Tomestones.RowId, row => row.Item.RowId);

    public bool IsLoaded { get; private set; } = false;

    public ItemSourceManager()
    {
        _sAchievement = LuminaUtils.GetSheet<Achievement>();
        _sContentFinder = LuminaUtils.GetSheet<ContentFinderCondition>();
        _sCustomTalk = LuminaUtils.GetSheet<CustomTalk>();
        _sENpcBase = LuminaUtils.GetSheet<ENpcBase>();
        _sENpcResident = LuminaUtils.GetSheet<ENpcResident>();
        _sFateShop = LuminaUtils.GetSheet<FateShop>();
        _sInclusionShop = LuminaUtils.GetSheet<InclusionShop>();
        _sItem = LuminaUtils.GetSheet<Item>();
        _sMap = LuminaUtils.GetSheet<Map>();
        _sPreHandler = LuminaUtils.GetSheet<PreHandler>();
        _sRecipeLookup = LuminaUtils.GetSheet<RecipeLookup>();
        _sSpecialShop = LuminaUtils.GetSheet<SpecialShop>();
        _sTopicSelect = LuminaUtils.GetSheet<TopicSelect>();

        _sGilShopItem = LuminaUtils.GetSubrowSheet<GilShopItem>();

        if (Service.DataManager.Items.Count > 0)
        {
            _validGearIds = Service.DataManager.Items.Select(i => i.RowId).ToImmutableHashSet();

            ProcessENpcs();
            ProcessItemSupplement();

            _itemSources = CompileSources(Service.DataManager.Items);
            Service.PluginLog.Debug($"Compiled sources for {_itemSources.Count} items.");

            IsLoaded = true;
        }
        else
        {
            Service.PluginLog.Warning("DataManager uninitialized, skipping item source lookups.");
            _itemSources = FrozenDictionary<uint, List<PlainItemSource>>.Empty;
        }
    }

    public void Dispose() { }

    public List<PlainItemSource> GetItemSources(uint itemId)
    {
        if (_itemSources.TryGetValue(itemId, out var sources))
            return sources;
        return [];
    }

    public FrozenDictionary<uint, List<PlainItemSource>> CompileSources(IEnumerable<Item> items)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        try
        {
            return BuildSourceLookup(items);
        }
        catch (Exception e)
        {
            Service.PluginLog.Error($"Error compiling item sources: {e.Message}\n{e.StackTrace}");
            return FrozenDictionary<uint, List<PlainItemSource>>.Empty;
        }
        finally
        {
            stopwatch.Stop();
            Service.PluginLog.Debug($"CompileSources done in {stopwatch.Elapsed.TotalMilliseconds}ms");
        }
    }

    private FrozenDictionary<uint, List<PlainItemSource>> BuildSourceLookup(IEnumerable<Item> items)
    {
        var achievementItems = _sAchievement.Where(row => row.Item.RowId != 0).ToDictionary(i => i.Item.RowId, i => i);

        var storeItems = LuminaUtils.GetSupplementalSheet<StoreItem>(CsvLoader.StoreItemResourceName)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => i.StoreId);

        var ventureItems = LuminaUtils.GetSupplementalSheet<RetainerVentureItem>(CsvLoader.RetainerVentureItemResourceName)
            .DistinctBy(i => i.ItemId)
            .Where(i => _validGearIds.Contains(i.ItemId) && i.Probability != null)
            .ToDictionary(i => i.ItemId, i => (Task: i.RetainerTaskRandom, Probability: (decimal)i.Probability!));

        var dutyChestDrops = LuminaUtils.GetSupplementalSheet<DungeonBossChest>(CsvLoader.DungeonBossChestResourceName)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => i.ContentFinderConditionId);

        var dungeonDropItems = LuminaUtils.GetSupplementalSheet<DungeonDrop>(CsvLoader.DungeonDropItemResourceName)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => i.ContentFinderConditionId);

        var FieldOpChestItems = LuminaUtils.GetSupplementalSheet<FieldOpCoffer>(CsvLoader.FieldOpCofferResourceName)
            .Where(i => _validGearIds.Contains(i.ItemId) && i.Probability != null)
            .OrderByDescending(i => i.Probability)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => (i.Type, Tier: i.CofferType, Probability: (decimal)i.Probability!));

        foreach (var i in dungeonDropItems)
            dutyChestDrops[i.Key] = i.Value;

        var pairs = new List<KeyValuePair<uint, List<PlainItemSource>>>();
        foreach (var item in items)
        {
            var itemId = item.RowId;
            var pair = new KeyValuePair<uint, List<PlainItemSource>>(itemId, []);

            // Crafting source
            if (_sRecipeLookup.TryGetRow(itemId, out var row))
            {
                RowRef<Recipe>[] recipes = [
                    row.CRP, row.BSM, row.ARM, row.GSM,
                    row.LTW, row.WVR, row.ALC, row.CUL
                ];
                if (recipes.FirstOrDefault(row => row.RowId != 0) is { } recipe)
                {
                    pair.Value.Add(new ItemSourceCrafting(recipe.Value));
                }
            }

            // Online Store source (Mogstore)
            var hasMogstoreSource = false;
            if (storeItems.TryGetValue(itemId, out var storeId))
            {
                pair.Value.Add(new ItemSourceMogstore(storeId));
                hasMogstoreSource = true;
            }

            // Shop source (Exchange / GilShop)
            if (_itemEnpcRelation.TryGetValue(itemId, out var relations))
            {
                foreach (var relation in relations)
                {
                    if (relation.CurrencyId == 1)
                    {
                        pair.Value.Add(new ItemSourceGilShop(relation.ShopId, relation.CurrencyCost ?? item.PriceMid, relation.ResidentName, relation.Location));
                    }
                    else if (!hasMogstoreSource)
                    {
                        var currency = _sItem.GetRow(relation.CurrencyId);
                        pair.Value.Add(new ItemSourceExchange(relation.ShopId, currency, relation.CurrencyCost ?? 0, relation.ResidentName, relation.Location));
                    }
                }
            }

            // This is just to filter out unattainable sources of old seasonal event items
            if (hasMogstoreSource)
            {
                TryAddKeyValuePair(pair);
                continue;
            }

            // Desynthesis source
            if (_desynthItems.TryGetValue(itemId, out var desynthSourceItem))
            {
                pair.Value.Add(new ItemSourceDesynth(desynthSourceItem.Value));
            }

            // Loot Coffer source (Loot)
            if (_lootCofferItems.TryGetValue(itemId, out var lootCofferSourceItem))
            {
                pair.Value.Add(new ItemSourceLoot(lootCofferSourceItem.Value));
            }

            // Duty Drop source (Drop)
            if (dutyChestDrops.TryGetValue(itemId, out var contentFinderConditionId))
            {
                var contentFinderCondition = _sContentFinder.GetRow(contentFinderConditionId);
                pair.Value.Add(new ItemSourceDrop(contentFinderCondition));
            }

            // Achievement Reward source
            if (achievementItems.TryGetValue(itemId, out var achievement))
            {
                pair.Value.Add(new ItemSourceAchievement(achievement));
            }

            // Venture Loot source
            if (ventureItems.TryGetValue(itemId, out var ventureTuple))
            {
                pair.Value.Add(new ItemSourceVenture(ventureTuple.Task.Value, ventureTuple.Probability));
            }

            // RNG Coffer source (Coffer)
            if (_rngCofferItems.TryGetValue(itemId, out var rngCofferSourceItem))
            {
                pair.Value.Add(new ItemSourceCoffer(rngCofferSourceItem.Value));
            }

            // Appraised Field Op Containers source (Appraisal)
            if (_appraisedItems.TryGetValue(itemId, out var appraisedSources))
            {
                foreach (var tuple in appraisedSources)
                {
                    pair.Value.Add(new ItemSourceAppraisal(tuple.Item.Value, tuple.Content.Value));
                }
            }

            // "Overworld" Treasure Chest source
            if (FieldOpChestItems.TryGetValue(itemId, out var infoTuple))
            {
                var contentFinderCondition = _sContentFinder.GetRow(infoTuple.Type.GetContentFinderConditionId());
                pair.Value.Add(new ItemSourceTreasure(infoTuple.Type, infoTuple.Tier, contentFinderCondition, infoTuple.Probability));
            }

            // Marketboard source
            if (item.ItemSearchCategory.RowId != 0)
            {
                pair.Value.Add(new ItemSourceMarketboard());
            }

            TryAddKeyValuePair(pair);
        }

        return pairs.ToFrozenDictionary();

        void TryAddKeyValuePair(KeyValuePair<uint, List<PlainItemSource>> pair)
        {
            if (pair.Value.Count != 0)
                pairs.Add(pair);
        }
    }

    private void ProcessItemSupplement()
    {
        var itemSupplement = LuminaUtils.GetSupplementalSheet<ItemSupplement>(CsvLoader.ItemSupplementResourceName)
            .Where(i => _validGearIds.Contains(i.ItemId));

        foreach (var itemData in itemSupplement)
        {
            var source = itemData.ItemSupplementSource;

            switch (source)
            {
                case ItemSupplementSource.Desynth:
                    _desynthItems[itemData.ItemId] = itemData.SourceItem;
                    break;

                case ItemSupplementSource.Loot:
                    _lootCofferItems[itemData.ItemId] = itemData.SourceItem;
                    break;

                case ItemSupplementSource.Coffer:
                    _rngCofferItems[itemData.ItemId] = itemData.SourceItem;
                    break;

                case ItemSupplementSource.Bozja:
                    if (itemData.SourceItem.RowId == 31357)
                    {
                        var contentRowRef = new RowRef<ContentFinderCondition>(Service.DalamudDataManager.Excel, 735);
                        AddAppraisedItem(itemData.ItemId, itemData.SourceItem, contentRowRef);
                    }
                    else if (itemData.SourceItem.RowId == 33797)
                    {
                        var contentRowRef = new RowRef<ContentFinderCondition>(Service.DalamudDataManager.Excel, 778);
                        AddAppraisedItem(itemData.ItemId, itemData.SourceItem, contentRowRef);
                    }
                    break;
            };

            if (source.IsFromDeepDungeon || source.IsFromEureka)
            {
                AddAppraisedItem(itemData.ItemId, itemData.SourceItem, LuminaUtils.SupplementSourceToContentId(itemData.ItemSupplementSource));
                continue;
            }
        }
    }

    private void AddAppraisedItem(uint itemId, RowRef<Item> sourceItem, RowRef<ContentFinderCondition> content)
    {
        if (_appraisedItems.TryGetValue(itemId, out var value))
        {
            value.Add((sourceItem, content));
            return;
        }
        _appraisedItems[itemId] = [(sourceItem, content)];
    }

    private void ProcessENpcs()
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        var territories = LuminaUtils.GetSheet<TerritoryType>().Where(territory => territory.ExclusiveType is 0 or 3);
        var levels = LuminaUtils.GetSheet<Level>().Where(level => level.Type == 8);
        var eNpcPlace = LuminaUtils.GetSupplementalSheet<ENpcPlace>(CsvLoader.ENpcPlaceResourceName);
        var eNpcShop = LuminaUtils.GetSupplementalSheet<ENpcShop>(CsvLoader.ENpcShopResourceName);

        foreach (var level in levels)
        {
            var enpc = level.Object.RowId;
            _eNpcLocations.TryAdd(enpc, level.Map);
        }

        foreach (var level in eNpcPlace)
        {
            var enpc = level.ENpcResidentId;
            _eNpcLocations.TryAdd(enpc, level.Map);
        }

        // https://github.com/electr0sheep/ItemVendorLocation/blob/main/ItemVendorLocation/ItemLookup.cs#L517
        foreach (var row in territories)
        {
            if (row.Bg.IsEmpty)
                continue;

            var lgbFile = LuminaUtils.GetLgbFile(row.Bg.ExtractText());
            if (lgbFile is null)
                continue;

            foreach (var layer in lgbFile.Layers)
            {
                foreach (var instanceObject in layer.InstanceObjects)
                {
                    if (instanceObject.AssetType != Lumina.Data.Parsing.Layer.LayerEntryType.EventNPC)
                        continue;

                    var enpc = (Lumina.Data.Parsing.Layer.LayerCommon.ENPCInstanceObject)instanceObject.Object;
                    var enpcId = enpc.ParentData.ParentData.BaseId;

                    if (enpcId == 0)
                        continue;
                    
                    _eNpcLocations.TryAdd(enpcId, row.Map);
                }
            }
        }

        Service.PluginLog.Debug($"Enpc location data processed in {stopwatch.Elapsed.TotalMilliseconds}ms");

        foreach (var npcBase in _sENpcBase)
        {
            var residentData = _sENpcResident.GetRow(npcBase.RowId);
            if (!_eNpcLocations.TryGetValue(npcBase.RowId, out var map))
                continue;
                
            if (_sFateShop.TryGetRow(npcBase.RowId, out var fateShop))
            {
                foreach (var specialShop in fateShop.SpecialShop)
                {
                    if (specialShop.RowId != 0)
                        AddSpecialShopItems(specialShop.Value, residentData, map);
                }
            }

            foreach (var data in npcBase.ENpcData)
            {
                ResolveShopType(data, residentData, map);
            }

            // Some npcs have shops that seemingly don't show up anywhere
            ResolveUnknownVendors(npcBase.RowId, residentData, map);
        }

        foreach (var npcExtra in eNpcShop)
        {
            var residentData = _sENpcResident.GetRow(npcExtra.ENpcResidentId);
            if (!_eNpcLocations.TryGetValue(npcExtra.ENpcResidentId, out var map))
                continue;

            #pragma warning disable CA1857 // A constant is expected for the parameter
            // Coincidentally CustomTalk's possible shop types are the same as this Supplemental sheet
            var rowRef = RowRef.GetFirstValidRowOrUntyped(Service.DalamudDataManager.Excel, npcExtra.ShopId, _customTalkNestTypes, _customTalkNestHash);
            ResolveShopType(rowRef, residentData, map);
            #pragma warning restore CA1857 // A constant is expected for the parameter
        }

        stopwatch.Stop();
        Service.PluginLog.Debug($"Enpcs processed in {stopwatch.Elapsed.TotalMilliseconds}ms");
    }

    private void ResolveUnknownVendors(uint enpcId, ENpcResident residentData, RowRef<Map> map)
    {
        switch (enpcId)
        {
            case 1018655: // Disreputable Priest (Makai vendor)
                AddSpecialShopItems(1770537, residentData, map); // DoW II (Gunbreaker and Reaper)
                break;
            case 1043463: // Horrendous Hoarder (Island Sanctuary vendor)
                AddSpecialShopItems(1770659, residentData, map); // Seafarer's Cowries Gear Exchange
                break;
            case 1026496: // Eureka Pyros Expedition Artisan
                AddSpecialShopItems(1769928, residentData, map); // Elemental Armor
                break;
            case 1027123: // Eurkea Hydatos Expedition Artisan
                AddSpecialShopItems(1769934, residentData, map); // Elemental Armor +1
                AddSpecialShopItems(1769935, residentData, map); // Elemental Armor +2
                break;
        }
    }

    private void ResolveShopType(RowRef rowRef, ENpcResident residentData, RowRef<Map> map)
    {
        if (rowRef.Is<GilShop>())
            AddGilShopItems(rowRef.RowId, residentData, map);

        if (rowRef.Is<SpecialShop>())
            AddSpecialShopItems(rowRef.RowId, residentData, map);

        if (rowRef.Is<GCShop>())
            AddGrandCompanyShopItems(rowRef.RowId, residentData, map);

        if (rowRef.Is<TopicSelect>())
        {
            var topic = _sTopicSelect.GetRow(rowRef.RowId);
            foreach (var topicShop in topic.Shop)
            {
                ResolveShopType(topicShop, residentData, map);
            }
        }
        if (rowRef.Is<PreHandler>())
        {
            var preHandler = _sPreHandler.GetRow(rowRef.RowId);
            ResolveShopType(preHandler.Target, residentData, map);
        }
        if (rowRef.Is<InclusionShop>())
        {
            var inclusionShop = _sInclusionShop.GetRow(rowRef.RowId);
            foreach (var category in inclusionShop.Category)
            {
                var series = category.Value.InclusionShopSeries.Value;
                var specialShops = series.Select(subrow => subrow.SpecialShop);

                foreach (var specialShop in specialShops)
                {
                    AddSpecialShopItems(specialShop.Value, residentData, map);
                }
            }
        }
        if (rowRef.Is<CustomTalk>())
        {
            var customTalk = _sCustomTalk.GetRow(rowRef.RowId);
            var scriptArgs = customTalk.Script.Select(script => script.ScriptArg);

            if (customTalk.SpecialLinks.RowId != 0 && customTalk.SpecialLinks.TryGetValueSubrow<CustomTalkNestHandlers>(out var customTalkNest))
            {
                foreach (var subrow in customTalkNest)
                {
                    ResolveShopType(subrow.NestHandler, residentData, map);
                }
            }

            foreach (var arg in scriptArgs)
            {
                #pragma warning disable CA1857 // A constant is expected for the parameter
                var argRowRef = RowRef.GetFirstValidRowOrUntyped(Service.DalamudDataManager.Excel, arg, _customTalkNestTypes, _customTalkNestHash);
                ResolveShopType(argRowRef, residentData, map);
                #pragma warning restore CA1857 // A constant is expected for the parameter
            }
        }
    }

    private void AddGilShopItems(uint shopId, ENpcResident resident, RowRef<Map> map)
    {
        var shopItems = _sGilShopItem.GetRow(shopId);
        var items = shopItems.Select(subrow => subrow.Item.RowId)
                             .Where(_validGearIds.Contains);

        // Storing the gil cost is unnecessary since I can easily get that later
        foreach (var item in items)
            AddItemRelation(item, shopId, resident, map, 1);
    }

    private void AddSpecialShopItems(SpecialShop specialShop, ENpcResident resident, RowRef<Map> map)
    {
        foreach (var item in specialShop.Item)
        {
            uint currencyItemId = 0;
            uint currencyCost = 1;

            // I want just the last item as it's usually the actual currency
            foreach (var costItem in item.ItemCosts.Reverse())
            {
                var currencyId = costItem.ItemCost.RowId;
                if (currencyId == 0 || _currencyBlacklist.Contains(currencyId))
                    continue;

                currencyItemId = currencyId is >= 10 or 0
                    ? currencyId
                    : specialShop.UseCurrencyType switch
                    {
                        16 => _inclusionShopCurrencies[currencyId],
                        8 => 1u, // Technically Gil but it's free
                        4 => _tomestoneCurrencies[currencyId],
                        2 => 0u, // Old, unobtainable gear augmentation
                        _ => currencyId
                    };
                currencyCost = costItem.CurrencyCost;
                break;
            }

            if (currencyItemId == 0)
                continue;

            foreach (var receiveItem in item.ReceiveItems.Where(item => _validGearIds.Contains(item.Item.RowId)))
            {
                AddItemRelation(receiveItem.Item.RowId, specialShop.RowId, resident, map, currencyItemId, currencyCost);
            }
        }
    }

    private void AddSpecialShopItems(uint shopId, ENpcResident resident, RowRef<Map> map)
    {
        var specialShop = _sSpecialShop.GetRow(shopId);
        AddSpecialShopItems(specialShop, resident, map);
    }

    private void AddGrandCompanyShopItems(uint shopid, ENpcResident resident, RowRef<Map> map)
    {
        // Function is called exactly 3 times, so no need to cache the sheets
        var grandCompanyId = LuminaUtils.GetSheet<GCShop>().GetRow(shopid).GrandCompany.RowId;
        var categories = LuminaUtils.GetSheet<GCScripShopCategory>().Where(row => row.GrandCompany.RowId == grandCompanyId && grandCompanyId != 0);
        var sealId = grandCompanyId + 19;
        
        foreach (var category in categories)
        {
            var subrows = LuminaUtils.GetSubrowSheet<GCScripShopItem>().GetRow(category.RowId);
            foreach (var subrow in subrows)
                AddItemRelation(subrow.Item.RowId, shopid, resident, map, sealId, subrow.CostGCSeals);
        }
    }
    
    private void AddItemRelation(uint itemId, uint shopId, ENpcResident resident, RowRef<Map> map, uint currencyId, uint? currencyCost = null)
    {
        if (itemId == 0 || shopId == 0)
            return;

        var residentName = resident.Singular.ExtractText();
        var mapName = map.Value.PlaceName.Value.Name.ExtractText();

        if (!_itemEnpcRelation.ContainsKey(itemId))
            _itemEnpcRelation[itemId] = new HashSet<ItemShopRelation>(ItemShopRelationComparer);

        _itemEnpcRelation[itemId].Add(new ItemShopRelation(shopId, residentName, mapName, currencyId, currencyCost));
    }

    private record ItemShopRelation(uint ShopId, string ResidentName, string Location, uint CurrencyId, uint? CurrencyCost);

    private static readonly EqualityComparer<ItemShopRelation> ItemShopRelationComparer = EqualityComparer<ItemShopRelation>.Create(
        (x, y) => x!.CurrencyId == y!.CurrencyId,
        x => x.CurrencyId.GetHashCode()
    );
}
