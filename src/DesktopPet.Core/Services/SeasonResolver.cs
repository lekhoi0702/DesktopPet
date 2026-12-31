using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public static class SeasonResolver
{
    public static readonly TimeSpan AutoRotationInterval = TimeSpan.FromMinutes(15);

    public static SeasonThemeMode? ResolveActiveSeason(SeasonThemeMode configuredMode, DateTimeOffset localNow)
    {
        return configuredMode switch
        {
            SeasonThemeMode.Off => null,
            SeasonThemeMode.Spring => SeasonThemeMode.Spring,
            SeasonThemeMode.Summer => SeasonThemeMode.Summer,
            SeasonThemeMode.Autumn => SeasonThemeMode.Autumn,
            SeasonThemeMode.Winter => SeasonThemeMode.Winter,
            _ => (localNow.Minute / (int)AutoRotationInterval.TotalMinutes) switch
            {
                0 => SeasonThemeMode.Spring,
                1 => SeasonThemeMode.Summer,
                2 => SeasonThemeMode.Autumn,
                _ => SeasonThemeMode.Winter
            }
        };
    }

    public static string GetSeasonKey(SeasonThemeMode season) => season switch
    {
        SeasonThemeMode.Spring => "spring",
        SeasonThemeMode.Summer => "summer",
        SeasonThemeMode.Autumn => "autumn",
        SeasonThemeMode.Winter => "winter",
        _ => "spring"
    };

    public static string GetSeasonLabel(SeasonThemeMode season) => season switch
    {
        SeasonThemeMode.Spring => "Xuân",
        SeasonThemeMode.Summer => "Hạ",
        SeasonThemeMode.Autumn => "Thu",
        SeasonThemeMode.Winter => "Đông",
        _ => "Xuân"
    };
}
