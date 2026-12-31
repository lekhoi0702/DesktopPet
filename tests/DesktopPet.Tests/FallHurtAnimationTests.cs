using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class FallHurtAnimationTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 29, 16, 0, 0, TimeSpan.Zero);
    private static readonly WorkAreaRect WorkArea = new(0, 0, 1280, 720);

    [Theory]
    [InlineData(PetSpecies.Cat)]
    [InlineData(PetSpecies.Dog)]
    [InlineData(PetSpecies.Slime)]
    public void TC039_HurtAnimation_HasDistinctSquashedImpactFrames(PetSpecies species)
    {
        var idle = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Baby, PetAnimationState.Idle, PetFacingAngle.Front)[0];
        var hurtFrames = VectorSpriteCatalog.GetPetFrames(species, GrowthStage.Baby, PetAnimationState.Hurt, PetFacingAngle.Front);

        Assert.True(hurtFrames.Count >= 2);
        Assert.False(idle.Shapes.SequenceEqual(hurtFrames[0].Shapes));
        // Squashed impact pose on landing frame
        Assert.True(hurtFrames[0].ScaleX > 1.05);
        Assert.True(hurtFrames[0].ScaleY < 0.90);
    }

    [Fact]
    public void TC040_DropFromHeight_TriggersHurtAnimationAndSpeechThenRecovers()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Satiety = 85,
            Happiness = 85,
            Health = 100,
            PositionX = 400,
            PositionY = floorY
        };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, 400, 120, WorkArea); // high drop (> 40px)
        engine.EndDrag(pet, WorkArea);

        var rt = engine.GetOrCreateRuntime(pet);
        bool sawHurt = false;
        string? ouchSpeech = null;

        // Step until landing and capture Hurt state immediately on impact
        for (int i = 0; i < 40; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea);
            if (!rt.IsFalling && rt.AnimationState == PetAnimationState.Hurt)
            {
                sawHurt = true;
                ouchSpeech = rt.SpeechText;
                break;
            }
        }

        Assert.True(sawHurt, "Pet should enter Hurt animation immediately after falling from height.");
        Assert.False(string.IsNullOrWhiteSpace(ouchSpeech));
        Assert.Equal(floorY, pet.PositionY, precision: 1);

        // After 2 seconds, pet should recover from Hurt state
        for (int i = 0; i < 40; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea);
        }

        Assert.NotEqual(PetAnimationState.Hurt, rt.AnimationState);
    }

    [Fact]
    public void TC041_DropFromVeryLowHeight_DoesNotTriggerHurtAnimation()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 400,
            PositionY = floorY
        };

        engine.BeginDrag(pet);
        engine.UpdateDrag(pet, 400, floorY - 12, WorkArea); // tiny 12px drop (< 40px)
        engine.EndDrag(pet, WorkArea);

        var rt = engine.GetOrCreateRuntime(pet);
        for (int i = 0; i < 20; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea);
            Assert.NotEqual(PetAnimationState.Hurt, rt.AnimationState);
        }
    }
}
