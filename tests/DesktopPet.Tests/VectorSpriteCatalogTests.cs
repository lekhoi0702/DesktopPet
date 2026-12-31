using DesktopPet.Core.Models;
using DesktopPet.Core.Sprites;
using Xunit;

namespace DesktopPet.Tests;

public sealed class VectorSpriteCatalogTests
{
    [Fact]
    public void TC031_GetPetFrames_AllSpeciesStagesAndStates_ReturnValidVectorSprites()
    {
        foreach (var species in Enum.GetValues<PetSpecies>())
        {
            foreach (var stage in Enum.GetValues<GrowthStage>())
            {
                foreach (var animState in Enum.GetValues<PetAnimationState>())
                {
                    var frames = VectorSpriteCatalog.GetPetFrames(species, stage, animState);
                    Assert.NotEmpty(frames);
                    foreach (var frame in frames)
                    {
                        AssertValidSprite(frame);
                    }
                }
            }
        }
    }

    [Fact]
    public void TC032_GetPetFrames_SpeciesAndStagesAreVisuallyDistinct()
    {
        var catAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Adult, PetAnimationState.Idle)[0];
        var dogAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Dog, GrowthStage.Adult, PetAnimationState.Idle)[0];
        var slimeAdult = VectorSpriteCatalog.GetPetFrames(PetSpecies.Slime, GrowthStage.Adult, PetAnimationState.Idle)[0];

        Assert.False(catAdult.Shapes.SequenceEqual(dogAdult.Shapes));
        Assert.False(catAdult.Shapes.SequenceEqual(slimeAdult.Shapes));
        Assert.False(dogAdult.Shapes.SequenceEqual(slimeAdult.Shapes));

        var egg = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Egg, PetAnimationState.Idle)[0];
        var baby = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Baby, PetAnimationState.Idle)[0];
        var teen = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Teen, PetAnimationState.Idle)[0];

        Assert.False(egg.Shapes.SequenceEqual(baby.Shapes));
        Assert.False(baby.Shapes.SequenceEqual(teen.Shapes));
        Assert.False(teen.Shapes.SequenceEqual(catAdult.Shapes));
    }

    [Fact]
    public void TC033_GetItemAndEmotionSprites_AllReturnValidVectorSprites()
    {
        foreach (var food in Enum.GetValues<FoodType>())
        {
            AssertValidSprite(VectorSpriteCatalog.GetFoodSprite(food));
        }

        AssertValidSprite(VectorSpriteCatalog.GetMedicineSprite());
        AssertValidSprite(VectorSpriteCatalog.GetBallSprite());

        foreach (var key in new[] { "heart", "hungry", "sick", "sparkle" })
        {
            AssertValidSprite(VectorSpriteCatalog.GetEmotionSprite(key));
        }
    }

    [Fact]
    public void TC034_GetPetFrames_AnimationStatesProduceDistinctVisualsOrMotion()
    {
        var idle = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Baby, PetAnimationState.Idle);
        var happy = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Baby, PetAnimationState.Happy);
        var sick = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Baby, PetAnimationState.Sick);
        var dead = VectorSpriteCatalog.GetPetFrames(PetSpecies.Cat, GrowthStage.Baby, PetAnimationState.Dead);

        Assert.True(idle.Count >= 2);
        Assert.False(idle[0].Shapes.SequenceEqual(happy[0].Shapes));
        Assert.False(idle[0].Shapes.SequenceEqual(sick[0].Shapes));
        Assert.False(idle[0].Shapes.SequenceEqual(dead[0].Shapes));
    }

    private static void AssertValidSprite(VectorSprite sprite)
    {
        Assert.True(sprite.ViewBoxWidth > 0);
        Assert.True(sprite.ViewBoxHeight > 0);
        Assert.NotEmpty(sprite.Shapes);

        foreach (var shape in sprite.Shapes)
        {
            Assert.True(shape.Fill is not null || shape.Stroke is not null);
            Assert.InRange(shape.Opacity, 0.0, 1.0);

            if (shape is VectorPathShape path)
            {
                Assert.False(string.IsNullOrWhiteSpace(path.PathData));
                Assert.StartsWith("M", path.PathData.TrimStart(), StringComparison.OrdinalIgnoreCase);
            }
            else if (shape is VectorEllipseShape ellipse)
            {
                Assert.True(ellipse.RadiusX > 0 && ellipse.RadiusY > 0);
            }
            else if (shape is VectorRoundedRectShape rect)
            {
                Assert.True(rect.Width > 0 && rect.Height > 0);
            }
        }
    }
}
