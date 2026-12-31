using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public static class AppStateMigration
{
    public const int ItemsHiddenDefaultSchemaVersion = 2;
    public const int AutoSeason15MinSchemaVersion = 3;

    public static bool ApplyStartupMigrations(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var migrated = false;

        if (state.SchemaVersion < ItemsHiddenDefaultSchemaVersion)
        {
            state.Settings.PlaygroundVisible = false;
            state.House.IsVisible = false;
            state.FoodTray.IsVisible = false;
            state.BallLauncher.IsVisible = false;
            state.BathTub.IsVisible = false;
            state.SleepBed.IsVisible = false;
            foreach (var pet in state.Pets)
            {
                pet.IsInHouse = false;
                pet.IsOnSleepBed = false;
            }
            migrated = true;
        }

        if (state.SchemaVersion < AutoSeason15MinSchemaVersion)
        {
            state.Settings.SeasonMode = SeasonThemeMode.Auto;
            migrated = true;
        }

        if (state.SchemaVersion < AppState.CurrentSchemaVersion)
        {
            state.SchemaVersion = AppState.CurrentSchemaVersion;
            migrated = true;
        }

        foreach (var pet in state.Pets)
        {
            if (!state.House.IsVisible) pet.IsInHouse = false;
            if (!state.SleepBed.IsVisible) pet.IsOnSleepBed = false;
        }

        return migrated;
    }
}
