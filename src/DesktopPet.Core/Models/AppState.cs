namespace DesktopPet.Core.Models;

public sealed class AppSettings
{
    public bool PlaygroundVisible { get; set; } = false;
    public bool WeatherEnabled { get; set; } = true;
    public bool AutoHideItemsOnHover { get; set; } = true;
    public WindowLayerMode WindowLayerMode { get; set; } = WindowLayerMode.AlwaysOnTop;
    public bool StartWithWindows { get; set; }
    public bool PetsVisible { get; set; } = true;
    public SeasonThemeMode SeasonMode { get; set; } = SeasonThemeMode.Auto;
}

public sealed class PetHouseState
{
    public bool IsVisible { get; set; } = false;
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
}

public sealed class PetFoodTrayState
{
    public const int MaxServings = 3;

    public bool IsVisible { get; set; } = false;
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
    public FoodType? FoodType { get; set; } = Models.FoodType.Kibble;
    public int ServingsRemaining { get; set; } = MaxServings;
}

public sealed class PetBallLauncherState
{
    public bool IsVisible { get; set; } = false;
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
}

public sealed class PetBathTubState
{
    public bool IsVisible { get; set; } = false;
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
}

public sealed class PetSleepBedState
{
    public bool IsVisible { get; set; } = false;
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
}

public sealed class PlaygroundToyState
{
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
}

public sealed class PlaygroundState
{
    public PlaygroundToyState Swing { get; set; } = new();
    public PlaygroundToyState Slide { get; set; } = new();
    public PlaygroundToyState Seesaw { get; set; } = new();
}

public sealed class AppState
{
    public const int CurrentSchemaVersion = 3;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public DateTimeOffset LastSavedAtUtc { get; set; }
    public List<PetEntity> Pets { get; set; } = [];
    public bool SuppressStarterPet { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeedsStarterPet => !SuppressStarterPet && Pets.Count == 0;
    public List<MemorialRecord> Memorials { get; set; } = [];
    public PetHouseState House { get; set; } = new();
    public PetFoodTrayState FoodTray { get; set; } = new();
    public PetBallLauncherState BallLauncher { get; set; } = new();
    public PetBathTubState BathTub { get; set; } = new();
    public PetSleepBedState SleepBed { get; set; } = new();
    public PlaygroundState Playground { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
}
