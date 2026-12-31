using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using Xunit;

namespace DesktopPet.Tests;

public sealed class SeasonThemeTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _statePath;

    public SeasonThemeTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetSeasonTests_" + Guid.NewGuid().ToString("N"));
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
    public void TC068_SeasonResolver_AutoRotatesAllFourSeasonsEvery15Minutes()
    {
        Assert.Equal(SeasonThemeMode.Spring, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Spring, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 14, 59, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Summer, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 15, 0, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Summer, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 29, 59, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Autumn, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 30, 0, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Autumn, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 44, 59, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Winter, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 45, 0, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Winter, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 10, 59, 59, TimeSpan.Zero)));
        Assert.Equal(SeasonThemeMode.Spring, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Auto, new DateTimeOffset(2026, 12, 30, 11, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void TC069_SeasonResolver_HonorsManualFixedSeasonsAndOff()
    {
        var dec = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
        Assert.Equal(SeasonThemeMode.Spring, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Spring, dec));
        Assert.Equal(SeasonThemeMode.Spring, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Spring, dec.AddMinutes(15)));
        Assert.Equal(SeasonThemeMode.Summer, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Summer, dec));
        Assert.Equal(SeasonThemeMode.Autumn, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Autumn, dec));
        Assert.Equal(SeasonThemeMode.Winter, SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Winter, dec));
        Assert.Null(SeasonResolver.ResolveActiveSeason(SeasonThemeMode.Off, dec));
    }

    [Fact]
    public void TC070_SeasonMode_PersistsCleanlyInJsonState()
    {
        var repo = new JsonStateRepository(_statePath);
        var state = new AppState
        {
            Settings = new AppSettings { SeasonMode = SeasonThemeMode.Autumn }
        };

        repo.Save(state);
        var loaded = repo.Load().State;

        Assert.False(AppStateMigration.ApplyStartupMigrations(loaded));
        Assert.Equal(SeasonThemeMode.Autumn, loaded.Settings.SeasonMode);
    }

    [Fact]
    public void TC071_SeasonResolver_Exposes15MinuteIntervalAndSeasonLabels()
    {
        Assert.Equal(TimeSpan.FromMinutes(15), SeasonResolver.AutoRotationInterval);
        Assert.Equal("Xuân", SeasonResolver.GetSeasonLabel(SeasonThemeMode.Spring));
        Assert.Equal("Hạ", SeasonResolver.GetSeasonLabel(SeasonThemeMode.Summer));
        Assert.Equal("Thu", SeasonResolver.GetSeasonLabel(SeasonThemeMode.Autumn));
        Assert.Equal("Đông", SeasonResolver.GetSeasonLabel(SeasonThemeMode.Winter));
    }

    [Fact]
    public void TC072_SeasonTransition_FadesOutSwapsAtZeroAndFadesInSmoothly()
    {
        var transition = new SeasonTransition();

        var initial = transition.Step(SeasonThemeMode.Spring, 1.0 / 60.0);
        Assert.Equal(SeasonThemeMode.Spring, initial.DisplayedSeason);
        Assert.Equal(1.0, initial.Opacity, 6);
        Assert.True(initial.DisplayedSeasonChanged);
        Assert.False(transition.IsTransitioning);

        var prevOpacity = 1.0;
        SeasonTransitionStep swapStep = default;
        var swapped = false;
        for (int i = 0; i < 60; i++)
        {
            var step = transition.Step(SeasonThemeMode.Summer, 1.0 / 60.0);
            if (step.DisplayedSeasonChanged)
            {
                swapped = true;
                swapStep = step;
                break;
            }

            Assert.Equal(SeasonThemeMode.Spring, step.DisplayedSeason);
            Assert.True(step.Opacity <= prevOpacity);
            prevOpacity = step.Opacity;
        }

        Assert.True(swapped);
        Assert.Equal(SeasonThemeMode.Summer, swapStep.DisplayedSeason);
        Assert.Equal(0.0, swapStep.Opacity, 6);

        prevOpacity = 0.0;
        for (int i = 0; i < 60; i++)
        {
            var step = transition.Step(SeasonThemeMode.Summer, 1.0 / 60.0);
            Assert.Equal(SeasonThemeMode.Summer, step.DisplayedSeason);
            Assert.False(step.DisplayedSeasonChanged);
            Assert.True(step.Opacity >= prevOpacity);
            prevOpacity = step.Opacity;
        }

        Assert.Equal(1.0, transition.Opacity, 6);
        Assert.False(transition.IsTransitioning);
    }

    [Fact]
    public void TC073_SeasonTransition_HandlesOffReenableAndMidFadeReversal()
    {
        var transition = new SeasonTransition();
        transition.Step(SeasonThemeMode.Autumn, 1.0 / 60.0);

        // Start fading out toward Winter, then reverse back to Autumn before reaching 0.
        var midFade = transition.Step(SeasonThemeMode.Winter, 0.1);
        midFade = transition.Step(SeasonThemeMode.Winter, 0.1);
        Assert.Equal(SeasonThemeMode.Autumn, midFade.DisplayedSeason);
        Assert.InRange(midFade.Opacity, 0.1, 0.99);

        var reversed = transition.Step(SeasonThemeMode.Autumn, 0.1);
        Assert.Equal(SeasonThemeMode.Autumn, reversed.DisplayedSeason);
        Assert.False(reversed.DisplayedSeasonChanged);
        Assert.True(reversed.Opacity > midFade.Opacity);

        // Fade all the way out to Off (null).
        for (int i = 0; i < 20; i++)
        {
            transition.Step(null, 0.05);
        }
        Assert.Null(transition.DisplayedSeason);
        Assert.Equal(0.0, transition.Opacity, 6);

        // Re-enable to Spring -> starts fading in immediately from near 0.
        var reenabled = transition.Step(SeasonThemeMode.Spring, 0.05);
        Assert.Equal(SeasonThemeMode.Spring, reenabled.DisplayedSeason);
        Assert.True(reenabled.DisplayedSeasonChanged);
        Assert.InRange(reenabled.Opacity, 0.0, 0.2);

        for (int i = 0; i < 25; i++)
        {
            transition.Step(SeasonThemeMode.Spring, 0.05);
        }
        Assert.Equal(1.0, transition.Opacity, 6);
    }

    [Fact]
    public void TC074_SeasonTransition_IsFrameRateConsistent()
    {
        static double FadeOutOpacityAfter(int fps, double seconds)
        {
            var t = new SeasonTransition();
            t.Step(SeasonThemeMode.Spring, 1.0 / fps);
            var steps = (int)Math.Round(seconds * fps);
            for (int i = 0; i < steps; i++)
            {
                t.Step(SeasonThemeMode.Summer, 1.0 / fps);
            }
            return t.Opacity;
        }

        Assert.Equal(FadeOutOpacityAfter(30, 0.3), FadeOutOpacityAfter(120, 0.3), 6);
        Assert.Equal(FadeOutOpacityAfter(60, 0.3), FadeOutOpacityAfter(120, 0.3), 6);
    }

    [Fact]
    public void TC075_AppStateMigration_MigratesLegacyV1V2ToAutoAndPreservesV3ManualSeason()
    {
        // Legacy v2 save with fixed Winter season & visible House -> SeasonMode resets to Auto, House stays visible.
        File.WriteAllText(_statePath, """
        {
          "schemaVersion": 2,
          "house": { "isVisible": true, "positionX": 100, "positionY": 200 },
          "settings": { "seasonMode": "winter" }
        }
        """);

        var repo = new JsonStateRepository(_statePath);
        var v2State = repo.Load().State;
        Assert.True(AppStateMigration.ApplyStartupMigrations(v2State));
        Assert.Equal(AppState.CurrentSchemaVersion, v2State.SchemaVersion);
        Assert.Equal(SeasonThemeMode.Auto, v2State.Settings.SeasonMode);
        Assert.True(v2State.House.IsVisible);

        // Once on v3, a manual season choice is preserved across restarts.
        v2State.Settings.SeasonMode = SeasonThemeMode.Summer;
        repo.Save(v2State);
        var v3Loaded = repo.Load().State;
        Assert.False(AppStateMigration.ApplyStartupMigrations(v3Loaded));
        Assert.Equal(SeasonThemeMode.Summer, v3Loaded.Settings.SeasonMode);

        // Legacy v1 save with Off season & visible House -> hides items AND migrates SeasonMode to Auto.
        File.WriteAllText(_statePath, """
        {
          "schemaVersion": 1,
          "house": { "isVisible": true, "positionX": 100, "positionY": 200 },
          "settings": { "seasonMode": "off" }
        }
        """);
        var v1State = repo.Load().State;
        Assert.True(AppStateMigration.ApplyStartupMigrations(v1State));
        Assert.Equal(AppState.CurrentSchemaVersion, v1State.SchemaVersion);
        Assert.Equal(SeasonThemeMode.Auto, v1State.Settings.SeasonMode);
        Assert.False(v1State.House.IsVisible);
    }
}
