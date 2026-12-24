using HarmonyLib;
using KaguyaLib.ThirdParty.SlayTheSantaHat;

namespace KaguyaLib.ThirdParty;

internal static class IntegrationRegistry
{
    internal static readonly ModIntegration[] All =
    [
        new SantaHatIntegration()
    ];

    internal static ModIntegration? Find(string key)
    {
        return All.FirstOrDefault(a => a.Key == key);
    }

    internal static void Initialize(Harmony harmony)
    {
        foreach (var adapter in All)
        {
            adapter.Load();
            adapter.Install(harmony);
        }
    }
}