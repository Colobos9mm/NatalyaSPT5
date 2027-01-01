using System.Reflection;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;
using Path = System.IO.Path;

namespace Natalya;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]

public class Natalya_trader(
    ModHelper modHelper,
    ImageRouter imageRouter,
    TraderConfig traderConfig,
    RagfairConfig ragfairConfig,
    TimeUtil timeUtil,
    AddCustomTraderHelper addCustomTraderHelper,
    WTTServerCommonLib.WTTServerCommonLib wttCommon
) : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A path to the mod files used below.
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());

        // A relative path to the trader icon.
        var traderImagePath = Path.Combine(pathToMod, "db", "natalya.jpg");

        // The base JSON containing trader settings.
        var traderBase = modHelper.GetJsonDataFromFile<TraderBase>(
            pathToMod,
            "db/base.json"
        );

        var avatar = traderBase.Avatar;
        if (string.IsNullOrWhiteSpace(avatar))
        {
            throw new InvalidDataException("Natalya requires an avatar path in db/base.json.");
        }

        // Register the trader image.
        imageRouter.AddRoute(
            avatar.Replace(".jpg", ""),
            traderImagePath
        );

        // Set trader stock refresh time.
        addCustomTraderHelper.SetTraderUpdateTime(
            traderConfig,
            traderBase,
            timeUtil.GetHoursAsSeconds(1),
            timeUtil.GetHoursAsSeconds(2)
        );

        // Add our trader to the flea configuration.
        ragfairConfig.Traders.TryAdd(traderBase.Id, true);

        // Add the trader to the database with an empty assort.
        addCustomTraderHelper.AddTraderWithEmptyAssortToDb(traderBase);

        // Add trader localisation.
        addCustomTraderHelper.AddTraderToLocales(
            traderBase,
            "Natalya",
            "Secretive ex russian soldier"
        );

        // Load the trader assort from JSON.
        var assort = modHelper.GetJsonDataFromFile<TraderAssort>(
            pathToMod,
            "db/assort.json"
        );

        // Replace the empty assort with the JSON assort.
        addCustomTraderHelper.OverwriteTraderAssort(
            traderBase.Id,
            assort
        );

        // Register WTT content from this assembly.
        var assembly = Assembly.GetExecutingAssembly();
        
        await wttCommon.CustomQuestZoneService.CreateCustomQuestZones(assembly);
        await wttCommon.CustomQuestService.CreateCustomQuests(assembly);
        await wttCommon.CustomItemServiceExtended.CreateCustomItems(assembly);
        await wttCommon.CustomWeaponPresetService.CreateCustomWeaponPresets(assembly);
    }
}
