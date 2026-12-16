using System.Collections.Generic;
using Lumina.Data.Files;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using LuminaSupplemental.Excel.Model;
using LuminaSupplemental.Excel.Services;

namespace AvantGarde.Utilities;

public static class LuminaUtils
{
    public static ExcelSheet<T> GetSheet<T>(Dalamud.Game.ClientLanguage? language = null) where T : struct, IExcelRow<T> => 
        Service.DalamudDataManager.GetExcelSheet<T>(language);
    public static SubrowExcelSheet<T> GetSubrowSheet<T>(Dalamud.Game.ClientLanguage? language = null) where T : struct, IExcelSubrow<T> =>
        Service.DalamudDataManager.GetSubrowExcelSheet<T>(language);

    public static List<T> GetSupplementalSheet<T>(string resourceName) where T : ICsv, new() =>
        CsvLoader.LoadResource<T>(
            resourceName,
            false, out _, out _,
            Service.DalamudDataManager.GameData,
            Service.DalamudDataManager.GameData.Options.DefaultExcelLanguage
        );

    public static RowRef<ContentFinderCondition> SupplementSourceToContentId(ItemSupplementSource itemSupplementSource)
    {
        var contentFinderConditionId = itemSupplementSource switch
        {
            ItemSupplementSource.PalaceOfTheDead => 174u,
            ItemSupplementSource.HeavenOnHigh => 540u,
            ItemSupplementSource.EurekaOrthos => 897u,
            ItemSupplementSource.PilgrimsTraverse => 1032u,
            ItemSupplementSource.Anemos => 283u,
            ItemSupplementSource.Pagos => 581u,
            ItemSupplementSource.Pyros => 598u,
            ItemSupplementSource.Hydatos => 639u,
            _ => 0u,
        };

        return new RowRef<ContentFinderCondition>(Service.DalamudDataManager.Excel, contentFinderConditionId);
    }

    public static LgbFile? GetLgbFile(string bgString)
    {
        if (string.IsNullOrEmpty(bgString))
            return null;

        var bg = bgString.Split("/level/", 2)[0];
        var lgbPath = $"bg/{bg}/level/planevent.lgb";
        return Service.DalamudDataManager.GetFile<LgbFile>(lgbPath);
    }
}
