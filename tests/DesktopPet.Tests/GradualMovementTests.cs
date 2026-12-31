using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class GradualMovementTests
{
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 7, 15, 14, 0, 0, TimeSpan.Zero));
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    [Fact]
    public void WalkToHouseBedAndBathMovesGraduallyWithoutTeleporting()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(42));
        var house = new PetHouseState { IsVisible = true, PositionX = 1750, PositionY = Area.Bottom - DesktopWorldEngine.HouseHeightPx };
        var bed = new PetSleepBedState { IsVisible = true, PositionX = 1500, PositionY = Area.Bottom - DesktopWorldEngine.SleepBedHeightPx };
        var bath = new PetBathTubState { IsVisible = true, PositionX = 1200, PositionY = Area.Bottom - DesktopWorldEngine.BathTubHeightPx };
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);

        var pHouse = new PetEntity { Name = "A", Species = PetSpecies.Otter, Stage = GrowthStage.Adult, PositionX = 60, PositionY = Area.Bottom - size };
        var pBed = new PetEntity { Name = "B", Species = PetSpecies.RedPanda, Stage = GrowthStage.Adult, PositionX = 120, PositionY = Area.Bottom - size };
        var pBath = new PetEntity { Name = "C", Species = PetSpecies.Axolotl, Stage = GrowthStage.Adult, PositionX = 180, PositionY = Area.Bottom - size };
        PetEntity[] pets = [pHouse, pBed, pBath];

        Assert.True(engine.WalkPetToHouse(pHouse, house));
        Assert.True(engine.WalkPetToSleepBed(pBed, bed));
        Assert.True(engine.WalkPetToBathTub(pBath, bath));

        // Immediately after requesting, NONE of the pets should have teleported!
        Assert.False(pHouse.IsInHouse);
        Assert.False(pBed.IsOnSleepBed);
        Assert.False(engine.GetOrCreateRuntime(pBath).IsBathing);
        Assert.True(pHouse.PositionX < 100);
        Assert.True(pBed.PositionX < 150);
        Assert.True(pBath.PositionX < 200);

        bool bathReached = false;
        const double dt = 1.0 / 60.0;
        for (int f = 0; f < 1300; f++)
        {
            var prev = pets.Select(p => (p.PositionX, p.PositionY, p.IsInHouse)).ToArray();
            _clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step(pets, dt, Area, foodTray: null, bathTub: bath, sleepBed: bed, openWindows: [], house: house);

            for (int i = 0; i < pets.Length; i++)
            {
                if (pets[i].IsInHouse && !prev[i].IsInHouse) continue;
                var stepDist = Math.Sqrt(
                    Math.Pow(pets[i].PositionX - prev[i].PositionX, 2) +
                    Math.Pow(pets[i].PositionY - prev[i].PositionY, 2));
                Assert.True(stepDist <= 20.0, $"Pet {pets[i].Name} jumped {stepDist:F1}px in one frame!");
            }
            if (engine.GetOrCreateRuntime(pBath).IsBathing) bathReached = true;
        }

        Assert.True(pHouse.IsInHouse);
        Assert.True(pBed.IsOnSleepBed);
        Assert.True(bathReached);
    }

    [Fact]
    public void AutonomousRoamingWithWindowsAndAllItemsNeverTeleports()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(99));
        var house = new PetHouseState { IsVisible = true };
        var tray = new PetFoodTrayState { IsVisible = true };
        var bath = new PetBathTubState { IsVisible = true };
        var bed = new PetSleepBedState { IsVisible = true };
        engine.EnsureHousePlaced(house, Area);
        engine.EnsureFoodTrayPlaced(tray, house, Area);
        engine.EnsureSleepBedPlaced(bed, Area);
        engine.EnsureBathTubPlaced(bath, bed, Area);

        WindowPlatformRect[] windows = [new(240, 260, 720, 480), new(980, 320, 620, 420)];
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        PetEntity[] pets =
        [
            new() { Name = "Otter", Species = PetSpecies.Otter, Stage = GrowthStage.Baby, PositionX = 300, PositionY = Area.Bottom - size },
            new() { Name = "Frog", Species = PetSpecies.Frog, Stage = GrowthStage.Baby, PositionX = 700, PositionY = Area.Bottom - size },
            new() { Name = "Owl", Species = PetSpecies.Owl, Stage = GrowthStage.Baby, PositionX = 1100, PositionY = Area.Bottom - size }
        ];

        const double dt = 1.0 / 60.0;
        for (int f = 0; f < 3600; f++)
        {
            var prev = pets.Select(p => (p.PositionX, p.PositionY, p.IsInHouse, Falling: engine.GetOrCreateRuntime(p).IsFalling)).ToArray();
            _clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step(pets, dt, Area, tray, bath, bed, windows, activeSeason: SeasonThemeMode.Summer, house: house);

            for (int i = 0; i < pets.Length; i++)
            {
                if (pets[i].IsInHouse || prev[i].IsInHouse) continue;
                var dx = pets[i].PositionX - prev[i].PositionX;
                var dy = pets[i].PositionY - prev[i].PositionY;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                // Normal walking/quirk <= ~10px/frame; gravity fall <= ~28px/frame
                double limit = (prev[i].Falling || engine.GetOrCreateRuntime(pets[i]).IsFalling) ? 35.0 : 20.0;
                Assert.True(dist <= limit, $"Frame {f}: {pets[i].Name} jumped {dist:F1}px (limit {limit})!");
            }
        }
    }

    [Fact]
    public void PullingWindowOutFromUnderPerchedPetMakesItFallAndGetHurt()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(7));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var win = new WindowPlatformRect(200, 260, 500, 320);
        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Otter,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 350,
            PositionY = win.Top - size - 8
        };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, 350, win.Top - size - 8, Area);
        engine.EndDrag(pet, Area, openWindows: [win]);

        var rt = engine.GetOrCreateRuntime(pet);
        Assert.True(rt.IsPerchedOnWindow);

        // User pulls the window away horizontally so pet has nothing under its feet!
        var movedWin = new WindowPlatformRect(900, 260, 500, 320);
        engine.Step([pet], 1.0 / 60.0, Area, openWindows: [movedWin]);

        Assert.False(rt.IsPerchedOnWindow);
        Assert.True(rt.IsFalling);
        Assert.Equal(PetAnimationState.Dragged, rt.AnimationState);

        bool sawHurtOnLanding = false;
        for (int i = 0; i < 180; i++)
        {
            _clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pet], 1.0 / 60.0, Area, openWindows: [movedWin]);
            if (!rt.IsFalling && rt.AnimationState == PetAnimationState.Hurt)
            {
                sawHurtOnLanding = true;
                break;
            }
        }

        Assert.True(sawHurtOnLanding, "Expected pet to tumble and land in Hurt animation when window is pulled out.");
        Assert.Equal(Area.Bottom - size, pet.PositionY, precision: 1);
    }

    [Fact]
    public void IntentionalHopDownWhenPerchExpiresDoesNotHurtPet()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(7));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var win = new WindowPlatformRect(200, 260, 500, 320);
        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 350,
            PositionY = win.Top - size - 8
        };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, 350, win.Top - size - 8, Area);
        engine.EndDrag(pet, Area, openWindows: [win]);

        var rt = engine.GetOrCreateRuntime(pet);
        rt.PerchRemainingSeconds = 0.01;
        engine.Step([pet], 0.02, Area, openWindows: [win]);
        Assert.True(rt.IsFalling);

        for (int i = 0; i < 180 && rt.IsFalling; i++)
        {
            _clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pet], 1.0 / 60.0, Area, openWindows: [win]);
        }

        Assert.False(rt.IsFalling);
        Assert.NotEqual(PetAnimationState.Hurt, rt.AnimationState);
    }

    [Fact]
    public void PetNeverSleepsFloatingInMidAirAndWalksDownToGroundFirst()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(31));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var floorY = Area.Bottom - size;
        var pet = new PetEntity
        {
            Name = "Capy",
            Species = PetSpecies.Capybara,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 500,
            PositionY = 420 // high above the ground!
        };

        // Trigger nighttime nap while floating above ground
        engine.Sky = new Ambience(Night: true, Rain: false, Morning: false, Snow: false);
        engine.UpdateLeisure([pet], Area, 10.0, visible: false);

        var rt = engine.GetOrCreateRuntime(pet);
        Assert.Equal(PetDestinationKind.GroundSleep, rt.DestinationKind);
        Assert.NotEqual(PetAnimationState.Sleep, rt.AnimationState);

        bool sleptOnGround = false;
        const double dt = 1.0 / 60.0;
        for (int f = 0; f < 900; f++)
        {
            _clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step([pet], dt, Area);
            if (rt.AnimationState == PetAnimationState.Sleep)
            {
                Assert.True(pet.PositionY >= floorY - 2.0, $"Pet slept floating at Y={pet.PositionY:F1} (floorY={floorY:F1})!");
                sleptOnGround = true;
                break;
            }
        }

        Assert.True(sleptOnGround, "Expected pet to walk down to the ground and sleep there.");
    }

    [Fact]
    public void FlyingPetsCanFlyHighWhileGroundPetsStayGrounded()
    {
        Assert.True(DesktopWorldEngine.CanFly(PetSpecies.Bird));
        Assert.True(DesktopWorldEngine.CanFly(PetSpecies.Owl));
        Assert.True(DesktopWorldEngine.CanFly(PetSpecies.Dragon));
        Assert.False(DesktopWorldEngine.CanFly(PetSpecies.Cat));
        Assert.False(DesktopWorldEngine.CanFly(PetSpecies.Otter));
        Assert.False(DesktopWorldEngine.CanFly(PetSpecies.Frog));

        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(55));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var floorY = Area.Bottom - size;
        // High unreachable window (750px above floor)
        WindowPlatformRect[] highWindows = [new(300, 220, 600, 300)];
        var cat = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, PositionX = 450, PositionY = floorY };

        for (int f = 0; f < 1800; f++)
        {
            _clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([cat], 1.0 / 60.0, Area, openWindows: highWindows);
            Assert.True(cat.PositionY >= floorY - 45.0, $"Ground pet floated up to Y={cat.PositionY:F1} (floorY={floorY:F1})!");
            Assert.False(engine.GetOrCreateRuntime(cat).IsPerchedOnWindow);
        }
    }

    [Fact]
    public void GroundPetWalksUnderReachableWindowAndJumpClimbsInArc()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(12));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var floorY = Area.Bottom - size;
        // Low reachable window ~160px above floor
        var lowWin = new WindowPlatformRect(640, floorY - 120, 420, 220);
        var cat = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, PositionX = 420, PositionY = floorY };

        var rt = engine.GetOrCreateRuntime(cat);
        rt.DestinationKind = PetDestinationKind.WindowPerch;
        rt.DestinationWindow = lowWin;
        rt.DestinationX = lowWin.Left + 40;
        rt.DestinationY = lowWin.Top - size + 6.0;
        rt.DestinationTimeoutSeconds = 14.0;

        bool sawHorizontalApproach = false;
        bool sawJumpArc = false;
        for (int f = 0; f < 400 && !rt.IsPerchedOnWindow; f++)
        {
            _clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([cat], 1.0 / 60.0, Area, openWindows: [lowWin]);
            if (!rt.IsJumpClimbing && !rt.IsPerchedOnWindow)
            {
                // Must stay on ground while walking horizontally to the jump spot!
                Assert.True(cat.PositionY >= floorY - 45.0);
                if (cat.PositionX > 440) sawHorizontalApproach = true;
            }
            if (rt.IsJumpClimbing) sawJumpArc = true;
        }

        Assert.True(sawHorizontalApproach, "Expected ground pet to walk horizontally on ground first.");
        Assert.True(sawJumpArc, "Expected ground pet to launch a parabolic jump-climb arc.");
        Assert.True(rt.IsPerchedOnWindow, "Expected ground pet to land perched on the reachable low window.");
    }

    [Fact]
    public void WingedPetsSetIsFlyingWhileAirborneAndStopFlyingWhenLandedOrPerched()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(21));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var highWin = new WindowPlatformRect(400, 260, 500, 300);

        var bird = new PetEntity { Name = "Chíp", Species = PetSpecies.Bird, Stage = GrowthStage.Adult, PositionX = 500, PositionY = floorY };
        var rt = engine.GetOrCreateRuntime(bird);
        rt.DestinationKind = PetDestinationKind.WindowPerch;
        rt.DestinationWindow = highWin;
        rt.DestinationX = 560;
        rt.DestinationY = highWin.Top - size + 6.0;
        rt.DestinationTimeoutSeconds = 18.0;

        bool sawFlyingUp = false;
        for (int f = 0; f < 600 && !rt.IsPerchedOnWindow; f++)
        {
            _clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([bird], 1.0 / 60.0, Area, openWindows: [highWin]);
            if (!rt.IsPerchedOnWindow && bird.PositionY < floorY - 50)
            {
                Assert.True(rt.IsFlying, "Winged pet must be in IsFlying state (wing-flapping, not ground-running) while airborne!");
                Assert.Equal(0.0, rt.HopOffsetY, 3);
                sawFlyingUp = true;
            }
        }

        Assert.True(sawFlyingUp);
        Assert.True(rt.IsPerchedOnWindow);
        Assert.False(rt.IsFlying, "Once perched on window, pet should stop flying.");
    }
}
