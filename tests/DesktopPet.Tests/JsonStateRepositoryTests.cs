using DesktopPet.Core.Models;
using DesktopPet.Core.Storage;
using Xunit;

namespace DesktopPet.Tests;

public sealed class JsonStateRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _statePath;

    public JsonStateRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _statePath = Path.Combine(_tempDir, "state.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void TC028_SaveAndLoad_RoundTripsFullAppStateCleanly()
    {
        var repo = new JsonStateRepository(_statePath);
        var now = new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);
        var state = new AppState
        {
            SchemaVersion = 1,
            LastSavedAtUtc = now,
            Pets =
            [
                new PetEntity
                {
                    Name = "Mochi",
                    Species = PetSpecies.Cat,
                    Stage = GrowthStage.Teen,
                    Satiety = 75.5,
                    Happiness = 88.25,
                    Health = 95.0,
                    Exp = 210,
                    IsSick = false,
                    IsAlive = true,
                    PositionX = 500,
                    PositionY = 900,
                    CreatedAtUtc = now.AddDays(-2),
                    LastUpdatedAtUtc = now
                }
            ],
            Memorials =
            [
                new MemorialRecord
                {
                    Id = Guid.NewGuid(),
                    Name = "OldSlime",
                    Species = PetSpecies.Slime,
                    HighestStage = GrowthStage.Adult,
                    TotalExp = 510,
                    AdoptedAtUtc = now.AddDays(-10),
                    DiedAtUtc = now.AddDays(-1),
                    ArchivedAtUtc = now
                }
            ],
            Settings = new AppSettings
            {
                WindowLayerMode = WindowLayerMode.DesktopBottom,
                StartWithWindows = true,
                PetsVisible = true
            }
        };

        repo.Save(state);

        Assert.True(File.Exists(_statePath));
        Assert.False(File.Exists(_statePath + ".tmp"));

        var loaded = repo.Load();
        Assert.False(loaded.WasRecoveredFromCorruption);
        Assert.Single(loaded.State.Pets);
        Assert.Equal("Mochi", loaded.State.Pets[0].Name);
        Assert.Equal(GrowthStage.Teen, loaded.State.Pets[0].Stage);
        Assert.Equal(210, loaded.State.Pets[0].Exp);
        Assert.Single(loaded.State.Memorials);
        Assert.Equal("OldSlime", loaded.State.Memorials[0].Name);
        Assert.Equal(WindowLayerMode.DesktopBottom, loaded.State.Settings.WindowLayerMode);
        Assert.True(loaded.State.Settings.StartWithWindows);
    }

    [Fact]
    public void SaveAndLoadRetainsSeniorAgeAndOldAgeDeath()
    {
        var repo = new JsonStateRepository(_statePath);
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        repo.Save(new AppState
        {
            Pets =
            [
                new PetEntity { Stage = GrowthStage.Senior, TimeSinceAdulthood = TimeSpan.FromHours(50) },
                new PetEntity
                {
                    Stage = GrowthStage.Senior, TimeSinceAdulthood = TimeSpan.FromHours(72),
                    IsAlive = false, DiedOfOldAge = true, DiedAtUtc = now
                }
            ]
        });

        var pets = repo.Load().State.Pets;
        Assert.Equal(GrowthStage.Senior, pets[0].Stage);
        Assert.Equal(TimeSpan.FromHours(50), pets[0].TimeSinceAdulthood);
        Assert.True(pets[0].IsAlive);
        Assert.False(pets[1].IsAlive);
        Assert.True(pets[1].DiedOfOldAge);
        Assert.Equal(now, pets[1].DiedAtUtc);
    }

    [Fact]
    public void TC029_Load_MissingOrCorruptedFile_RecoversSafelyWithoutCrashing()
    {
        var repo = new JsonStateRepository(_statePath);

        // Missing file
        var missingResult = repo.Load();
        Assert.False(missingResult.WasRecoveredFromCorruption);
        Assert.Empty(missingResult.State.Pets);

        // Corrupted JSON file
        File.WriteAllText(_statePath, "{ broken json !!!");
        var corruptResult = repo.Load();

        Assert.True(corruptResult.WasRecoveredFromCorruption);
        Assert.NotNull(corruptResult.BackupFilePath);
        Assert.True(File.Exists(corruptResult.BackupFilePath!));
        Assert.Empty(corruptResult.State.Pets);
    }

    [Fact]
    public void TC030_Load_ClampsOutOfRangeValuesToValidBounds()
    {
        File.WriteAllText(_statePath, """
        {
          "schemaVersion": 1,
          "pets": [
            {
              "id": "11111111-1111-1111-1111-111111111111",
              "name": "Glitch",
              "species": 0,
              "stage": 1,
              "satiety": 180.0,
              "happiness": -25.0,
              "health": 250.0,
              "exp": -10,
              "isAlive": true
            }
          ]
        }
        """);

        var repo = new JsonStateRepository(_statePath);
        var loaded = repo.Load();

        var pet = Assert.Single(loaded.State.Pets);
        Assert.Equal(100.0, pet.Satiety);
        Assert.Equal(0.0, pet.Happiness);
        Assert.Equal(100.0, pet.Health);
        Assert.Equal(0, pet.Exp);
    }
}
