using Godot;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace KaguyaLib;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string Id = "STS2-KaguyaLib";
    internal const string IconPath = "res://KaguyaLib/images/KaguyaLib.png";
    internal static string Version => typeof(ModEntry).Assembly.GetName().Version!.ToString(3);

    public static void Initialize()
    {
        var assembly = typeof(ModEntry).Assembly;
        ScriptManagerBridge.LookupScriptsInAssembly(assembly);
        new Harmony(Id).PatchAll(assembly);
    }
}

[HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
internal static class MainMenuPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void AfterReady(NMainMenu __instance)
    {
        // Wait until other main-menu patches have attached their shortcuts.
        Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(__instance) || !__instance.IsInsideTree()) return;
            try
            {
                KaguyaShortcut.Attach(__instance);
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[KaguyaLib] Could not attach shortcut: {ex}");
            }
        }).CallDeferred();
    }
}
