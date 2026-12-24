using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace KaguyaLib.ThirdParty;

public enum IntegrationStatus
{
    Undeclared,
    Missing,
    WorkshopFolder,
    LocalInstalled,
    WorkshopInstalled,
    LocalLoaded,
    WorkshopLoaded
}

internal sealed record Integration(string ModId, ulong? WorkshopId)
{
    internal IntegrationStatus Status()
    {
        var found = IntegrationStatus.Missing;
        foreach (var mod in ModManager.Mods)
        {
            if (mod.manifest?.id != ModId) continue;
            if (mod.modSource == ModSource.ModsDirectory)
            {
                if (mod.state == ModLoadState.Loaded) return IntegrationStatus.LocalLoaded;
                found = IntegrationStatus.LocalInstalled;
            }
            else if (mod.modSource == ModSource.SteamWorkshop &&
                     (WorkshopId == null || mod.workshopId == WorkshopId))
            {
                if (mod.state == ModLoadState.Loaded) return IntegrationStatus.WorkshopLoaded;
                found = IntegrationStatus.WorkshopInstalled;
            }
        }

        if (found != IntegrationStatus.Missing || WorkshopId == null) return found;
        var game = Path.GetDirectoryName(OS.GetExecutablePath());
        var steamApps = game == null ? null : Directory.GetParent(game)?.Parent;
        return steamApps != null && Directory.Exists(Path.Combine(steamApps.FullName,
            "workshop", "content", "2868840", WorkshopId.Value.ToString()))
            ? IntegrationStatus.WorkshopFolder
            : IntegrationStatus.Missing;
    }
}