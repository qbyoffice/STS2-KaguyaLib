using System.Globalization;

namespace KaguyaLib;

internal enum Festival
{
    None,
    Christmas,
    LunarNewYear
}

internal static class FestivalCalendar
{
    private static readonly ChineseLunisolarCalendar Lunar = new();

    internal static Festival For(DateTime localDate)
    {
        if (localDate is { Month: 12, Day: >= 24 } or { Month: 1, Day: 1 })
            return Festival.Christmas;

        if (localDate >= Lunar.MinSupportedDateTime && localDate <= Lunar.MaxSupportedDateTime &&
            Lunar.GetMonth(localDate) == 1 && Lunar.GetDayOfMonth(localDate) <= 15)
            return Festival.LunarNewYear;

        return Festival.None;
    }
}