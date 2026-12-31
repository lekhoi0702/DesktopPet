using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PolishedSpeciesAndMotionTests
{
    [Fact]
    public void TC054_AllTenSpecies_HaveDistinctDetailedVectorArtworkAndSixSmoothWalkFrames()
    {
        var allSpecies = Enum.GetValues<PetSpecies>();
        Assert.Equal(17, allSpecies.Length);

        var adultIdleSprites = new Dictionary<PetSpecies, VectorSprite>();
        foreach (var species in allSpecies)
        {
            var walkFrames = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Adult, PetAnimationState.Walk, PetFacingAngle.ThreeQuarterFront);
            Assert.True(walkFrames.Count >= 6, $"Expected >= 6 smooth walk frames for {species}, got {walkFrames.Count}");

            var idleFrames = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Adult, PetAnimationState.Idle, PetFacingAngle.Front);
            Assert.True(idleFrames.Count >= 4, $"Expected >= 4 smooth idle frames for {species}");
            Assert.True(idleFrames[0].Shapes.Count >= 12, $"Expected detailed multi-layer vector shapes for {species}");

            adultIdleSprites[species] = idleFrames[0];
        }

        // Every pair of species must be visually distinct
        for (int i = 0; i < allSpecies.Length; i++)
        {
            for (int j = i + 1; j < allSpecies.Length; j++)
            {
                Assert.False(
                    adultIdleSprites[allSpecies[i]].Shapes.SequenceEqual(adultIdleSprites[allSpecies[j]].Shapes),
                    $"Species {allSpecies[i]} and {allSpecies[j]} should have distinct vector artwork.");
            }
        }
    }

    [Fact]
    public void TC055_SmoothMotion_GeneratesRhythmicHopArcAndEasingWhileWalking()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 30, 7, 45, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(77));
        var workArea = new WorkAreaRect(0, 0, 1280, 720);
        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Bunny,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Satiety = 85,
            Happiness = 85,
            Health = 100,
            PositionX = 500,
            PositionY = workArea.Bottom - size
        };

        double minHopY = 0;
        bool sawBlink = false;
        var seenFrames = new HashSet<int>();

        for (int i = 0; i < 300; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(33));
            engine.Step([pet], 0.033, workArea);
            var rt = engine.GetOrCreateRuntime(pet);
            if (rt.AnimationState == PetAnimationState.Walk)
            {
                minHopY = Math.Min(minHopY, rt.HopOffsetY);
                seenFrames.Add(rt.AnimationFrameIndex);
            }
            if (rt.IsBlinking)
            {
                sawBlink = true;
            }
        }

        Assert.True(minHopY < -2.0, $"Expected visible hop arc during walk, got minHopY={minHopY}");
        Assert.True(seenFrames.Count >= 4, $"Expected fluid multi-frame walk cycle, saw {seenFrames.Count} frames");
        Assert.True(sawBlink, "Expected natural periodic eye blink during 10s simulation.");
    }
}
