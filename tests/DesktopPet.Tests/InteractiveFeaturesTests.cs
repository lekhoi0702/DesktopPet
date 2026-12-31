using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class InteractiveFeaturesTests : IDisposable
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 30, 8, 30, 0, TimeSpan.Zero);
    private static readonly WorkAreaRect WorkArea = new(0, 0, 1280, 720);
    private readonly string _tempDir;
    private readonly string _statePath;

    public InteractiveFeaturesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetCR020_" + Guid.NewGuid().ToString("N"));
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
    public void TC059_PassiveGrowth_HealthyPetGainsExpAndEvolvesAutomaticallyOverTime()
    {
        var sim = new PetSimulationService();
        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            Exp = 30,
            Satiety = 95,
            Happiness = 95,
            Health = 100,
            IsAlive = true,
            IsSick = false,
            CreatedAtUtc = BaseTime,
            LastUpdatedAtUtc = BaseTime
        };

        // 2 hours = 120 minutes => +120 EXP => 150 EXP => auto-evolves to Teen!
        sim.SimulateElapsed(pet, BaseTime.AddHours(2));
        Assert.Equal(150, pet.Exp);
        Assert.Equal(GrowthStage.Teen, pet.Stage);

        // Keep satiety healthy and simulate 4h10m more => +250 EXP => 400 EXP => auto-evolves to Adult!
        pet.Satiety = 95;
        pet.Happiness = 95;
        sim.SimulateElapsed(pet, BaseTime.AddHours(6).AddMinutes(10));
        Assert.Equal(400, pet.Exp);
        Assert.Equal(GrowthStage.Adult, pet.Stage);

        // Sick pet does NOT gain passive EXP
        var sickPet = new PetEntity
        {
            Name = "SickCat",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            Exp = 30,
            Satiety = 80,
            Happiness = 80,
            Health = 80,
            IsSick = true,
            IsAlive = true,
            CreatedAtUtc = BaseTime,
            LastUpdatedAtUtc = BaseTime
        };
        sim.SimulateElapsed(sickPet, BaseTime.AddHours(1));
        Assert.Equal(30, sickPet.Exp);
        Assert.Equal(GrowthStage.Baby, sickPet.Stage);
    }

    [Fact]
    public void TC060_MochiStack_DropPetOntoHostRidesSmoothlyAndUnstacksCleanly()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(3));
        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var host = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, Happiness = 50, Exp = 30, PositionX = 400, PositionY = floorY };
        var rider = new PetEntity { Name = "Bông", Species = PetSpecies.Dog, Stage = GrowthStage.Baby, IsAlive = true, Happiness = 50, Exp = 30, PositionX = 405, PositionY = floorY - 30 };

        engine.BeginDrag(rider);
        engine.UpdateDrag(rider, host.PositionX + 4, host.PositionY - 10, WorkArea);
        engine.EndDrag(rider, WorkArea, allPets: [host, rider]);

        var riderRt = engine.GetOrCreateRuntime(rider);
        Assert.Equal(host.Id, riderRt.StackedOnPetId);
        Assert.True(rider.PositionY < host.PositionY);
        Assert.Equal(54, rider.Happiness, precision: 2);
        Assert.Equal(33, rider.Exp);

        // When host moves, rider follows on top
        host.PositionX = 520;
        engine.Step([host, rider], 0.05, WorkArea);
        Assert.Equal(host.PositionX, rider.PositionX, precision: 1);
        Assert.True(rider.PositionY < host.PositionY);

        // Dragging host unstacks rider gently
        engine.BeginDrag(host, [host, rider], WorkArea);
        Assert.Null(riderRt.StackedOnPetId);
    }

    [Fact]
    public void TC060B_MochiStack_RidersSitOnHostCrownWithoutOverlappingFaceAcrossStagesAndOutfits()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(11));

        // 1) Adult on Adult: rider's feet must sit at host's head crown (~9% from top), never down on host's face (~46%)
        var adultSize = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        var floorY = WorkArea.Bottom - adultSize;
        var hostAdult = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Adult, IsAlive = true, PositionX = 400, PositionY = floorY };
        var riderAdult = new PetEntity { Name = "Bông", Species = PetSpecies.Dog, Stage = GrowthStage.Adult, IsAlive = true, PositionX = 400, PositionY = floorY - adultSize };

        Assert.True(engine.TryStackPetOnHost(riderAdult, hostAdult, [hostAdult, riderAdult]));
        var riderFootY = riderAdult.PositionY + adultSize * DesktopWorldEngine.GetStackFootRatio(riderAdult);
        var expectedCrownY = hostAdult.PositionY + adultSize * DesktopWorldEngine.GetStackCrownRatio(hostAdult);
        Assert.Equal(expectedCrownY, riderFootY, precision: 2);
        // Must sit strictly above upper 15% of host sprite (head crown, completely clear of face/eyes)
        Assert.True(riderFootY <= hostAdult.PositionY + adultSize * 0.15);

        // 2) 4-pet mixed tower including dressed pet: strictly ascending, zero overlap on faces
        var dressedCat = new PetEntity { Name = "Sao", Species = PetSpecies.Cat, Stage = GrowthStage.Adult, OutfitId = OutfitCatalog.AstronomerOutfitId, IsAlive = true, PositionX = 600, PositionY = floorY };
        var teenFox = new PetEntity { Name = "Cáo", Species = PetSpecies.Fox, Stage = GrowthStage.Teen, IsAlive = true, PositionX = 600, PositionY = floorY - 110 };
        var babyCat = new PetEntity { Name = "Bé", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 600, PositionY = floorY - 210 };
        var newbornSlime = new PetEntity { Name = "Nhỏ", Species = PetSpecies.Slime, Stage = GrowthStage.Newborn, IsAlive = true, PositionX = 600, PositionY = floorY - 280 };
        var tower = new[] { dressedCat, teenFox, babyCat, newbornSlime };

        Assert.True(engine.TryStackPetOnHost(teenFox, dressedCat, tower));
        Assert.True(engine.TryStackPetOnHost(babyCat, dressedCat, tower));
        Assert.True(engine.TryStackPetOnHost(newbornSlime, dressedCat, tower));

        engine.Step(tower, 0.05, WorkArea);

        Assert.True(teenFox.PositionY < dressedCat.PositionY);
        Assert.True(babyCat.PositionY < teenFox.PositionY);
        Assert.True(newbornSlime.PositionY < babyCat.PositionY);

        // Verify dressed host crown clears beret/head (~6% from top)
        var foxFootY = teenFox.PositionY + DesktopWorldEngine.GetPetSize(teenFox.Stage) * DesktopWorldEngine.GetStackFootRatio(teenFox);
        Assert.True(foxFootY <= dressedCat.PositionY + adultSize * 0.10);

        // Verify Baby host wearing the new full-height default polo uniform also clears ears/head (~6% from top)
        var babySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var babyHost = new PetEntity { Name = "Bé Mèo", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 800, PositionY = WorkArea.Bottom - babySize };
        var babyRider = new PetEntity { Name = "Bé Cún", Species = PetSpecies.Dog, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 800, PositionY = WorkArea.Bottom - babySize * 2 };
        Assert.True(engine.TryStackPetOnHost(babyRider, babyHost, [babyHost, babyRider]));
        var babyRiderFootY = babyRider.PositionY + babySize * DesktopWorldEngine.GetStackFootRatio(babyRider);
        Assert.True(babyRiderFootY <= babyHost.PositionY + babySize * 0.10);
    }

    [Fact]
    public void TC061_WindowPerching_PetLandsOnOpenWindowAndDropsWhenWindowCloses()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var win = new WindowPlatformRect(200, 260, 500, 300);

        var pet = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 350, PositionY = win.Top - size - 10 };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, 350, win.Top - size - 8, WorkArea);
        engine.EndDrag(pet, WorkArea, openWindows: [win]);

        var rt = engine.GetOrCreateRuntime(pet);
        Assert.True(rt.IsPerchedOnWindow);
        Assert.InRange(pet.PositionY, win.Top - size, win.Top - size + 10);

        // Step while window stays open -> remains perched
        engine.Step([pet], 0.1, WorkArea, openWindows: [win]);
        Assert.True(rt.IsPerchedOnWindow);

        // Window closes -> pet drops gently back down to taskbar floor
        for (int i = 0; i < 60; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea, openWindows: []);
        }
        Assert.False(rt.IsPerchedOnWindow);
        Assert.Equal(WorkArea.Bottom - size, pet.PositionY, precision: 1);
    }

    [Fact]
    public void TC062_LaserPointer_HealthyPetChasesAndEarnsRewardOnCatch()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var pet = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, Happiness = 50, Exp = 30, PositionX = 200, PositionY = floorY };

        engine.SetLaserActive(true);
        engine.UpdateLaserPosition(420, floorY + 40);

        for (int i = 0; i < 60; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea);
        }

        Assert.True(pet.PositionX + DesktopWorldEngine.GetPetSize(GrowthStage.Baby) / 2.0 > 360);
        Assert.Equal(55, pet.Happiness, precision: 2);
        Assert.Equal(34, pet.Exp);
    }

    [Fact]
    public void TC063_SpeciesQuirks_TriggerDistinctSignatureEffectsPerSpecies()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(2));

        var dragon = new PetEntity { Name = "Rồng", Species = PetSpecies.Dragon, Stage = GrowthStage.Baby, IsAlive = true };
        var capy = new PetEntity { Name = "Capy", Species = PetSpecies.Capybara, Stage = GrowthStage.Baby, IsAlive = true };
        var bird = new PetEntity { Name = "Chíp", Species = PetSpecies.Bird, Stage = GrowthStage.Baby, IsAlive = true };

        var dRt = engine.GetOrCreateRuntime(dragon);
        var cRt = engine.GetOrCreateRuntime(capy);
        var bRt = engine.GetOrCreateRuntime(bird);

        engine.TriggerSpeciesQuirk(dragon, dRt);
        engine.TriggerSpeciesQuirk(capy, cRt);
        engine.TriggerSpeciesQuirk(bird, bRt);

        Assert.Equal("fire", dRt.ActiveQuirkEffect);
        Assert.Equal("zen", cRt.ActiveQuirkEffect);
        Assert.Equal("flight", bRt.ActiveQuirkEffect);
    }

    [Fact]
    public void TC064_RenamePet_ValidatesInputAndUpdatesName()
    {
        var clock = new FakeClock(BaseTime);
        var roster = new PetRosterService(clock);
        var state = new AppState();
        var adopted = roster.Adopt(state, "Mochi", PetSpecies.Cat, WorkArea).Pet!;

        Assert.False(roster.RenamePet(state, adopted.Id, "   ").Succeeded);
        Assert.False(roster.RenamePet(state, adopted.Id, new string('A', 30)).Succeeded);

        var ok = roster.RenamePet(state, adopted.Id, "  Bánh Mì  ");
        Assert.True(ok.Succeeded);
        Assert.Equal("Bánh Mì", adopted.Name);
    }

    [Fact]
    public void TC065_BubbleBath_DropPetSoaksInBubblesAndGrantsStatsThenExits()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(4));
        var bed = new PetSleepBedState { IsVisible = true };
        var tub = new PetBathTubState { IsVisible = true };
        engine.EnsureSleepBedPlaced(bed, WorkArea);
        engine.EnsureBathTubPlaced(tub, bed, WorkArea);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Happiness = 50,
            Health = 70,
            Exp = 30
        };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, tub.PositionX + 10, tub.PositionY + 10, WorkArea);
        engine.EndDrag(pet, WorkArea, bathTub: tub);

        var rt = engine.GetOrCreateRuntime(pet);
        Assert.True(rt.IsBathing);
        Assert.Equal("bubbles", rt.ActiveQuirkEffect);
        Assert.Equal(68, pet.Happiness, precision: 2);
        Assert.Equal(85, pet.Health, precision: 2);
        Assert.Equal(38, pet.Exp);

        // Step 5 seconds -> finishes bath cleanly
        for (int i = 0; i < 100; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea, bathTub: tub);
        }
        Assert.False(rt.IsBathing);
    }

    [Fact]
    public void TC066_SleepBed_DropPetNapsWithBoostedRecoveryAndWakesOnClick()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(6));
        var sim = new PetSimulationService();
        var bed = new PetSleepBedState { IsVisible = true };
        engine.EnsureSleepBedPlaced(bed, WorkArea);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Satiety = 70,
            Happiness = 70,
            Health = 80,
            CreatedAtUtc = BaseTime,
            LastUpdatedAtUtc = BaseTime
        };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, bed.PositionX + 10, bed.PositionY + 10, WorkArea);
        engine.EndDrag(pet, WorkArea, sleepBed: bed);

        Assert.True(pet.IsOnSleepBed);
        Assert.Equal(PetAnimationState.Sleep, engine.GetOrCreateRuntime(pet).AnimationState);

        // Recovery on the bed is 3 HP/h for 90 minutes, then 3.45 HP/h.
        sim.SimulateElapsed(pet, BaseTime.AddHours(2));
        Assert.Equal(67.0, pet.Happiness, precision: 2);
        Assert.Equal(86.225, pet.Health, precision: 3);

        // Click bed wakes pets up
        var woken = engine.WakePetsFromBed([pet], WorkArea);
        Assert.Equal(1, woken);
        Assert.False(pet.IsOnSleepBed);
    }

    [Fact]
    public void TC067_JsonPersistence_RoundTripsBathTubAndSleepBed()
    {
        var repo = new JsonStateRepository(_statePath);
        var state = new AppState
        {
            BathTub = new PetBathTubState { IsVisible = false, PositionX = 180.5, PositionY = 610 },
            SleepBed = new PetSleepBedState { IsVisible = true, PositionX = 35.0, PositionY = 620 }
        };

        repo.Save(state);
        var loaded = repo.Load().State;

        Assert.False(loaded.BathTub.IsVisible);
        Assert.Equal(180.5, loaded.BathTub.PositionX, precision: 2);
        Assert.True(loaded.SleepBed.IsVisible);
        Assert.Equal(35.0, loaded.SleepBed.PositionX, precision: 2);
    }

    [Fact]
    public void LegacyWindowToggleIsIgnoredAndRemovedOnSave()
    {
        var repo = new JsonStateRepository(_statePath);
        repo.Save(new AppState());
        File.WriteAllText(_statePath, """
            { "settings": { "windowPerchingEnabled": false, "weatherEnabled": false } }
            """);
        var state = repo.Load().State;
        Assert.False(state.Settings.WeatherEnabled);
        repo.Save(state);
        Assert.DoesNotContain("windowPerchingEnabled", File.ReadAllText(_statePath), StringComparison.OrdinalIgnoreCase);
    }
}
