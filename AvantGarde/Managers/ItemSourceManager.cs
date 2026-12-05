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

namespace AvantGarde.Managers;

public class ItemSourceManager : IDisposable
{
    private readonly ExcelSheet<Achievement> _sAchievement;
    private readonly ExcelSheet<ContentFinderCondition> _sContentFinder;
    private readonly ExcelSheet<ENpcBase> _sENpcBase;
    private readonly ExcelSheet<ENpcResident> _sENpcResident;
    private readonly ExcelSheet<Map> _sMap;
    private readonly ExcelSheet<RecipeLookup> _sRecipeLookup;
    private readonly ExcelSheet<TopicSelect> _sTopicSelect;

    private readonly SubrowExcelSheet<GilShopItem> _sGilShopItem;

    private readonly ImmutableHashSet<uint> _validGearIds = [];
    private readonly FrozenDictionary<uint, List<ItemSource>> _itemSources;

    private Dictionary<uint, Map> _eNpcLocations = [];
    private Dictionary<uint, ItemRelation> _itemEnpcRelation = [];
    private Dictionary<uint, Item> _desynthItems = [];
    private Dictionary<uint, Item> _cofferItems = [];

    public bool IsLoaded { get; private set; } = false;
    
    public ItemSourceManager()
    {
        _sAchievement = Service.DalamudDataManager.GetExcelSheet<Achievement>();
        _sContentFinder = Service.DalamudDataManager.GetExcelSheet<ContentFinderCondition>();
        _sENpcBase = Service.DalamudDataManager.GetExcelSheet<ENpcBase>();
        _sENpcResident = Service.DalamudDataManager.GetExcelSheet<ENpcResident>();
        _sMap = Service.DalamudDataManager.GetExcelSheet<Map>();
        _sRecipeLookup = Service.DalamudDataManager.GetExcelSheet<RecipeLookup>();
        _sTopicSelect = Service.DalamudDataManager.GetExcelSheet<TopicSelect>();

        _sGilShopItem = Service.DalamudDataManager.GetSubrowExcelSheet<GilShopItem>();

        if (Service.DataManager.Items.Count > 0)
        {
            _validGearIds = Service.DataManager.Items.Select(i => i.RowId).ToImmutableHashSet();
            ProcessENpcs();
            _itemSources = CompileSources(Service.DataManager.Items);
            Service.PluginLog.Debug($"Compiled sources for {_itemSources.Count} items.");
            
            IsLoaded = true;
        }
        else
        {
            Service.PluginLog.Warning("DataManager uninitialized, skipping item source lookups.");
            _itemSources = FrozenDictionary<uint, List<ItemSource>>.Empty;
        }
    }

    public void Dispose() { }

    public List<ItemSource> GetItemSources(uint itemId)
    {
        if (_itemSources.TryGetValue(itemId, out var sources))
            return sources;
        return [];
    }

    public FrozenDictionary<uint, List<ItemSource>> CompileSources(IEnumerable<Item> items)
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
            return FrozenDictionary<uint, List<ItemSource>>.Empty;
        }
        finally
        {
            stopwatch.Stop();
            Service.PluginLog.Debug($"CompileSources done in {stopwatch.Elapsed.TotalMilliseconds}ms");
        }
    }

    public static List<T> GetSupplementalSheet<T>(string resourceName) where T : ICsv, new() =>
        CsvLoader.LoadResource<T>(
            resourceName,
            false, out _, out _,
            Service.DalamudDataManager.GameData,
            Service.DalamudDataManager.GameData.Options.DefaultExcelLanguage
        );

    private FrozenDictionary<uint, List<ItemSource>> BuildSourceLookup(IEnumerable<Item> items)
    {
        ProcessItemSupplement();

        var achievementItems = _sAchievement.Where(row => row.Item.RowId != 0).ToDictionary(i => i.Item.RowId, i => i);

        var storeItems = GetSupplementalSheet<StoreItem>(CsvLoader.StoreItemResourceName)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => i.StoreId);

        var ventureItems = GetSupplementalSheet<RetainerVentureItem>(CsvLoader.RetainerVentureItemResourceName)
            .DistinctBy(i => i.ItemId)
            .Where(i => _validGearIds.Contains(i.ItemId) && i.Probability != null)
            .ToDictionary(i => i.ItemId, i => (Task: i.RetainerTaskRandom, Probability: (decimal)i.Probability!));
        
        var dutyChestDrops = GetSupplementalSheet<DungeonBossChest>(CsvLoader.DungeonBossChestResourceName)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => i.ContentFinderConditionId);

        var dungeonDropItems = GetSupplementalSheet<DungeonDrop>(CsvLoader.DungeonDropItemResourceName)
            .DistinctBy(i => i.ItemId)
            .ToDictionary(i => i.ItemId, i => i.ContentFinderConditionId);

        foreach (var i in dungeonDropItems)
            dutyChestDrops[i.Key] = i.Value;

        var pairs = new List<KeyValuePair<uint, List<ItemSource>>>();
        foreach (var item in items)
        {
            var itemId = item.RowId;
            var pair = new KeyValuePair<uint, List<ItemSource>>(itemId, []);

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

            // Special Shop source (Exchange)


            // Regular Shop source (Gil)
            if (_itemEnpcRelation.TryGetValue(itemId, out var relation))
            {
                pair.Value.Add(new ItemSourceShop(relation.GilShopId, item.PriceMid, relation.ResidentName, relation.Location));
            }

            // Desynthesis source
            if (_desynthItems.TryGetValue(itemId, out var desynthSourceItem))
            {
                pair.Value.Add(new ItemSourceDesynth(desynthSourceItem));
            }

            // Loot Coffer source (Coffer)
            if (_cofferItems.TryGetValue(itemId, out var cofferSourceItem))
            {
                pair.Value.Add(new ItemSourceCoffer(cofferSourceItem));   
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

            // Field Op Lockbox source


            // "Overworld" Treasure Chest source


            // Marketboard source
            if (item.ItemSearchCategory.RowId != 0)
            {
                pair.Value.Add(new ItemSourceMarketboard());
            }

            // Online Store source (Mogstore)
            if (storeItems.TryGetValue(itemId, out var storeId))
            {
                pair.Value.Add(new ItemSourceMogstore(storeId));
            }

            if (pair.Value.Count != 0)
                pairs.Add(pair);
        }

        return pairs.ToFrozenDictionary();
    }

    private void ProcessItemSupplement()
    {
        var itemSupplement = GetSupplementalSheet<ItemSupplement>(CsvLoader.ItemSupplementResourceName)
            .Where(i => _validGearIds.Contains(i.ItemId));

        foreach (var itemData in itemSupplement)
        {
            switch(itemData.ItemSupplementSource)
            {
                case ItemSupplementSource.Desynth:
                    _desynthItems[itemData.ItemId] = itemData.SourceItem.Value;
                    break;
                case ItemSupplementSource.Loot:
                    _cofferItems[itemData.ItemId] = itemData.SourceItem.Value;
                    break;
                // case ItemSupplementSource.Coffer: ! Used for RNG coffers ! 
            };
        }
    }

    private void ProcessENpcs()
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        var levels = Service.DalamudDataManager.GetExcelSheet<Level>().Where(level => level.Type == 8);
        foreach (var level in levels)
        {
            var enpc = level.Object.RowId;
            if (!_eNpcLocations.ContainsKey(enpc))
                _eNpcLocations[enpc] = level.Map.Value;
        }

        var levelsSupplemental = CsvLoader.LoadResource<ENpcPlace>(CsvLoader.ENpcPlaceResourceName, false, out _,  out _, Service.DalamudDataManager.GameData);
        foreach (var level in levelsSupplemental)
        {
            var enpc = level.ENpcResidentId;
            if (!_eNpcLocations.ContainsKey(enpc))
                _eNpcLocations[enpc] = _sMap.GetRow(level.MapId);
        }

        foreach (var npcBase in _sENpcBase)
        {
            var residentData = _sENpcResident.GetRow(npcBase.RowId);
            if (!_eNpcLocations.TryGetValue(npcBase.RowId, out var map))
                continue;

            foreach (var data in npcBase.ENpcData.Select(i => i.RowId))
            {
                if (data >> 16 == 0x0004) // GilShop
                    AddGilShopItems(data, residentData, map);

                else if (data >> 16 == 0x0032) // TopicSelect (Goes into more GilShops)
                {
                    var topic = _sTopicSelect.GetRow(data);
                    foreach (var topicShop in topic.Shop.Select(i => i.RowId))
                    {
                        if (topicShop >> 16 == 0x0004)
                            AddGilShopItems(topicShop, residentData, map);
                    }
                }
            }
        }

        stopwatch.Stop();
        Service.PluginLog.Debug($"Enpcs processed in {stopwatch.Elapsed.TotalMilliseconds}ms");
    }

    private void AddGilShopItems(uint shopId, ENpcResident resident, Map map)
    {
        var shopItems = _sGilShopItem.GetRow(shopId);
        var items = shopItems.Select(subrow => subrow.Item.RowId)
                             .Where(_validGearIds.Contains);

        foreach (var item in items)
            AddItemRelation(item, shopId, resident, map);
    }

    private void AddItemRelation(uint itemId, uint gilShopId, ENpcResident resident, Map map)
    {
        var residentName = resident.Singular.ExtractText();
        var mapName = map.PlaceName.Value.Name.ExtractText();

        if (!_itemEnpcRelation.ContainsKey(itemId))
            _itemEnpcRelation[itemId] = new ItemRelation(gilShopId, residentName, mapName);
    }

    private record ItemRelation(uint GilShopId, string ResidentName, string Location);
}
