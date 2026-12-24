using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace KaguyaLib;

[HarmonyPatch]
internal static class SantaHats
{
    internal static IEnumerable<RegisteredMod> Participants =>
        KaguyaConfig.Mods.Where(m => m.Config.Integrations?.ContainsKey("santaHats") == true);

    internal static void Filter(Node actor, Node visuals, Node2D? body)
    {
        if (actor.GetNodeOrNull<Node>("SlayTheSantaHat") is not { } follower) return;
        var candidates = Participants.Where(m =>
            m.Config.Integrations!["santaHats"].Status() is IntegrationStatus.LocalLoaded or IntegrationStatus.WorkshopLoaded);
        var owner = candidates.FirstOrDefault(m => m.Mod.assemblies.Contains(visuals.GetType().Assembly));
        if (owner == null && SkeletonHash(body) is { } hash)
            owner = candidates.FirstOrDefault(m => m.Config.SkeletonHashes?.Contains(hash, StringComparer.OrdinalIgnoreCase) == true);
        if (owner != null && (!HolidaySettings.Current.SantaHats || !owner.Value("santaHats", true)))
            follower.ProcessMode = Node.ProcessModeEnum.Disabled;
    }

    private static string? SkeletonHash(Node2D? body)
    {
        if (body == null || !body.HasMethod("get_skeleton")) return null;
        using var skeleton = body.Call("get_skeleton");
        if (skeleton.AsGodotObject() is not { } instance) return null;
        using var data = instance.Call("get_data");
        if (data.AsGodotObject() is not { } resource || !resource.HasMethod("get_hash")) return null;
        using var hash = resource.Call("get_hash");
        return hash.AsString();
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    [HarmonyPostfix, HarmonyAfter("SlayTheSantaHat")]
    private static void Combat(NCreature __instance)
    {
        if (__instance.Entity.IsPlayer && __instance.HasNode("SlayTheSantaHat"))
            Filter(__instance, __instance.Visuals, __instance.Visuals.GetCurrentBody());
    }

    [HarmonyPatch(typeof(NMerchantRoom), nameof(NMerchantRoom._Ready))]
    [HarmonyPostfix, HarmonyAfter("SlayTheSantaHat")]
    private static void Shop(NMerchantRoom __instance)
    {
        foreach (var player in __instance.PlayerVisuals)
            Filter(player, player, player.GetNodeOrNull<Node2D>("SpineSprite"));
    }

    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant._Ready))]
    [HarmonyPostfix, HarmonyAfter("SlayTheSantaHat")]
    private static void FakeShop(NFakeMerchant __instance)
    {
        if (__instance.GetNodeOrNull<Control>("%CharacterContainer") is not { } container) return;
        foreach (var player in container.GetChildren().OfType<NCreatureVisuals>())
            Filter(player, player, player.GetCurrentBody());
    }
}
