using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class FoodTrayTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 29, 16, 15, 0, TimeSpan.Zero);
    private static readonly WorkAreaRect WorkArea = new(0, 0, 1280, 720);

    [Fact]
    public void TC046_GetFoodTraySprite_EmptyAndAllFourFoodsAreValidAndDistinct()
    {
        var empty = VectorSpriteCatalog.GetFoodTraySprite(null, 0, 0);
        Assert.True(empty.ViewBoxWidth > 0 && empty.ViewBoxHeight > 0);
        Assert.NotEmpty(empty.Shapes);

        var foodSprites = new List<VectorSprite>();
        foreach (var food in Enum.GetValues<FoodType>())
        {
            var f0 = VectorSpriteCatalog.GetFoodTraySprite(food, 3, 0);
            var f1 = VectorSpriteCatalog.GetFoodTraySprite(food, 3, 1);
            Assert.NotEmpty(f0.Shapes);
            Assert.False(empty.Shapes.SequenceEqual(f0.Shapes));
            Assert.False(f0.Shapes.SequenceEqual(f1.Shapes));
            foodSprites.Add(f0);
        }

        // All 4 filled food trays have distinct visuals
        Assert.False(foodSprites[0].Shapes.SequenceEqual(foodSprites[1].Shapes));
        Assert.False(foodSprites[1].Shapes.SequenceEqual(foodSprites[2].Shapes));
        Assert.False(foodSprites[2].Shapes.SequenceEqual(foodSprites[3].Shapes));
    }

    [Fact]
    public void TC047_HungryPet_AutomaticallyWalksToFilledFoodTrayAndEats()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var engine = new DesktopWorldEngine(clock, care, new Random(11));

        var tray = new PetFoodTrayState { IsVisible = true, PositionX = 500, PositionY = WorkArea.Bottom - DesktopWorldEngine.FoodTrayHeightPx };
        engine.RefillFoodTray(tray, FoodType.RiceBall);
        Assert.Equal(PetFoodTrayState.MaxServings, tray.ServingsRemaining);

        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Satiety = 40,
            Happiness = 50,
            Health = 100,
            Exp = 30,
            PositionX = 320,
            PositionY = floorY
        };

        for (int i = 0; i < 120 && tray.ServingsRemaining == PetFoodTrayState.MaxServings; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea, tray);
        }

        Assert.Equal(PetFoodTrayState.MaxServings - 1, tray.ServingsRemaining);
        Assert.Equal(75.0, pet.Satiety, precision: 2); // 40 + 35 (RiceBall)
        Assert.Equal(55.0, pet.Happiness, precision: 2); // 50 + 5
        Assert.Equal(40, pet.Exp); // 30 + 10
    }

    [Fact]
    public void TC048_DropPetOntoFoodTray_FeedsWhenFilledAndNotifiesWhenEmpty()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var engine = new DesktopWorldEngine(clock, care, new Random(12));

        var tray = new PetFoodTrayState { IsVisible = true, PositionX = 600, PositionY = WorkArea.Bottom - DesktopWorldEngine.FoodTrayHeightPx };
        engine.RefillFoodTray(tray, FoodType.FishTreat);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Satiety = 50,
            Happiness = 50,
            Exp = 30,
            PositionX = 200,
            PositionY = 300
        };

        // Drop onto filled tray -> eats immediately without falling/hurt
        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, tray.PositionX, tray.PositionY - 10, WorkArea);
        engine.EndDrag(pet, WorkArea, house: null, foodTray: tray);

        var rt = engine.GetOrCreateRuntime(pet);
        Assert.False(rt.IsFalling);
        Assert.Equal(PetAnimationState.Eat, rt.AnimationState);
        Assert.Equal(75.0, pet.Satiety, precision: 2); // 50 + 25
        Assert.Equal(2, tray.ServingsRemaining);

        // Empty the tray & drop again after cooldown -> notifies empty without mutating satiety
        tray.ServingsRemaining = 0;
        clock.Advance(TimeSpan.FromSeconds(5));
        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, tray.PositionX, tray.PositionY - 10, WorkArea);
        engine.EndDrag(pet, WorkArea, house: null, foodTray: tray);

        Assert.Equal(75.0, pet.Satiety, precision: 2);
        Assert.Contains("hết đồ ăn", rt.SpeechText ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TC049_JsonStateRepository_PersistsFoodTrayState()
    {
        var dir = Path.Combine(Path.GetTempPath(), "DesktopPetTray_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "state.json");
            var repo = new JsonStateRepository(path);
            var state = new AppState
            {
                FoodTray = new PetFoodTrayState
                {
                    IsVisible = true,
                    PositionX = 820,
                    PositionY = 640,
                    FoodType = FoodType.SweetCake,
                    ServingsRemaining = 2
                }
            };

            repo.Save(state);
            var loaded = repo.Load().State;

            Assert.True(loaded.FoodTray.IsVisible);
            Assert.Equal(820, loaded.FoodTray.PositionX);
            Assert.Equal(640, loaded.FoodTray.PositionY);
            Assert.Equal(FoodType.SweetCake, loaded.FoodTray.FoodType);
            Assert.Equal(2, loaded.FoodTray.ServingsRemaining);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }
}
