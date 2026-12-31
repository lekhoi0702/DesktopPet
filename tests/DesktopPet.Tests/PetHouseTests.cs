using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PetHouseTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 29, 16, 10, 0, TimeSpan.Zero);
    private static readonly WorkAreaRect WorkArea = new(0, 0, 1280, 720);

    [Fact]
    public void TC042_GetHouseSprite_EmptyAndOccupiedFramesAreValidAndDistinct()
    {
        var empty0 = VectorSpriteCatalog.GetHouseSprite(isOccupied: false, frameIndex: 0);
        var occupied0 = VectorSpriteCatalog.GetHouseSprite(isOccupied: true, frameIndex: 0);
        var occupied1 = VectorSpriteCatalog.GetHouseSprite(isOccupied: true, frameIndex: 1);

        Assert.True(empty0.ViewBoxWidth > 0 && empty0.ViewBoxHeight > 0);
        Assert.NotEmpty(empty0.Shapes);
        Assert.NotEmpty(occupied0.Shapes);
        Assert.NotEmpty(occupied1.Shapes);
        Assert.False(empty0.Shapes.SequenceEqual(occupied0.Shapes));
        Assert.False(occupied0.Shapes.SequenceEqual(occupied1.Shapes));
    }

    [Fact]
    public void TC043_DragPetOntoHouse_EntersHouseAndCanBeCalledBackOut()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(5));
        var house = new PetHouseState { IsVisible = true };
        engine.EnsureHousePlaced(house, WorkArea);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 200,
            PositionY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby)
        };

        // Drag pet directly onto the house center
        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, house.PositionX + 20, house.PositionY + 20, WorkArea);
        engine.EndDrag(pet, WorkArea, house);

        Assert.True(pet.IsInHouse);
        var rt = engine.GetOrCreateRuntime(pet);
        Assert.False(rt.IsFalling);
        Assert.NotEqual(PetAnimationState.Hurt, rt.AnimationState);

        // Call pets out of the house
        int called = engine.CallPetsFromHouse([pet], house, WorkArea);
        Assert.Equal(1, called);
        Assert.False(pet.IsInHouse);
        Assert.Equal("Chào ngày mới! ♥", rt.SpeechText);
    }

    [Fact]
    public void TC044_PetInHouse_GetsCozyRestBonusInSimulation()
    {
        var sim = new PetSimulationService();
        var petInHouse = new PetEntity
        {
            Name = "Cozy",
            Species = PetSpecies.Dog,
            Stage = GrowthStage.Baby,
            Satiety = 70,
            Happiness = 80,
            Health = 80,
            IsAlive = true,
            IsSick = false,
            IsInHouse = true,
            CreatedAtUtc = BaseTime,
            LastUpdatedAtUtc = BaseTime
        };

        sim.SimulateElapsed(petInHouse, BaseTime.AddHours(2));

        // Happiness decays at half speed (-1.5/h * 2h = -3.0 => 77.0)
        Assert.Equal(77.0, petInHouse.Happiness, precision: 2);
        // 90 minutes at 4 HP/h followed by 30 minutes at 4.6 HP/h.
        Assert.Equal(88.3, petInHouse.Health, precision: 2);
    }

    [Fact]
    public void TC045_JsonStateRepository_PersistsHouseAndIsInHouse()
    {
        var dir = Path.Combine(Path.GetTempPath(), "DesktopPetHouse_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "state.json");
            var repo = new JsonStateRepository(path);
            var state = new AppState
            {
                House = new PetHouseState { IsVisible = true, PositionX = 950, PositionY = 580 },
                Pets =
                [
                    new PetEntity
                    {
                        Name = "Mochi",
                        Species = PetSpecies.Cat,
                        Stage = GrowthStage.Baby,
                        IsAlive = true,
                        IsInHouse = true,
                        CreatedAtUtc = BaseTime,
                        LastUpdatedAtUtc = BaseTime
                    }
                ]
            };

            repo.Save(state);
            var loaded = repo.Load().State;

            Assert.True(loaded.House.IsVisible);
            Assert.Equal(950, loaded.House.PositionX);
            Assert.Equal(580, loaded.House.PositionY);
            Assert.True(Assert.Single(loaded.Pets).IsInHouse);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }
}
