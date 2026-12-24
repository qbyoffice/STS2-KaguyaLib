using System.Text.Json;
using Godot;
using HarmonyLib;

namespace KaguyaLib.ThirdParty.SlayTheSantaHat;

internal sealed class SantaHatIntegration : ModIntegration
{
    internal const string ModId = "SlayTheSantaHat";
    internal override string Key => "santaHats";
    internal override Integration Target { get; } = new(ModId, 3860231648);
    internal override Toggle Master { get; } = new("Allow Santa hats on Kaguya skins", "允许 Kaguya 皮肤佩戴圣诞帽");
    internal override Toggle PerMod { get; } = new("Allow Santa hats", "允许佩戴圣诞帽");

    internal override void Install(Harmony harmony)
    {
        SantaHatPatches.Adapter = this;
        harmony.CreateClassProcessor(typeof(SantaHatPatches)).Patch();
    }

    internal override bool LegacyMaster()
    {
        try
        {
            if (new ConfigStorage(ModEntry.Id).ReadText("holidays.json") is { } text)
            {
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("SantaHats", out var old) &&
                    old.ValueKind is JsonValueKind.True or JsonValueKind.False) return old.GetBoolean();
            }
        }
        catch (JsonException ex)
        {
            GD.PushWarning($"[KaguyaLib] holidays.json: {ex.Message}");
        }

        return Master.Default;
    }
}
