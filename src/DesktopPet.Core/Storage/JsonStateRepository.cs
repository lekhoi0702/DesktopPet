using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopPet.Core.Abstractions;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;

namespace DesktopPet.Core.Storage;

public sealed class JsonStateRepository : IStateRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
    };

    public string FilePath { get; }

    public JsonStateRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Đường dẫn tệp lưu trữ không hợp lệ.", nameof(filePath));
        }

        FilePath = filePath;
    }

    public static string GetDefaultFilePath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "DesktopPet", "state.json");
    }

    public LoadResult Load()
    {
        if (!File.Exists(FilePath))
        {
            return new LoadResult(new AppState());
        }

        try
        {
            var json = File.ReadAllText(FilePath);
            var state = JsonSerializer.Deserialize<AppState>(json, SerializerOptions);
            if (state is null)
            {
                return RecoverFromCorruption();
            }

            SanitizeState(state);
            return new LoadResult(state);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return RecoverFromCorruption();
        }
    }

    public void Save(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        SanitizeState(state);
        state.SchemaVersion = Math.Max(1, state.SchemaVersion);

        var dir = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = FilePath + ".tmp";
        var backupPath = FilePath + ".bak";
        var json = JsonSerializer.Serialize(state, SerializerOptions);

        using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(fs))
        {
            writer.Write(json);
            writer.Flush();
            fs.Flush(flushToDisk: true);
        }

        // Keep a rolling last-known-good local backup so pet data is never lost on power failure
        if (File.Exists(FilePath))
        {
            try
            {
                File.Copy(FilePath, backupPath, overwrite: true);
            }
            catch
            {
                // Non-fatal: still proceed with atomic swap
            }
        }

        File.Move(tempPath, FilePath, overwrite: true);
    }

    private LoadResult RecoverFromCorruption()
    {
        string? backupPath = null;
        try
        {
            var dir = Path.GetDirectoryName(FilePath) ?? ".";
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(FilePath);
            var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss");
            backupPath = Path.Combine(dir, $"{fileNameWithoutExt}.corrupt.{timestamp}.json");
            if (File.Exists(FilePath))
            {
                File.Move(FilePath, backupPath, overwrite: true);
            }
        }
        catch
        {
            // Keep safe fallback even if backup cannot be moved
        }

        var rollingBackup = FilePath + ".bak";
        if (File.Exists(rollingBackup))
        {
            try
            {
                var bakJson = File.ReadAllText(rollingBackup);
                var bakState = JsonSerializer.Deserialize<AppState>(bakJson, SerializerOptions);
                if (bakState is not null)
                {
                    SanitizeState(bakState);
                    return new LoadResult(bakState, WasRecoveredFromCorruption: true, BackupFilePath: backupPath);
                }
            }
            catch
            {
                // Fall through to clean state recovery
            }
        }

        return new LoadResult(new AppState(), WasRecoveredFromCorruption: true, BackupFilePath: backupPath);
    }

    private static void SanitizeState(AppState state)
    {
        state.Pets ??= [];
        state.Memorials ??= [];
        state.House ??= new PetHouseState();
        state.FoodTray ??= new PetFoodTrayState();
        state.FoodTray.ServingsRemaining = Math.Clamp(state.FoodTray.ServingsRemaining, 0, PetFoodTrayState.MaxServings);
        state.BallLauncher ??= new PetBallLauncherState();
        state.BathTub ??= new PetBathTubState();
        state.SleepBed ??= new PetSleepBedState();
        state.Playground ??= new PlaygroundState();
        state.Playground.Swing ??= new PlaygroundToyState();
        state.Playground.Slide ??= new PlaygroundToyState();
        state.Playground.Seesaw ??= new PlaygroundToyState();
        state.Settings ??= new AppSettings();

        foreach (var pet in state.Pets)
        {
            pet.OutfitId = OutfitCatalog.NormalizeId(pet.OutfitId);
            pet.Satiety = Math.Clamp(pet.Satiety, 0.0, 100.0);
            pet.Happiness = Math.Clamp(pet.Happiness, 0.0, 100.0);
            pet.Health = Math.Clamp(pet.Health, 0.0, 100.0);
            pet.Exp = Math.Max(0, pet.Exp);
            pet.ZeroSatietyMinutes = Math.Max(0.0, pet.ZeroSatietyMinutes);

            pet.TimeSinceAdulthood = TimeSpan.FromTicks(Math.Clamp(pet.TimeSinceAdulthood.Ticks, 0,
                PetSimulationService.LifespanAfterAdulthood.Ticks));

            if (pet.Stage == GrowthStage.Egg)
            {
                pet.IsSick = false;
                pet.IsAlive = true;
                pet.ZeroSatietyMinutes = 0.0;
            }

            if (!pet.IsAlive)
            {
                pet.Health = 0.0;
                pet.DiedAtUtc ??= pet.LastUpdatedAtUtc;
            }
        }
    }
}
