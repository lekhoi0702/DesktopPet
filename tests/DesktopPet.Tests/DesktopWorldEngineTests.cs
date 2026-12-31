using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class DesktopWorldEngineTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly WorkAreaRect WorkArea = new(0, 0, 1280, 720);

    [Fact]
    public void TC023_DragAndDrop_SetsDraggedStateClampsAndFallsToFloor()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var engine = new DesktopWorldEngine(clock, care, new Random(42));
        var pet = new PetEntity
        {
            Stage = GrowthStage.Baby,
            IsAlive = true,
            PositionX = 300,
            PositionY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby)
        };

        engine.BeginDrag(pet);
        var runtime = engine.GetOrCreateRuntime(pet);
        Assert.True(runtime.IsDragging);
        Assert.Equal(PetAnimationState.Dragged, runtime.AnimationState);

        // Attempt dragging outside bounds -> clamped
        engine.UpdateDrag(pet, -50, 100, WorkArea);
        Assert.Equal(WorkArea.Left, pet.PositionX);
        Assert.Equal(100, pet.PositionY);

        engine.EndDrag(pet, WorkArea);
        Assert.False(runtime.IsDragging);

        // Step physics for 3 seconds so gravity brings pet to taskbar floor
        for (int i = 0; i < 60; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            engine.Step([pet], 0.05, WorkArea);
        }

        var expectedFloorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
        Assert.Equal(expectedFloorY, pet.PositionY, precision: 1);
    }

    [Fact]
    public void TC024_ClampAllToWorkArea_PullsOffscreenPetsBackInside()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(1));
        var pet = new PetEntity
        {
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 2500,
            PositionY = 1400
        };

        engine.ClampAllToWorkArea([pet], WorkArea);

        var size = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        Assert.InRange(pet.PositionX, WorkArea.Left, WorkArea.Right - size);
        Assert.InRange(pet.PositionY, WorkArea.Top, WorkArea.Bottom - size);
    }

    [Fact]
    public void TC025_PairInteraction_Within72PxGrantsHappinessAndEnforces30sCooldown()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        var floorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var p1 = new PetEntity { Name = "A", Stage = GrowthStage.Baby, IsAlive = true, Happiness = 50, PositionX = 300, PositionY = floorY };
        var p2 = new PetEntity { Name = "B", Stage = GrowthStage.Baby, IsAlive = true, Happiness = 50, PositionX = 350, PositionY = floorY };

        var s1 = engine.Step([p1, p2], 0.05, WorkArea);
        Assert.Equal(1, s1.PairInteractionsCount);
        Assert.Equal(53, p1.Happiness, precision: 2);
        Assert.Equal(53, p2.Happiness, precision: 2);

        // Immediately again within 30s cooldown -> 0 pair interactions
        clock.Advance(TimeSpan.FromSeconds(10));
        var s2 = engine.Step([p1, p2], 0.05, WorkArea);
        Assert.Equal(0, s2.PairInteractionsCount);

        // After 30s total cooldown -> triggers again if still <= 72px
        p1.PositionX = 300;
        p2.PositionX = 340;
        clock.Advance(TimeSpan.FromSeconds(21));
        var s3 = engine.Step([p1, p2], 0.05, WorkArea);
        Assert.Equal(1, s3.PairInteractionsCount);
        Assert.Equal(56, p1.Happiness, precision: 2);
        Assert.Equal(56, p2.Happiness, precision: 2);
    }

    [Fact]
    public void TC026_TriggerSpeech_ExpiresAfterDuration()
    {
        var clock = new FakeClock(BaseTime);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(2));
        var pet = new PetEntity
        {
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Satiety = 80,
            Happiness = 80,
            PositionX = 300,
            PositionY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby)
        };

        engine.TriggerSpeech(pet.Id, "Ngon quá!", "heart", durationSeconds: 2.5);
        var runtime = engine.GetOrCreateRuntime(pet);
        Assert.Equal("Ngon quá!", runtime.SpeechText);
        Assert.Equal("heart", runtime.EmotionIcon);

        clock.Advance(TimeSpan.FromSeconds(3));
        engine.Step([pet], 3.0, WorkArea);

        Assert.Null(runtime.SpeechText);
        Assert.Null(runtime.EmotionIcon);
    }

    [Fact]
    public void TC027_ThrowBall_HealthyPetChasesAndCatchesWhileSickEggDeadDoNot()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var engine = new DesktopWorldEngine(clock, care, new Random(3));
        var babyFloorY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Baby);

        var sick = new PetEntity { Name = "Sick", Stage = GrowthStage.Baby, IsAlive = true, IsSick = true, Happiness = 40, Exp = 30, PositionX = 500, PositionY = babyFloorY };
        var egg = new PetEntity { Name = "Egg", Stage = GrowthStage.Egg, IsAlive = true, PositionX = 510, PositionY = WorkArea.Bottom - DesktopWorldEngine.GetPetSize(GrowthStage.Egg) };
        var healthy = new PetEntity { Name = "Healthy", Stage = GrowthStage.Baby, IsAlive = true, IsSick = false, Happiness = 40, Exp = 30, PositionX = 250, PositionY = babyFloorY };

        // Throw ball near x=505 on the floor (right next to sick & egg, away from healthy)
        engine.ThrowBall(WorkArea, startX: 505, startY: WorkArea.Bottom - 20, velocityX: 0, velocityY: 0);
        Assert.True(engine.Ball.IsActive);

        Guid? catcher = null;
        bool rewardGranted = false;
        for (int i = 0; i < 120 && catcher is null; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            var summary = engine.Step([sick, egg, healthy], 0.05, WorkArea);
            if (summary.BallCaughtByPetId is not null)
            {
                catcher = summary.BallCaughtByPetId;
                rewardGranted = summary.BallRewardGranted;
            }
        }

        Assert.Equal(healthy.Id, catcher);
        Assert.True(rewardGranted);
        Assert.Equal(55, healthy.Happiness, precision: 2);
        Assert.Equal(42, healthy.Exp);
        Assert.Equal(40, sick.Happiness, precision: 2);
        Assert.Equal(30, sick.Exp);
        Assert.Equal(0, egg.Exp);
    }
}
