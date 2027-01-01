using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils.Cloners;

namespace Natalya;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public class AddCustomTraderHelper(
    ISptLogger<AddCustomTraderHelper> logger,
    ICloner cloner,
    TradersTable tradersTable,
    LocaleTable localeTable
)
{
    public void SetTraderUpdateTime(
        TraderConfig traderConfig,
        TraderBase baseJson,
        int refreshTimeSecondsMin,
        int refreshTimeSecondsMax)
    {
        var traderRefreshRecord = new UpdateTime
        {
            TraderId = baseJson.Id,
            Seconds = new MinMax<int>(
                refreshTimeSecondsMin,
                refreshTimeSecondsMax)
        };

        traderConfig.UpdateTime.Add(traderRefreshRecord);
    }

    public void AddTraderWithEmptyAssortToDb(TraderBase traderDetailsToAdd)
    {
        var emptyTraderItemAssortObject = new TraderAssort
        {
            Items = [],
            BarterScheme = new Dictionary<MongoId, List<List<BarterScheme>>>(),
            LoyalLevelItems = new Dictionary<MongoId, int>()
        };

        var traderDataToAdd = new Trader
        {
            Assort = emptyTraderItemAssortObject,
            Base = cloner.Clone(traderDetailsToAdd)
                ?? throw new InvalidOperationException("Failed to clone Natalya trader data."),
            QuestAssort = new()
            {
                { "started", new() },
                { "success", new() },
                { "fail", new() }
            },
            Dialogue = []
        };

        if (!tradersTable.TryAdd(
                traderDetailsToAdd.Id,
                traderDataToAdd))
        {
            logger.Warning(
                $"Unable to add trader {traderDetailsToAdd.Id}; the trader already exists."
            );
        }
    }

    public void AddTraderToLocales(
        TraderBase baseJson,
        string firstName,
        string description)
    {
        var newTraderId = baseJson.Id;
        var fullName = baseJson.Name;
        var nickName = baseJson.Nickname ?? fullName;
        var location = baseJson.Location ?? "Unknown";

        foreach (var locale in localeTable.Global)
        {
            locale.Value.AddTransformer(localeData =>
            {
                localeData ??= new();

                localeData.Add(
                    $"{newTraderId} FullName",
                    fullName
                );

                localeData.Add(
                    $"{newTraderId} FirstName",
                    firstName
                );

                localeData.Add(
                    $"{newTraderId} Nickname",
                    nickName
                );

                localeData.Add(
                    $"{newTraderId} Location",
                    location
                );

                localeData.Add(
                    $"{newTraderId} Description",
                    description
                );

                return localeData;
            });
        }
    }

    public void OverwriteTraderAssort(
        string traderId,
        TraderAssort newAssorts)
    {
        if (!tradersTable.TryGetValue(
                traderId,
                out var traderToEdit))
        {
            logger.Warning(
                $"Unable to update assorts for trader: {traderId}; trader was not found."
            );

            return;
        }

        traderToEdit.Assort = newAssorts;
    }
}