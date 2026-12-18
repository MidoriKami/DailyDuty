using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;
using InstanceContent = Lumina.Excel.Sheets.InstanceContent;

namespace DailyDuty.Utilities;

public class WondrousTailsResolver {

    private readonly ConcurrentDictionary<uint, List<ContentFinderCondition>> dutyCache = new();

    public async Task InitializeCache()
        => await Task.WhenAll(IDataManager.Get()
               .GetExcelSheet<WeeklyBingoMultipleOrder>()
               .Select(row => Task.Run(() => {
                   dutyCache.TryAdd(row.RowId, [.. GetDutiesForOrderData(row.RowId)]);
               })));

    public bool IsTailsTask(ContentFinderCondition contentFinderCondition) =>
        AnyTailsDutyMatches(cfc => cfc.RowId == contentFinderCondition.RowId);

    public bool IsTailsTerritory(TerritoryType territoryType) =>
        AnyTailsDutyMatches(cfc => cfc.TerritoryType.RowId == territoryType.RowId);

    public unsafe PlayerState.WeeklyBingoTaskStatus? GetDutyStatus(ContentFinderCondition cfc) {
        if (GetTailsTaskIndex(cfc) is { } taskIndex) {
            return PlayerState.Instance()->GetWeeklyBingoTaskStatus(taskIndex);
        }

        return null;
    }

    public unsafe PlayerState.WeeklyBingoTaskStatus? GetTerritoryStatus(TerritoryType territoryType) {
        if (GetTailsTaskIndex(territoryType) is { } taskIndex) {
            return PlayerState.Instance()->GetWeeklyBingoTaskStatus(taskIndex);
        }

        return null;
    }

    private unsafe int? GetTailsTaskIndex(ContentFinderCondition cfc) {
        foreach (var index in Enumerable.Range(0, 16)) {
            var orderDataId = PlayerState.Instance()->WeeklyBingoOrderData[index];
            if (dutyCache.TryGetValue(orderDataId, out var duties)) {
                if (duties.Any(duty => duty.RowId == cfc.RowId)) {
                    return index;
                }
            }
        }

        return null;
    }

    private unsafe int? GetTailsTaskIndex(TerritoryType territoryType) {
        foreach (var index in Enumerable.Range(0, 16)) {
            var orderDataId = PlayerState.Instance()->WeeklyBingoOrderData[index];
            if (dutyCache.TryGetValue(orderDataId, out var duties)) {
                if (duties.Any(duty => duty.TerritoryType.RowId == territoryType.RowId)) {
                    return index;
                }
            }
        }

        return null;
    }

    private unsafe bool AnyTailsDutyMatches(Func<ContentFinderCondition, bool> predicate) {
        foreach (var index in Enumerable.Range(0, 16)) {
            var tailsTaskId = PlayerState.Instance()->WeeklyBingoOrderData[index];
            if (dutyCache.TryGetValue(tailsTaskId, out var dutyList) && dutyList.Any(predicate)) {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<ContentFinderCondition> GetDutiesForOrderData(uint orderId) {
        var orderData = IDataManager.Get()
            .GetExcelSheet<WeeklyBingoOrderData>()
            .GetRow(orderId);

        switch (orderData.Type) {
            // Data is InstanceContent directly
            case 0:
                return [orderData.Data.GetValueOrDefault<InstanceContent>()?.ContentFinderCondition.ValueNullable ?? throw new Exception("Tried to parse non-instance content data.")];

            // Data is specific duty level
            case 1:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc.ContentType.RowId is 2)                        // Dungeons type
                    .Where(cfc => cfc.ClassJobLevelRequired == orderData.Data.RowId); // Matches duty level specifically

            // Dungeons by Range
            case 2:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc.ContentType.RowId is 2)                        // Dungeons type
                    .Where(cfc => cfc.ClassJobLevelRequired >= orderData.Unknown2)   // Above minimum level
                    .Where(cfc => cfc.ClassJobLevelRequired <= orderData.Data.RowId); // Below maximum level

            // Data is InstanceContentType
            case 3:
                return IDataManager.Get().GetExcelSheet<InstanceContent>()
                    .Where(instance => instance.InstanceContentType.RowId == orderData.Data.RowId)
                    .Where(instance => instance.ContentFinderCondition.RowId is not 0)
                    .Select(instance => instance.ContentFinderCondition.Value);

            // Data is WeeklyBingoMultipleOrder
            case 4:
                return IDataManager.Get().GetExcelSheet<WeeklyBingoMultipleOrder>().GetRow(orderData.Data.RowId)
                    .Content
                    .Where(content => content is { IsValid: true, RowId: not 0 })
                    .Select(content => content.Value)
                    .Where(instance => instance.ContentFinderCondition.RowId is not 0)
                    .Select(instance => instance.ContentFinderCondition.Value);

            // Leveling, excludes levels divisible by 10
            case 5:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc.ContentType.RowId is 2)                                                 // Dungeons type
                    .Where(cfc => cfc.ClassJobLevelRequired >= orderData.Unknown2)                            // Above minimum level
                    .Where(cfc => cfc.ClassJobLevelRequired <= orderData.Data.RowId)                          // Below maximum level
                    .Where(cfc => !(cfc.ClassJobLevelRequired >= 50 && cfc.ClassJobLevelRequired % 10 is 0)); // Not an even multiple of 10, over 50

            // High Level Dungeons, specifically divisible by 10
            case 6:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc is { ContentType.RowId: 2, HighLevelRoulette: true }) // Dungeons type
                    .Where(cfc => cfc.ClassJobLevelRequired >= orderData.Unknown2)          // Above minimum level
                    .Where(cfc => cfc.ClassJobLevelRequired <= orderData.Data.RowId)        // Below maximum level
                    .Where(cfc => cfc.ClassJobLevelRequired % 10 is 0);                      // Is an even multiple of 10

            // Trials in Range
            case 7:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc.ContentType.RowId is 4)                         // Trials type
                    .Where(cfc => cfc.ClassJobLevelRequired >= orderData.Unknown2)    // Above minimum level
                    .Where(cfc => cfc.ClassJobLevelRequired <= orderData.Data.RowId); // Below maximum level

            // Alliance Raids in Range
            case 8:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc is { ContentType.RowId: 5, ContentMemberType.RowId: 4 }) // Alliance Raids type
                    .Where(cfc => cfc.ClassJobLevelRequired >= orderData.Unknown2)             // Above minimum level
                    .Where(cfc => cfc.ClassJobLevelRequired <= orderData.Data.RowId);          // Below maximum level

            // Normal Raids in Range
            case 9:
                return IDataManager.Get().GetExcelSheet<ContentFinderCondition>()
                    .Where(cfc => cfc is { ContentType.RowId: 5, ContentMemberType.RowId: 3, NormalRaidRoulette: true }) // Normal Raids type
                    .Where(cfc => cfc.ClassJobLevelRequired >= orderData.Unknown2)                                       // Above minimum level
                    .Where(cfc => cfc.ClassJobLevelRequired <= orderData.Data.RowId);                                    // Below maximum level
        }

        return [];
    }
}
