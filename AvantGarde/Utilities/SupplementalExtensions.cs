using System;
using LuminaSupplemental.Excel.Model;

namespace AvantGarde.Utilities;

internal static class SupplementalExtensions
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

    extension (ItemSupplementSource enumVal)
    {
        public bool IsFromDeepDungeon => enumVal 
            is ItemSupplementSource.PalaceOfTheDead or ItemSupplementSource.HeavenOnHigh 
            or ItemSupplementSource.EurekaOrthos or ItemSupplementSource.PilgrimsTraverse;

        public bool IsFromEureka => enumVal
            is ItemSupplementSource.Anemos or ItemSupplementSource.Pagos
            or ItemSupplementSource.Pyros or ItemSupplementSource.Hydatos;
    }
}
