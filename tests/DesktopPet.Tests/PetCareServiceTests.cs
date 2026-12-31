using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PetCareServiceTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(FoodType.Kibble, 20, 5, 8)]
    [InlineData(FoodType.RiceBall, 35, 5, 10)]
    [InlineData(FoodType.FishTreat, 25, 20, 15)]
    [InlineData(FoodType.SweetCake, 15, 30, 12)]
    public void TC015_Feed_AllFourFoods_ApplyExactSpecValuesAndClamp(
        FoodType foodType,
        double expectedSatietyGain,
        double expectedHappinessGain,
        int expectedExpGain)
    {
        Assert.Equal(4, FoodCatalog.All.Count);
        var def = FoodCatalog.Get(foodType);
        Assert.Equal(expectedSatietyGain, def.SatietyGain);
        Assert.Equal(expectedHappinessGain, def.HappinessGain);
        Assert.Equal(expectedExpGain, def.ExpGain);

        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var pet = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Baby,
            Satiety = 50,
            Happiness = 50,
            Health = 100,
            Exp = 30,
            IsAlive = true
        };

        var res = care.Feed(pet, foodType);

        Assert.True(res.Succeeded);
        Assert.Equal(50 + expectedSatietyGain, pet.Satiety, precision: 2);
        Assert.Equal(50 + expectedHappinessGain, pet.Happiness, precision: 2);
        Assert.Equal(30 + expectedExpGain, pet.Exp);
    }

    [Fact]
    public void TC016_Feed_InvalidStatesAndCooldown_AreRejectedProperly()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);

        var egg = new PetEntity { Stage = GrowthStage.Egg, IsAlive = true, Satiety = 50 };
        var dead = new PetEntity { Stage = GrowthStage.Baby, IsAlive = false, Satiety = 20 };
        var full = new PetEntity { Stage = GrowthStage.Baby, IsAlive = true, Satiety = 100 };
        var normal = new PetEntity { Stage = GrowthStage.Baby, IsAlive = true, Satiety = 50, Happiness = 50, Exp = 30 };

        Assert.False(care.Feed(egg, FoodType.Kibble).Succeeded);
        Assert.False(care.Feed(dead, FoodType.Kibble).Succeeded);
        Assert.False(care.Feed(full, FoodType.Kibble).Succeeded);

        // Cooldown 3 seconds
        Assert.True(care.Feed(normal, FoodType.Kibble).Succeeded);
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.False(care.Feed(normal, FoodType.Kibble).Succeeded);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(care.Feed(normal, FoodType.Kibble).Succeeded);
    }

    [Fact]
    public void TC017_Feed_WhenSick_HalvesExpRoundedDown()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var sickPet = new PetEntity
        {
            Stage = GrowthStage.Baby,
            IsAlive = true,
            IsSick = true,
            Satiety = 40,
            Happiness = 40,
            Exp = 30
        };

        var res = care.Feed(sickPet, FoodType.FishTreat); // 15 / 2 = 7

        Assert.True(res.Succeeded);
        Assert.Equal(65, sickPet.Satiety, precision: 2);
        Assert.Equal(60, sickPet.Happiness, precision: 2);
        Assert.Equal(37, sickPet.Exp);
    }

    [Fact]
    public void TC018_GiveMedicine_CuresSickPetAndRejectsHealthyOrDead()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);

        var sick = new PetEntity
        {
            Stage = GrowthStage.Baby,
            IsAlive = true,
            IsSick = true,
            Health = 60,
            Exp = 50
        };
        var healthy = new PetEntity { Stage = GrowthStage.Baby, IsAlive = true, IsSick = false, Health = 90, Exp = 50 };
        var dead = new PetEntity { Stage = GrowthStage.Baby, IsAlive = false, IsSick = true, Health = 0, Exp = 50 };

        var cureResult = care.GiveMedicine(sick);
        Assert.True(cureResult.Succeeded);
        Assert.False(sick.IsSick);
        Assert.Equal(85, sick.Health, precision: 2);
        Assert.Equal(55, sick.Exp);

        Assert.False(care.GiveMedicine(healthy).Succeeded);
        Assert.Equal(90, healthy.Health);
        Assert.False(care.GiveMedicine(dead).Succeeded);
    }

    [Fact]
    public void TC019_PetInteract_EggHatchesOnThirdTapAndInitializesBabyStats()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var egg = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Egg,
            Exp = 0,
            Satiety = 10, // intentional non-default to verify reset on hatch
            Happiness = 10,
            Health = 50,
            ZeroSatietyMinutes = 120,
            IsAlive = true,
            CreatedAtUtc = BaseTime.AddHours(-10),
            LastUpdatedAtUtc = BaseTime.AddHours(-10)
        };

        // Tap 1 -> 10 EXP
        Assert.True(care.PetInteract(egg).Succeeded);
        Assert.Equal(10, egg.Exp);
        Assert.Equal(GrowthStage.Egg, egg.Stage);

        // Within 2s cooldown -> rejected
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.False(care.PetInteract(egg).Succeeded);

        // Tap 2 -> 20 EXP
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(care.PetInteract(egg).Succeeded);
        Assert.Equal(20, egg.Exp);
        Assert.Equal(GrowthStage.Egg, egg.Stage);

        // Tap 3 -> 30 EXP -> Hatches to Baby!
        clock.Advance(TimeSpan.FromSeconds(2));
        var hatchRes = care.PetInteract(egg);
        Assert.True(hatchRes.Succeeded);
        Assert.True(hatchRes.Evolved);
        Assert.Equal(GrowthStage.Baby, hatchRes.NewStage);
        Assert.Equal(GrowthStage.Baby, egg.Stage);
        Assert.Equal(80.0, egg.Satiety);
        Assert.Equal(80.0, egg.Happiness);
        Assert.Equal(100.0, egg.Health);
        Assert.False(egg.IsSick);
        Assert.Equal(0.0, egg.ZeroSatietyMinutes);
        Assert.Equal(clock.UtcNow, egg.LastUpdatedAtUtc);
    }

    [Theory]
    [InlineData(0, GrowthStage.Newborn)]
    [InlineData(29, GrowthStage.Newborn)]
    [InlineData(30, GrowthStage.Baby)]
    [InlineData(89, GrowthStage.Baby)]
    [InlineData(90, GrowthStage.Juvenile)]
    [InlineData(149, GrowthStage.Juvenile)]
    [InlineData(150, GrowthStage.Teen)]
    [InlineData(399, GrowthStage.Teen)]
    [InlineData(400, GrowthStage.Adult)]
    [InlineData(999, GrowthStage.Adult)]
    public void TC020_CalculateStageForExp_MatchesExactSpecThresholds(int exp, GrowthStage expectedStage)
    {
        Assert.Equal(expectedStage, PetCareService.CalculateStageForExp(exp));
    }

    [Fact]
    public void TC021_PetInteract_HatchedAlivePet_AppliesCooldownAndRejectsDeadPet()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);
        var pet = new PetEntity
        {
            Stage = GrowthStage.Baby,
            IsAlive = true,
            Happiness = 50,
            Exp = 40
        };

        var r1 = care.PetInteract(pet);
        Assert.True(r1.Succeeded);
        Assert.Equal(60, pet.Happiness, precision: 2);
        Assert.Equal(45, pet.Exp);

        clock.Advance(TimeSpan.FromSeconds(4));
        Assert.False(care.PetInteract(pet).Succeeded);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(care.PetInteract(pet).Succeeded);
        Assert.Equal(70, pet.Happiness, precision: 2);
        Assert.Equal(50, pet.Exp);

        var dead = new PetEntity { Stage = GrowthStage.Teen, IsAlive = false, Happiness = 0, Exp = 200 };
        Assert.False(care.PetInteract(dead).Succeeded);
    }

    [Fact]
    public void TC022_ApplyBallCatchReward_RespectsEligibilityAnd15sCooldown()
    {
        var clock = new FakeClock(BaseTime);
        var care = new PetCareService(clock);

        var healthy = new PetEntity { Stage = GrowthStage.Teen, IsAlive = true, IsSick = false, Happiness = 50, Exp = 160 };
        var sick = new PetEntity { Stage = GrowthStage.Teen, IsAlive = true, IsSick = true, Happiness = 50, Exp = 160 };
        var egg = new PetEntity { Stage = GrowthStage.Egg, IsAlive = true, Exp = 0 };
        var dead = new PetEntity { Stage = GrowthStage.Adult, IsAlive = false, Exp = 500 };

        Assert.False(care.ApplyBallCatchReward(sick).Succeeded);
        Assert.False(care.ApplyBallCatchReward(egg).Succeeded);
        Assert.False(care.ApplyBallCatchReward(dead).Succeeded);

        Assert.True(care.ApplyBallCatchReward(healthy).Succeeded);
        Assert.Equal(65, healthy.Happiness, precision: 2);
        Assert.Equal(172, healthy.Exp);

        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.False(care.ApplyBallCatchReward(healthy).Succeeded);

        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.True(care.ApplyBallCatchReward(healthy).Succeeded);
        Assert.Equal(80, healthy.Happiness, precision: 2);
        Assert.Equal(184, healthy.Exp);
    }
}
