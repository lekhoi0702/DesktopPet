using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class BallLauncherTests : IDisposable
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 30, 8, 10, 0, TimeSpan.Zero);
    private static readonly WorkAreaRect WorkArea = new(0, 0, 1280, 720);
    private readonly string _tempDir;
    private readonly string _statePath;

    public BallLauncherTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetLauncherTests_" + Guid.NewGuid().ToString("N"));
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
    public void TC056_BallLauncher_DefaultPlacementAndDragClampingStayWithinWorkArea()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(5));
        var house = new PetHouseState();
        var tray = new PetFoodTrayState();
        var launcher = new PetBallLauncherState();

        engine.EnsureHousePlaced(house, WorkArea);
        engine.EnsureFoodTrayPlaced(tray, house, WorkArea);
        engine.EnsureBallLauncherPlaced(launcher, tray, house, WorkArea);

        Assert.InRange(launcher.PositionX, WorkArea.Left, WorkArea.Right - DesktopWorldEngine.BallLauncherWidthPx);
        Assert.Equal(WorkArea.Bottom - DesktopWorldEngine.BallLauncherHeightPx, launcher.PositionY, precision: 2);
        Assert.True(launcher.PositionX < tray.PositionX);

        // Moving outside work area clamps safely
        engine.MoveBallLauncher(launcher, -120, 9999, WorkArea);
        Assert.Equal(WorkArea.Left, launcher.PositionX);
        Assert.Equal(WorkArea.Bottom - DesktopWorldEngine.BallLauncherHeightPx, launcher.PositionY);
    }

    [Fact]
    public void TC057_FireBallFromLauncher_AimsIntoOpenDesktopAndPetCatchesForReward()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var engine = new DesktopWorldEngine(clock, care, new Random(11));

        // Launcher on right side aims LEFT into open desktop
        var rightLauncher = new PetBallLauncherState { PositionX = 950, PositionY = WorkArea.Bottom - DesktopWorldEngine.BallLauncherHeightPx };
        Assert.False(DesktopWorldEngine.IsBallLauncherFacingRight(rightLauncher, WorkArea));
        engine.FireBallFromLauncher(rightLauncher, WorkArea);
        Assert.True(engine.Ball.IsActive);
        Assert.True(engine.Ball.VelocityX < 0);
        Assert.True(engine.Ball.VelocityY < 0);

        // Launcher on left side aims RIGHT into open desktop
        var leftLauncher = new PetBallLauncherState { PositionX = 80, PositionY = WorkArea.Bottom - DesktopWorldEngine.BallLauncherHeightPx };
        Assert.True(DesktopWorldEngine.IsBallLauncherFacingRight(leftLauncher, WorkArea));
        engine.FireBallFromLauncher(leftLauncher, WorkArea);
        Assert.True(engine.Ball.IsActive);
        Assert.True(engine.Ball.VelocityX > 0);
        Assert.True(engine.Ball.VelocityY < 0);

        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Happiness = 50,
            Exp = 30,
            PositionX = 360,
            PositionY = floorY
        };

        bool caught = false;
        for (int i = 0; i < 200 && !caught; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            var summary = engine.Step([pet], 0.05, WorkArea);
            if (summary.BallCaughtByPetId == pet.Id && summary.BallRewardGranted)
            {
                caught = true;
            }
        }

        Assert.True(caught);
        Assert.Equal(65, pet.Happiness, precision: 2);
        Assert.Equal(42, pet.Exp);
    }

    [Fact]
    public void TC058_BallLauncher_PersistsPositionAndVisibilityInJsonState()
    {
        var repo = new JsonStateRepository(_statePath);
        var state = new AppState
        {
            BallLauncher = new PetBallLauncherState
            {
                IsVisible = false,
                PositionX = 412.5,
                PositionY = 620.0
            }
        };

        repo.Save(state);
        var loaded = repo.Load();

        Assert.False(loaded.State.BallLauncher.IsVisible);
        Assert.Equal(412.5, loaded.State.BallLauncher.PositionX, precision: 2);
        Assert.Equal(620.0, loaded.State.BallLauncher.PositionY, precision: 2);
    }
}
