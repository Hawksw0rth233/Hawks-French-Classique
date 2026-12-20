using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Servers;

namespace Hawks.Chauchat;

[Injectable(TypePriority = OnLoadOrder.SaveCallbacks + 100)]
public sealed class LegacySlots(SaveServer saves) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        foreach (var profile in saves.GetProfiles().Values)
        {
            Upgrade(profile.CharacterData?.PmcData?.Inventory?.Items);
            Upgrade(profile.CharacterData?.ScavData?.Inventory?.Items);
            foreach (var build in profile.UserBuildData?.WeaponBuilds ?? [])
                Upgrade(build.Items);
        }
        return Task.CompletedTask;
    }

    internal static void Upgrade(IEnumerable<Item>? items)
    {
        if (items == null) return;
        var oldPart = Catalog.Key("barrel");
        var gun = Catalog.Key("gun");
        foreach (var part in items.Where(i => i.Template == oldPart && i.SlotId == "mod_barrel"))
            if (part.ParentId is { Length: > 0 } parent && items.Any(i => i.Id == parent && i.Template == gun))
                part.SlotId = "mod_bipod";
    }
}
