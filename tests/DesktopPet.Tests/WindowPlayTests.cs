using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class WindowPlayTests
{
    private static readonly WorkAreaRect Area = new(0, 0, 1800, 1000);
    private static readonly WindowPlatformRect A = new(250, 440, 550, 380) { Id = 1, SampleMs = 1000 };
    private static readonly WindowPlatformRect B = new(820, 350, 550, 300) { Id = 2, SampleMs = 1000 };
    private readonly DesktopWorldEngine world;
    private readonly List<PetEntity> pets = [];

    public WindowPlayTests()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        world = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(12));
    }

    private PetEntity Drop(double x, double y = 354, PetSpecies species = PetSpecies.Cat,
        IReadOnlyList<WindowPlatformRect>? frames = null)
    {
        var p = new PetEntity { Stage = GrowthStage.Baby, Species = species, PositionX = x, PositionY = y };
        pets.Add(p);
        world.BeginDrag(p);
        world.UpdateDrag(p, x, y, Area);
        world.EndDrag(p, Area, allPets: pets, openWindows: frames ?? [A]);
        return p;
    }

    private PetRuntimeState State(PetEntity p) => world.GetOrCreateRuntime(p);
    private void Tick(int count, params WindowPlatformRect[] frames)
    {
        for (int i = 0; i < count; i++)
            world.Step(pets, 1.0 / 60, Area, openWindows: frames);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void MovesOncePerSampleAndIgnoresLookalike(int fps)
    {
        var p = Drop(390);
        var moved = A with { Left = 285, Top = 410, SampleMs = 1060 };
        for (int i = 0; i < fps / 5; i++)
            world.Step(pets, 1.0 / fps, Area, openWindows: [moved, A with { Id = 2 }]);
        Assert.Equal(425, p.PositionX);
        Assert.Equal(330, p.PositionY);
        Assert.Equal(WindowGesture.Balance, State(p).Gesture);
        Tick(12, moved with { Id = 2 });
        Assert.True(State(p).IsFalling);
        Assert.Null(State(p).Support);
    }

    [Fact]
    public void ResizeKeepsFeetOrReleasesButNeverTeleports()
    {
        var p = Drop(545);
        Tick(2, A with { Left = 315, Width = 485 });
        Assert.Equal(545, p.PositionX);
        Tick(1, A with { Width = 380 });
        Assert.Equal(536, p.PositionX);
        Tick(1, A with { Width = 210 });
        Assert.True(State(p).IsFalling);
        Assert.Equal(536, p.PositionX);
    }

    [Fact]
    public void FastPullDropsGroundPetButBirdFlies()
    {
        var cat = Drop(315);
        var bird = Drop(555, species: PetSpecies.Bird);
        Tick(1, A with { Left = 590, SampleMs = 1032 });
        Assert.True(State(cat).IsFalling);
        Assert.True(State(bird).IsFlying);
        Assert.False(State(bird).IsFalling);
    }

    [Fact]
    public void FrontWindowMasksOnlyCoveredSection()
    {
        var block = new WindowPlatformRect(0, 0, 460, 900) { Id = 9, OccluderOnly = true };
        var occluded = Drop(290, frames: [block, A]);
        var visible = Drop(540, frames: [block, A]);
        Assert.False(State(occluded).IsPerchedOnWindow);
        Assert.True(State(visible).IsPerchedOnWindow);
        Tick(1, block with { Width = 1600 }, A);
        Assert.False(State(visible).IsPerchedOnWindow);
    }

    [Theory]
    [InlineData(207)]
    [InlineData(757)]
    public void ClimbBothCornersAndPreserveClothes(int x)
    {
        var p = Drop(x, 595);
        p.OutfitId = "astronomer";
        Assert.True(State(p).IsClimbingEdge);
        Tick(160, A);
        Assert.False(State(p).IsClimbingEdge);
        Assert.True(State(p).IsPerchedOnWindow);
        Assert.Equal(360, p.PositionY);
        Assert.Equal("astronomer", p.OutfitId);
    }

    [Fact]
    public void BlockedSideAndMissingWindowReleaseClimber()
    {
        var p = Drop(207, 595);
        Tick(3, A);
        Tick(1, new WindowPlatformRect(0, 490, 240, 220) { Id = 3 }, A);
        Assert.False(State(p).IsClimbingEdge);
        Assert.True(State(p).IsFalling);
        var other = Drop(757, 595);
        world.Step(pets, .02, Area);
        Assert.False(State(other).IsClimbingEdge);
        Assert.Null(State(other).DestinationWindow);
        Assert.Equal(WindowGesture.None, State(other).Gesture);
    }

    [Fact]
    public void CursorNearTitleMakesPetYieldAndDragInterrupts()
    {
        var p = Drop(400);
        world.WindowCursor = (416, 450);
        Tick(10, A);
        Assert.Equal(WindowGesture.Yield, State(p).Gesture);
        Assert.True(p.PositionX > 410);
        world.BeginDrag(p);
        Assert.Null(State(p).Support);
        Assert.Equal(WindowGesture.None, State(p).Gesture);
    }

    [Fact]
    public void SpeciesRestWithoutChangingHealthOrSleep()
    {
        foreach (var species in Enum.GetValues<PetSpecies>())
        {
            pets.Clear();
            var dropY = A.Top - DesktopWorldEngine.GetPetSize(species, GrowthStage.Baby);
            var p = Drop(400, dropY, species: species);
            var health = p.Health;
            Tick(72, A);
            Assert.Equal(DesktopWorldEngine.RestGesture(species), State(p).Gesture);
            Assert.False(p.IsOnSleepBed);
            Assert.Equal(health, p.Health);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NeighborsSitAndFollowWithoutSharingLanding(bool reverse)
    {
        var first = Drop(450);
        var second = Drop(546);
        if (reverse) pets.Reverse();
        Tick(50, A, B);
        Assert.Equal(WindowGesture.Sit, State(first).Gesture);
        Assert.Equal(WindowGesture.Sit, State(second).Gesture);
        var leader = State(second);
        leader.DestinationWindow = B;
        leader.DestinationKind = PetDestinationKind.WindowPerch;
        leader.DestinationX = B.Left + 8;
        leader.DestinationY = B.Top - 80;
        leader.DestinationTimeoutSeconds = 10;
        Tick(1, A, B);
        Assert.Equal(B.Id, State(first).DestinationWindow?.Id);
        Assert.True(State(first).DestinationX >= leader.DestinationX + 86);
        Tick(310, A, B);
        Assert.Equal(B.Id, State(first).Support?.Id);
        Assert.Equal(B.Id, State(second).Support?.Id);
        Assert.True(Math.Abs(first.PositionX - second.PositionX) >= 86);
    }

    [Fact]
    public void MidairWindowReplacementCancelsLanding()
    {
        var p = Drop(700);
        var rt = State(p);
        rt.DestinationWindow = B;
        rt.DestinationKind = PetDestinationKind.WindowPerch;
        rt.DestinationX = B.Left + 8;
        rt.DestinationY = B.Top - 80;
        rt.DestinationTimeoutSeconds = 10;
        Tick(8, A, B);
        Assert.True(rt.IsJumpClimbing);
        Tick(1, A, B with { Id = 15 });
        Assert.False(rt.IsJumpClimbing);
        Assert.Null(rt.DestinationWindow);
        Assert.True(rt.IsFalling);
    }

    [Fact]
    public void BirdGlidesAwayFromHighWindowWithoutSnappingToRoamBand()
    {
        var p = Drop(400, 50, PetSpecies.Bird, [A with { Top = 136 }]);
        Assert.True(State(p).IsPerchedOnWindow);
        for (int i = 0; i < 25; i++)
        {
            var before = p.PositionY;
            Tick(1);
            Assert.InRange(Math.Abs(p.PositionY - before), 0, 3);
            Assert.True(State(p).IsFlying);
        }
    }

    [Fact]
    public void CareActionInterruptsClimb()
    {
        var p = Drop(207, 595);
        Assert.True(State(p).IsClimbingEdge);
        Assert.True(world.WalkPetToSleepBed(p, new PetSleepBedState { IsVisible = true }));
        Assert.False(State(p).IsClimbingEdge);
        Assert.Null(State(p).DestinationWindow);
        Assert.Equal(PetDestinationKind.SleepBed, State(p).DestinationKind);
    }

    [Fact]
    public void TooLittleHeadroomDoesNotStack()
    {
        var low = A with { Top = 108 };
        var p = Drop(400, 22, frames: [low]);
        Assert.True(State(p).IsPerchedOnWindow);
        var rider = Drop(400, 22, frames: [low]);
        Assert.Null(State(rider).StackedOnPetId);
        Assert.False(State(rider).IsPerchedOnWindow);
    }

    [Fact]
    public void StackMovesWithWindowAndReleasesAtCeiling()
    {
        var host = Drop(350);
        var rider = Drop(350);
        Assert.Equal(host.Id, State(rider).StackedOnPetId);
        Tick(2, A with { Left = 270 });
        Assert.Equal(host.PositionX, rider.PositionX);
        Assert.True(rider.PositionY < host.PositionY);
        for (int i = 1; i <= 16; i++) Tick(1, A with { Top = 440 - i * 20 });
        Assert.Null(State(rider).StackedOnPetId);
        Assert.True(rider.PositionY >= 0);
    }
}
