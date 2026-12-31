using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using Xunit;

namespace DesktopPet.Tests;

public sealed class LifecycleTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 30, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(GrowthStage.Newborn, 75.28, 82.4)]
    [InlineData(GrowthStage.MiddleAged, 76.2, 81.8)]
    [InlineData(GrowthStage.Senior, 76.4, 81.3)]
    public void HungerAndRecoveryFollowAge(GrowthStage stage, double satiety, double health)
    {
        var pet = new PetEntity { Stage = stage, Health = 80, LastUpdatedAtUtc = Start };
        var simulation = new PetSimulationService();
        simulation.SimulateElapsed(pet, Start.AddMinutes(30));
        Assert.Equal((80 + satiety) / 2, pet.Satiety, 4);
        Assert.Equal((80 + health) / 2, pet.Health, 4);
    }

    [Fact]
    public void TeenTakesLongerFasterStepsThanSenior()
    {
        var teen = LifeStageProfile.For(GrowthStage.Teen);
        var senior = LifeStageProfile.For(GrowthStage.Senior);
        Assert.True(teen.StepLength > senior.StepLength);
        Assert.True(teen.Pace > senior.Pace);
        Assert.True(teen.RestBias < senior.RestBias);
    }

    [Fact]
    public void MaturePetAgesOnlyDuringActiveSimulationAndCanDieInGoodHealth()
    {
        var simulation = new PetSimulationService();
        var pet = new PetEntity { Stage = GrowthStage.Adult, Exp = 400, LastUpdatedAtUtc = Start };
        var now = Start.AddHours(1);
        simulation.SimulateElapsed(pet, now, agePet: false);
        Assert.Equal(TimeSpan.Zero, pet.TimeSinceAdulthood);

        foreach (var (expected, alive) in new[]
        {
            (GrowthStage.MiddleAged, true), (GrowthStage.Senior, true), (GrowthStage.Senior, false)
        })
        {
            for (var hour = 0; hour < 24; hour++)
            {
                pet.Satiety = 100;
                pet.Happiness = 100;
                now = now.AddHours(1);
                simulation.SimulateElapsed(pet, now);
            }

            Assert.Equal(expected, pet.Stage);
            Assert.Equal(alive, pet.IsAlive);
        }

        Assert.False(pet.IsAlive);
        Assert.True(pet.DiedOfOldAge);
        Assert.Equal(now, pet.DiedAtUtc);
    }

    [Fact]
    public void PassiveGrowthFollowsEachYoungStageAndStartsTheAdultClockAtAdulthood()
    {
        var simulation = new PetSimulationService();
        var pet = new PetEntity { Stage = GrowthStage.Newborn, LastUpdatedAtUtc = Start };

        simulation.SimulateElapsed(pet, Start.AddMinutes(30));
        Assert.Equal(GrowthStage.Baby, pet.Stage);
        simulation.SimulateElapsed(pet, Start.AddMinutes(90));
        Assert.Equal(GrowthStage.Juvenile, pet.Stage);
        simulation.SimulateElapsed(pet, Start.AddMinutes(150));
        Assert.Equal(GrowthStage.Teen, pet.Stage);
        simulation.SimulateElapsed(pet, Start.AddMinutes(400));
        Assert.Equal(GrowthStage.Adult, pet.Stage);
        Assert.Equal(TimeSpan.Zero, pet.TimeSinceAdulthood);
    }
}
