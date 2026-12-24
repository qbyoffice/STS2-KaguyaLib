using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace KaguyaLib;

internal sealed record Preferences(bool SantaHats = true);

internal static class HolidaySettings
{
    private const string FileName = "holidays.json";
    internal static Preferences Current { get; private set; } = new();
    internal static DateTime Today { get; private set; }
    internal static Festival Active => FestivalCalendar.For(Today);

    internal static void Initialize()
    {
        try
        {
            if (ModStorage.For(ModEntry.Id).ReadText(FileName) is { } text)
                Current = JsonSerializer.Deserialize<Preferences>(text) ?? new();
        }
        catch (JsonException ex)
        {
            GD.PushWarning($"[KaguyaLib] {FileName}: {ex.Message}");
        }

        Today = LocalDate();
        var timer = new Godot.Timer
        {
            Name = "KaguyaCalendar", WaitTime = 1, Autostart = true,
            IgnoreTimeScale = true, ProcessMode = Node.ProcessModeEnum.Always
        };
        timer.Timeout += CheckDate;
        ((SceneTree)Engine.GetMainLoop()).Root.CallDeferred(Node.MethodName.AddChild, timer);
    }

    private static DateTime LocalDate() =>
        DateTimeOffset.FromUnixTimeSeconds((long)Time.GetUnixTimeFromSystem()).LocalDateTime.Date;

    internal static void CheckDate()
    {
        var today = LocalDate();
        if (today == Today) return;
        Today = today;
        Refresh();
    }

    internal static bool Save(Preferences updated)
    {
        if (!ModStorage.For(ModEntry.Id).WriteText(FileName, JsonSerializer.Serialize(updated))) return false;
        Current = updated;
        return true;
    }

    internal static void Refresh()
    {
        foreach (var mod in KaguyaConfig.Mods) mod.ApplyPortrait();
    }
}
