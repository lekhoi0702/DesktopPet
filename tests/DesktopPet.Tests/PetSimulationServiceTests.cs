using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PetSimulationServiceTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);

    private static PetEntity CreateHatchedPet(
        double satiety = 80,
        double happiness = 80,
        double health = 100,
        bool isSick = false) => new()
    {
        Name = "Mochi",
        Species = PetSpecies.Cat,
        Stage = GrowthStage.Baby,
        Satiety = satiety,
        Happiness = happiness,
        Health = health,
        Exp = 30,
        IsSick = isSick,
        IsAlive = true,
        CreatedAtUtc = BaseTime,
        LastUpdatedAtUtc = BaseTime
    };

    [Fact]
    public void TC006_SimulateElapsed_EggStage_IsImmuneToDecaySicknessAndDeath()
    {
        var service = new PetSimulationService();
        var egg = new PetEntity
        {
            Name = "Eggy",
            Species = PetSpecies.Slime,
            Stage = GrowthStage.Egg,
            Satiety = 80,
            Happiness = 80,
            Health = 100,
            IsAlive = true,
            IsSick = false,
            CreatedAtUtc = BaseTime,
            LastUpdatedAtUtc = BaseTime
        };

        var afterSevenDays = BaseTime.AddDays(7);
        service.SimulateElapsed(egg, afterSevenDays);

        Assert.Equal(80, egg.Satiety);
        Assert.Equal(80, egg.Happiness);
        Assert.Equal(100, egg.Health);
        Assert.False(egg.IsSick);
        Assert.True(egg.IsAlive);
        Assert.Equal(afterSevenDays, egg.LastUpdatedAtUtc);
    }

    [Fact]
    public void TC007_SimulateElapsed_NormalTwoHours_AppliesExactDecayRates()
    {
        var service = new PetSimulationService();
        var pet = CreateHatchedPet(satiety: 80, happiness: 80, health: 100);

        service.SimulateElapsed(pet, BaseTime.AddHours(2));

        // One hour as Baby and one as Juvenile.
        Assert.Equal(71.68, pet.Satiety, precision: 2);
        Assert.Equal(74.0, pet.Happiness, precision: 2);
        Assert.Equal(100.0, pet.Health, precision: 2);
        Assert.False(pet.IsSick);
        Assert.True(pet.IsAlive);
    }

    [Fact]
    public void TC008_SimulateElapsed_LowSatietyOrSick_DoublesHappinessDecayRate()
    {
        var service = new PetSimulationService();
        var hungryPet = CreateHatchedPet(satiety: 15, happiness: 60, health: 100);
        var sickPet = CreateHatchedPet(satiety: 70, happiness: 60, health: 100, isSick: true);

        service.SimulateElapsed(hungryPet, BaseTime.AddHours(1));
        service.SimulateElapsed(sickPet, BaseTime.AddHours(1));

        // Both lose 6.0 happiness in 1 hour
        Assert.Equal(54.0, hungryPet.Happiness, precision: 2);
        Assert.Equal(54.0, sickPet.Happiness, precision: 2);
    }

    [Fact]
    public void TC009_SimulateElapsed_SixHoursAtZeroSatiety_TriggersSickness()
    {
        var service = new PetSimulationService();
        // High happiness so condition (b) does not trigger first
        var pet = CreateHatchedPet(satiety: 0, happiness: 100, health: 100);

        service.SimulateElapsed(pet, BaseTime.AddHours(5));
        Assert.False(pet.IsSick);

        service.SimulateElapsed(pet, BaseTime.AddHours(6));
        Assert.True(pet.IsSick);
    }

    [Fact]
    public void TC010_SimulateElapsed_LowSatietyAndLowHappiness_TriggersSicknessImmediately()
    {
        var service = new PetSimulationService();
        var pet = CreateHatchedPet(satiety: 10, happiness: 20, health: 100);

        service.SimulateElapsed(pet, BaseTime.AddMinutes(1));

        Assert.True(pet.IsSick);
    }

    [Fact]
    public void TC011_SimulateElapsed_WellCaredPet_RecoversHealthUpToHundred()
    {
        var service = new PetSimulationService();
        var pet = CreateHatchedPet(satiety: 90, happiness: 90, health: 80, isSick: false);

        service.SimulateElapsed(pet, BaseTime.AddHours(3));

        // One hour each as Baby, Juvenile and Teen adds 2 + 2.3 + 2.2 HP.
        Assert.Equal(86.5, pet.Health, precision: 2);
    }

    [Fact]
    public void TC012_SimulateElapsed_SevenDaysOffline_KillsPetWithAccurateDiedAtAndClampedStats()
    {
        var service = new PetSimulationService();
        var pet = CreateHatchedPet(satiety: 80, happiness: 80, health: 100);
        var sevenDaysLater = BaseTime.AddDays(7);

        service.SimulateElapsed(pet, sevenDaysLater);

        Assert.False(pet.IsAlive);
        Assert.Equal(0.0, pet.Health, precision: 2);
        Assert.True(pet.IsSick);
        Assert.NotNull(pet.DiedAtUtc);
        Assert.True(pet.DiedAtUtc > BaseTime);
        Assert.True(pet.DiedAtUtc < sevenDaysLater);
        Assert.InRange(pet.Satiety, 0.0, 100.0);
        Assert.InRange(pet.Happiness, 0.0, 100.0);
        Assert.InRange(pet.Health, 0.0, 100.0);
        Assert.Equal(sevenDaysLater, pet.LastUpdatedAtUtc);
    }

    [Fact]
    public void TC013_SimulateElapsed_ClockRolledBack_SkipsDecayAndResetsTimestamp()
    {
        var service = new PetSimulationService();
        var pet = CreateHatchedPet(satiety: 65, happiness: 70, health: 90);
        var earlierTime = BaseTime.AddHours(-5);

        service.SimulateElapsed(pet, earlierTime);

        Assert.Equal(65.0, pet.Satiety, precision: 2);
        Assert.Equal(70.0, pet.Happiness, precision: 2);
        Assert.Equal(90.0, pet.Health, precision: 2);
        Assert.Equal(earlierTime, pet.LastUpdatedAtUtc);
    }

    [Fact]
    public void TC014_SimulateElapsed_AlreadyDeadPet_DoesNotChange()
    {
        var service = new PetSimulationService();
        var diedAt = BaseTime.AddDays(1);
        var pet = CreateHatchedPet(satiety: 0, happiness: 0, health: 0, isSick: true);
        pet.IsAlive = false;
        pet.DiedAtUtc = diedAt;
        pet.LastUpdatedAtUtc = diedAt;

        service.SimulateElapsed(pet, BaseTime.AddDays(10));

        Assert.False(pet.IsAlive);
        Assert.Equal(0.0, pet.Health);
        Assert.Equal(diedAt, pet.DiedAtUtc);
    }
}
