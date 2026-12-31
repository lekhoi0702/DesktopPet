using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class BirdSpeciesTests
{
    [Fact]
    public void TC050_Adopt_BirdSpecies_SpawnsDirectlyAsNewborn()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 16, 20, 0, TimeSpan.Zero));
        var roster = new PetRosterService(clock);
        var state = new AppState();

        var res = roster.Adopt(state, "Chíp", PetSpecies.Bird, new WorkAreaRect(0, 0, 1280, 720));

        Assert.True(res.Succeeded);
        Assert.NotNull(res.Pet);
        Assert.Equal(PetSpecies.Bird, res.Pet!.Species);
        Assert.Equal(GrowthStage.Newborn, res.Pet.Stage);
        Assert.Equal(0, res.Pet.Exp);
    }

    [Fact]
    public void TC051_BirdSprites_AreDistinctFromOtherSpeciesAcrossStagesAnglesAndHurt()
    {
        var birdAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Bird, GrowthStage.Adult, PetAnimationState.Idle, PetFacingAngle.Front)[0];
        var catAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Adult, PetAnimationState.Idle, PetFacingAngle.Front)[0];
        var dogAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Dog, GrowthStage.Adult, PetAnimationState.Idle, PetFacingAngle.Front)[0];
        var slimeAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Slime, GrowthStage.Adult, PetAnimationState.Idle, PetFacingAngle.Front)[0];

        Assert.False(birdAdult.Shapes.SequenceEqual(catAdult.Shapes));
        Assert.False(birdAdult.Shapes.SequenceEqual(dogAdult.Shapes));
        Assert.False(birdAdult.Shapes.SequenceEqual(slimeAdult.Shapes));

        var birdBaby = VectorSpriteCatalog.GetPetFrames(PetSpecies.Bird, GrowthStage.Baby, PetAnimationState.Idle, PetFacingAngle.Front)[0];
        var birdTeen = VectorSpriteCatalog.GetPetFrames(PetSpecies.Bird, GrowthStage.Teen, PetAnimationState.Idle, PetFacingAngle.Front)[0];
        Assert.False(birdBaby.Shapes.SequenceEqual(birdTeen.Shapes));
        Assert.False(birdTeen.Shapes.SequenceEqual(birdAdult.Shapes));

        var bird3q = VectorSpriteCatalog.GetPetFrames(PetSpecies.Bird, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.ThreeQuarterFront)[0];
        var birdBack = VectorSpriteCatalog.GetPetFrames(PetSpecies.Bird, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.Back)[0];
        var birdHurt = VectorSpriteCatalog.GetPetFrames(PetSpecies.Bird, GrowthStage.Baby, PetAnimationState.Hurt, PetFacingAngle.Front)[0];

        Assert.False(birdAdult.Shapes.SequenceEqual(bird3q.Shapes));
        Assert.False(birdAdult.Shapes.SequenceEqual(birdBack.Shapes));
        Assert.True(birdHurt.ScaleX > 1.05 && birdHurt.ScaleY < 0.90);
    }
}
