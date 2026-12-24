using Godot;
using Timer = Godot.Timer;

namespace KaguyaLib;

internal static class HolidaySettings
{
    internal static DateTime Today { get; private set; }
    internal static Festival Active => FestivalCalendar.For(Today);

    internal static void Initialize()
    {
        Today = LocalDate();
        var timer = new Timer
        {
            Name = "KaguyaCalendar", WaitTime = 1, Autostart = true,
            IgnoreTimeScale = true, ProcessMode = Node.ProcessModeEnum.Always
        };
        timer.Timeout += CheckDate;
        ((SceneTree)Engine.GetMainLoop()).Root.CallDeferred(Node.MethodName.AddChild, timer);
    }

    private static DateTime LocalDate()
    {
        return DateTimeOffset.FromUnixTimeSeconds((long)Time.GetUnixTimeFromSystem()).LocalDateTime.Date;
    }

    internal static void CheckDate()
    {
        var today = LocalDate();
        if (today == Today) return;
        Today = today;
        Refresh();
    }

    internal static void Refresh()
    {
        foreach (var mod in KaguyaConfig.Mods) mod.ApplyPortrait();
    }
}