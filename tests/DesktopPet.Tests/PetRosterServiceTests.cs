using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PetRosterServiceTests
{
    private static readonly WorkAreaRect DefaultWorkArea = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(PetSpecies.Cat, "  Mochi  ", "Mochi")]
    [InlineData(PetSpecies.Dog, "B", "B")]
    [InlineData(PetSpecies.Slime, "123456789012345678901234", "123456789012345678901234")]
    public void TC001_Adopt_ValidPet_InitializesEggInsideWorkArea(
        PetSpecies species,
        string rawName,
        string expectedTrimmedName)
    {
        var now = new DateTimeOffset(2026, 12, 29, 8, 0, 0, TimeSpan.Zero);
        var clock = new FakeClock(now);
        var service = new PetRosterService(clock);
        var state = new AppState();

        var result = service.Adopt(state, rawName, species, DefaultWorkArea);

        Assert.True(result.Succeeded);
        Assert.False(result.RequiresPerformanceWarning);
        Assert.NotNull(result.Pet);
        Assert.Single(state.Pets);
        Assert.Equal(expectedTrimmedName, result.Pet!.Name);
        Assert.Equal(species, result.Pet.Species);
        Assert.Equal(GrowthStage.Newborn, result.Pet.Stage);
        Assert.Equal(0, result.Pet.Exp);
        Assert.True(result.Pet.IsAlive);
        Assert.False(result.Pet.IsSick);
        Assert.Equal(now, result.Pet.CreatedAtUtc);
        Assert.Equal(now, result.Pet.LastUpdatedAtUtc);
        Assert.InRange(result.Pet.PositionX, DefaultWorkArea.Left, DefaultWorkArea.Right);
        Assert.InRange(result.Pet.PositionY, DefaultWorkArea.Top, DefaultWorkArea.Bottom);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567890123456789012345")] // 25 chars > 24 max
    public void TC002_Adopt_InvalidName_IsRejectedWithoutMutatingState(string invalidName)
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 8, 0, 0, TimeSpan.Zero));
        var service = new PetRosterService(clock);
        var state = new AppState();

        var result = service.Adopt(state, invalidName, PetSpecies.Cat, DefaultWorkArea);

        Assert.False(result.Succeeded);
        Assert.Null(result.Pet);
        Assert.Empty(state.Pets);
    }

    [Fact]
    public void TC003_Adopt_MoreThanFivePets_RequiresPerformanceWarningThenAllowsAfterAck()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 8, 0, 0, TimeSpan.Zero));
        var service = new PetRosterService(clock);
        var state = new AppState();

        for (int i = 1; i <= 5; i++)
        {
            Assert.False(service.ShouldWarnPerformance(state));
            var r = service.Adopt(state, $"Pet{i}", PetSpecies.Slime, DefaultWorkArea);
            Assert.True(r.Succeeded);
            Assert.False(r.RequiresPerformanceWarning);
        }

        Assert.True(service.ShouldWarnPerformance(state));

        var sixthUnacked = service.Adopt(state, "Pet6", PetSpecies.Cat, DefaultWorkArea, acknowledgePerformanceWarning: false);
        Assert.False(sixthUnacked.Succeeded);
        Assert.True(sixthUnacked.RequiresPerformanceWarning);
        Assert.Equal(5, state.Pets.Count);

        var sixthAcked = service.Adopt(state, "Pet6", PetSpecies.Cat, DefaultWorkArea, acknowledgePerformanceWarning: true);
        Assert.True(sixthAcked.Succeeded);
        Assert.Equal(6, state.Pets.Count);
    }

    [Fact]
    public void TC004_ArchiveDeadPet_MovesPetToMemorialsAndRemovesFromDesktop()
    {
        var created = new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);
        var died = new DateTimeOffset(2026, 12, 25, 12, 30, 0, TimeSpan.Zero);
        var archived = new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero);

        var clock = new FakeClock(archived);
        var service = new PetRosterService(clock);
        var deadPet = new PetEntity
        {
            Name = "Neko",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Teen,
            Exp = 240,
            Health = 0,
            IsAlive = false,
            CreatedAtUtc = created,
            LastUpdatedAtUtc = died,
            DiedAtUtc = died
        };
        var state = new AppState { Pets = [deadPet] };

        var result = service.ArchiveDeadPet(state, deadPet.Id);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Record);
        Assert.Empty(state.Pets);
        Assert.Single(state.Memorials);
        Assert.Equal(deadPet.Id, result.Record!.Id);
        Assert.Equal("Neko", result.Record.Name);
        Assert.Equal(PetSpecies.Cat, result.Record.Species);
        Assert.Equal(GrowthStage.Teen, result.Record.HighestStage);
        Assert.Equal(240, result.Record.TotalExp);
        Assert.Equal(created, result.Record.AdoptedAtUtc);
        Assert.Equal(died, result.Record.DiedAtUtc);
        Assert.Equal(archived, result.Record.ArchivedAtUtc);
    }

    [Fact]
    public void TC005_ArchiveDeadPet_AliveOrUnknownPet_IsRejected()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero));
        var service = new PetRosterService(clock);
        var alivePet = new PetEntity
        {
            Name = "Pochi",
            Species = PetSpecies.Dog,
            Stage = GrowthStage.Baby,
            IsAlive = true
        };
        var state = new AppState { Pets = [alivePet] };

        var aliveResult = service.ArchiveDeadPet(state, alivePet.Id);
        var unknownResult = service.ArchiveDeadPet(state, Guid.NewGuid());

        Assert.False(aliveResult.Succeeded);
        Assert.False(unknownResult.Succeeded);
        Assert.Single(state.Pets);
        Assert.Empty(state.Memorials);
    }
}
