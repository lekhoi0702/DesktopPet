using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class MultiAngleAndScaleTests
{
    [Fact]
    public void TC035_GetPetSize_UsesLargerReadableSizesStrictlyIncreasingByStage()
    {
        var egg = DesktopWorldEngine.GetPetSize(GrowthStage.Egg);
        var baby = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        var teen = DesktopWorldEngine.GetPetSize(GrowthStage.Teen);
        var adult = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);

        Assert.True(egg >= 64.0);
        Assert.True(baby >= 80.0);
        Assert.True(teen >= 96.0);
        Assert.True(adult >= 116.0);
        Assert.True(egg < baby && baby < teen && teen < adult);
    }

    [Fact]
    public void TC036_GetPetFrames_AllAnglesSpeciesStagesStates_ReturnValidSprites()
    {
        foreach (var species in Enum.GetValues<PetSpecies>())
        {
            foreach (var stage in Enum.GetValues<GrowthStage>())
            {
                foreach (var state in Enum.GetValues<PetAnimationState>())
                {
                    foreach (var angle in Enum.GetValues<PetFacingAngle>())
                    {
                        var frames = VectorSpriteCatalog.GetPetFrames(species, stage, state, angle);
                        Assert.NotEmpty(frames);
                        foreach (var f in frames)
                        {
                            Assert.True(f.ViewBoxWidth > 0 && f.ViewBoxHeight > 0);
                            Assert.NotEmpty(f.Shapes);
                        }
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(PetSpecies.Cat)]
    [InlineData(PetSpecies.Dog)]
    [InlineData(PetSpecies.Slime)]
    public void TC037_GetPetFrames_FourViewingAnglesAreVisuallyDistinct(PetSpecies species)
    {
        var front = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.Front)[0];
        var threeQuarter = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.ThreeQuarterFront)[0];
        var side = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.Side)[0];
        var back = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.Back)[0];

        Assert.False(front.Shapes.SequenceEqual(threeQuarter.Shapes));
        Assert.False(front.Shapes.SequenceEqual(side.Shapes));
        Assert.False(front.Shapes.SequenceEqual(back.Shapes));
        Assert.False(threeQuarter.Shapes.SequenceEqual(side.Shapes));
        Assert.False(threeQuarter.Shapes.SequenceEqual(back.Shapes));
        Assert.False(side.Shapes.SequenceEqual(back.Shapes));
    }

    [Fact]
    public void TC038_DesktopWorldEngine_RoamsIn2DWithMultipleFacingAnglesWithinWorkArea()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 15, 0, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(123));
        var workArea = new WorkAreaRect(0, 0, 1280, 720);
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Teen);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Teen,
            IsAlive = true,
            Satiety = 85,
            Happiness = 85,
            Health = 100,
            PositionX = 500,
            PositionY = workArea.Bottom - size
        };

        var seenAngles = new HashSet<PetFacingAngle>();
        double minY = pet.PositionY;
        double maxY = pet.PositionY;
        double minX = pet.PositionX;
        double maxX = pet.PositionX;

        // Simulate 45 seconds of autonomous roaming
        for (int i = 0; i < 450; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(100));
            engine.Step([pet], 0.1, workArea);

            var rt = engine.GetOrCreateRuntime(pet);
            seenAngles.Add(rt.FacingAngle);

            minX = Math.Min(minX, pet.PositionX);
            maxX = Math.Max(maxX, pet.PositionX);
            minY = Math.Min(minY, pet.PositionY);
            maxY = Math.Max(maxY, pet.PositionY);

            Assert.InRange(pet.PositionX, workArea.Left, workArea.Right - size);
            Assert.InRange(pet.PositionY, workArea.Top, workArea.Bottom - size);
        }

        // Pet moved both horizontally AND vertically (not just pacing along 1 horizontal line!)
        Assert.True(maxX - minX > 30.0, $"Expected horizontal roaming > 30px, got {maxX - minX}");
        Assert.True(maxY - minY > 25.0, $"Expected vertical 2D roaming > 25px, got {maxY - minY}");
        // Pet exhibited at least 3 distinct viewing angles
        Assert.True(seenAngles.Count >= 3, $"Expected >= 3 distinct viewing angles, got: {string.Join(", ", seenAngles)}");
    }
}
