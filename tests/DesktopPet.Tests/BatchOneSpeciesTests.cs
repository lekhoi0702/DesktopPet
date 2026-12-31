using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class BatchOneSpeciesTests
{
    private readonly FakeClock _clock = new(DateTimeOffset.UtcNow);
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    [Theory]
    [InlineData(PetSpecies.Otter, "bubbles")]
    [InlineData(PetSpecies.RedPanda, "sparkle")]
    [InlineData(PetSpecies.Frog, "flight")]
    [InlineData(PetSpecies.Axolotl, "bubbles")]
    [InlineData(PetSpecies.Owl, "flight")]
    [InlineData(PetSpecies.Pepe, "tears")]
    public void NewSpeciesTriggerDistinctQuirksAndCompletePlaygroundRides(PetSpecies species, string expectedEffect)
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
        var babySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var pet = new PetEntity
        {
            Name = species.ToString(),
            Species = species,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 800,
            PositionY = Area.Bottom - babySize
        };

        var rt = engine.GetOrCreateRuntime(pet);
        engine.TriggerSpeciesQuirk(pet, rt);
        Assert.Equal(expectedEffect, rt.ActiveQuirkEffect);
        Assert.False(string.IsNullOrWhiteSpace(rt.SpeechText));

        rt.ActionLockRemainingSeconds = 0;
        Assert.True(engine.StartRide(Ride.Slide, [pet], Area));
        for (int i = 0; i < 900 && engine.CurrentRide != null; i++)
        {
            engine.Step([pet], 1d / 60, Area);
        }
        Assert.Null(engine.CurrentRide);
        Assert.False(rt.OnRide);
    }

    [Fact]
    public void RainWeatherDoesNotOpenUmbrellaForAnySpecies()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        var frog = new PetEntity { Species = PetSpecies.Frog, Stage = GrowthStage.Adult, PositionX = 300, PositionY = Area.Bottom - size };
        var otter = new PetEntity { Species = PetSpecies.Otter, Stage = GrowthStage.Adult, PositionX = 600, PositionY = Area.Bottom - size };

        engine.Sky = new Ambience(Night: false, Rain: true, Morning: false, Snow: false);
        engine.Step([frog, otter], 0.016, Area);

        Assert.False(engine.GetOrCreateRuntime(frog).UnderUmbrella);
        Assert.False(engine.GetOrCreateRuntime(otter).UnderUmbrella);
    }

    [Fact]
    public void OwlStaysCheerfullyAwakeAtNightWeatherReaction()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock));
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        var owl = new PetEntity { Species = PetSpecies.Owl, Stage = GrowthStage.Adult, PositionX = 400, PositionY = Area.Bottom - size };

        engine.Sky = new Ambience(Night: true, Rain: false, Morning: false, Snow: false);
        engine.UpdateLeisure([owl], Area, 10.0, visible: false);

        var rt = engine.GetOrCreateRuntime(owl);
        Assert.Equal(PetAnimationState.Happy, rt.AnimationState);
        Assert.Contains("Hú hú", rt.SpeechText);
    }

    [Fact]
    public void AllFiveNewSpeciesPersistCleanlyAcrossSaveAndReload()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var repo = new JsonStateRepository(path);
            var state = new AppState
            {
                Pets =
                [
                    new PetEntity { Name = "Rái Cá", Species = PetSpecies.Otter, Stage = GrowthStage.Adult, Exp = 600 },
                    new PetEntity { Name = "Gấu Đỏ", Species = PetSpecies.RedPanda, Stage = GrowthStage.Baby, Exp = 50 },
                    new PetEntity { Name = "Cốm", Species = PetSpecies.Frog, Stage = GrowthStage.Teen, Exp = 180 },
                    new PetEntity { Name = "Lottie", Species = PetSpecies.Axolotl, Stage = GrowthStage.Adult, Exp = 550 },
                    new PetEntity { Name = "Cú Nhỏ", Species = PetSpecies.Owl, Stage = GrowthStage.Adult, Exp = 700 }
                ]
            };

            repo.Save(state);
            var loaded = repo.Load().State;

            Assert.Equal(5, loaded.Pets.Count);
            Assert.Equal(
                [PetSpecies.Otter, PetSpecies.RedPanda, PetSpecies.Frog, PetSpecies.Axolotl, PetSpecies.Owl],
                loaded.Pets.Select(p => p.Species).ToArray());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }
    }

    [Fact]
    public void PepeCoexistsWithFrogUsesTearsQuirkAndSitsOnWindowLedge()
    {
        var engine = new DesktopWorldEngine(_clock, new PetCareService(_clock), new Random(7));
        var wardrobe = new WardrobeService();
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        var pepe = new PetEntity { Name = "Pepe", Species = PetSpecies.Pepe, Stage = GrowthStage.Adult, PositionX = 320, PositionY = Area.Bottom - size };
        var frog = new PetEntity { Name = "Cốm", Species = PetSpecies.Frog, Stage = GrowthStage.Adult, PositionX = 520, PositionY = Area.Bottom - size };

        Assert.False(DesktopWorldEngine.CanFly(PetSpecies.Pepe));
        Assert.Equal(WindowGesture.Sit, DesktopWorldEngine.RestGesture(PetSpecies.Pepe));
        Assert.Equal("pepe", DesktopPet.Core.Sprites.LifecycleSpritePathResolver.GetSpeciesFolder(PetSpecies.Pepe));
        Assert.Equal("frog", DesktopPet.Core.Sprites.LifecycleSpritePathResolver.GetSpeciesFolder(PetSpecies.Frog));

        var pepeRt = engine.GetOrCreateRuntime(pepe);
        var frogRt = engine.GetOrCreateRuntime(frog);
        engine.TriggerSpeciesQuirk(pepe, pepeRt);
        engine.TriggerSpeciesQuirk(frog, frogRt);

        Assert.Equal("tears", pepeRt.ActiveQuirkEffect);
        Assert.Equal("flight", frogRt.ActiveQuirkEffect);
        Assert.True(wardrobe.EquipOutfit(pepe, OutfitCatalog.PepeHeartShortsOutfitId).Succeeded);
        Assert.False(wardrobe.EquipOutfit(frog, OutfitCatalog.PepeHeartShortsOutfitId).Succeeded);
    }

    [Fact]
    public void PepeDefaultsToAdultSizeAcrossHatchedStagesAndSpawnsGrounded()
    {
        var adultSize = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        foreach (var stage in OutfitCatalog.AllLivingStages)
        {
            Assert.Equal(adultSize, DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, stage));
            var p = new PetEntity { Species = PetSpecies.Pepe, Stage = stage };
            Assert.Equal(adultSize, DesktopWorldEngine.GetPetSize(p));
        }
        Assert.Equal(DesktopWorldEngine.GetPetSize(GrowthStage.Egg), DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Egg));
        Assert.Equal(DesktopWorldEngine.GetPetSize(GrowthStage.Newborn), DesktopWorldEngine.GetPetSize(PetSpecies.Frog, GrowthStage.Newborn));

        var roster = new PetRosterService(_clock);
        var state = new AppState();
        var adopt = roster.Adopt(state, "Pepe", PetSpecies.Pepe, Area);
        Assert.True(adopt.Succeeded);
        Assert.NotNull(adopt.Pet);
        Assert.Equal(Area.Bottom - adultSize, adopt.Pet!.PositionY);
    }
}
