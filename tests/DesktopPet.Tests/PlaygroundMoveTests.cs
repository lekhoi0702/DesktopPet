using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class PlaygroundMoveTests
{
    private readonly FakeClock _clock = new(DateTimeOffset.UtcNow);
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    [Theory]
    [InlineData(Ride.Swing)]
    [InlineData(Ride.Slide)]
    [InlineData(Ride.Seesaw)]
    public void MovingToyClampsWithinWorkAreaAndStopsActiveRide(Ride kind)
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
        var playground = new PlaygroundState();
        engine.EnsurePlaygroundPlaced(playground, Area);

        var babySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        PetEntity[] pets =
        [
            new() { Stage = GrowthStage.Baby, PositionX = 600, PositionY = Area.Bottom - babySize },
            new() { Stage = GrowthStage.Baby, PositionX = 720, PositionY = Area.Bottom - babySize }
        ];
        Assert.True(engine.StartRide(kind, pets, Area));
        Assert.NotNull(engine.Occupant(kind));

        engine.MovePlaygroundToy(playground, kind, 2500, -100, Area);
        Assert.Null(engine.Occupant(kind));

        var bounds = engine.GetToyBounds(kind, Area);
        Assert.InRange(bounds.Left, Area.Left, Area.Right - bounds.Width);
        Assert.InRange(bounds.Top, Area.Top, Area.Bottom - bounds.Height);
        Assert.Equal(Area.Right - bounds.Width, bounds.Left, 3);
        Assert.Equal(Area.Top, bounds.Top, 3);
    }

    [Fact]
    public void MovedToyAcceptsDropAndRunsRideAtNewPosition()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
        var playground = new PlaygroundState();
        engine.EnsurePlaygroundPlaced(playground, Area);

        // Move slide to the upper-left area of the desktop
        engine.MovePlaygroundToy(playground, Ride.Slide, 220, 420, Area);
        var bounds = engine.GetToyBounds(Ride.Slide, Area);

        var babySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var pet = new PetEntity
        {
            Stage = GrowthStage.Baby,
            PositionX = bounds.CenterX - babySize / 2,
            PositionY = bounds.BottomY - babySize
        };

        engine.BeginDrag(pet);
        Assert.True(engine.DropOnToy(pet, [pet], Area));
        Assert.Equal(Ride.Slide, engine.Occupant(Ride.Slide)?.Kind);

        for (int i = 0; i < 600 && engine.Occupant(Ride.Slide) != null; i++)
        {
            engine.Step([pet], 1d / 60, Area);
            Assert.InRange(pet.PositionX, 80, 560);
        }

        Assert.Null(engine.Occupant(Ride.Slide));
        Assert.False(engine.GetOrCreateRuntime(pet).OnRide);
    }

    [Fact]
    public void MovingSlideFarAwayAllowsAllThreeToysAtOnce()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
        var playground = new PlaygroundState();
        engine.EnsurePlaygroundPlaced(playground, Area);
        engine.MovePlaygroundToy(playground, Ride.Slide, 120, Area.Bottom - PlaySession.ToyHeight(Area), Area);

        var babySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        PetEntity[] pets =
        [
            new() { Stage = GrowthStage.Baby, PositionX = 160, PositionY = Area.Bottom - babySize },
            new() { Stage = GrowthStage.Baby, PositionX = 760, PositionY = Area.Bottom - babySize },
            new() { Stage = GrowthStage.Baby, PositionX = 1060, PositionY = Area.Bottom - babySize },
            new() { Stage = GrowthStage.Baby, PositionX = 1140, PositionY = Area.Bottom - babySize }
        ];

        Assert.True(engine.StartRide(Ride.Swing, pets, Area));
        Assert.True(engine.StartRide(Ride.Seesaw, pets, Area));
        Assert.True(engine.StartRide(Ride.Slide, pets, Area));
    }

    [Fact]
    public void PlaygroundPositionsPersistAcrossSaveAndResetRestoresDefaults()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var repo = new JsonStateRepository(path);
            var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
            var state = new AppState();
            engine.EnsurePlaygroundPlaced(state.Playground, Area);
            engine.MovePlaygroundToy(state.Playground, Ride.Swing, 180, 520, Area);
            engine.MovePlaygroundToy(state.Playground, Ride.Slide, 460, 620, Area);
            engine.MovePlaygroundToy(state.Playground, Ride.Seesaw, 1320, 740, Area);

            repo.Save(state);
            var reloaded = repo.Load().State;
            Assert.Equal(180, reloaded.Playground.Swing.PositionX, 3);
            Assert.Equal(520, reloaded.Playground.Swing.PositionY, 3);
            Assert.Equal(460, reloaded.Playground.Slide.PositionX, 3);
            Assert.Equal(620, reloaded.Playground.Slide.PositionY, 3);
            Assert.Equal(1320, reloaded.Playground.Seesaw.PositionX, 3);
            Assert.Equal(740, reloaded.Playground.Seesaw.PositionY, 3);

            engine.ResetPlaygroundLayout(reloaded.Playground, Area);
            var (defX, defY) = PlaySession.DefaultPosition(Ride.Swing, Area);
            Assert.Equal(defX, reloaded.Playground.Swing.PositionX, 3);
            Assert.Equal(defY, reloaded.Playground.Swing.PositionY, 3);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }
    }
}
