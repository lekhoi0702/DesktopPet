using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class RemovePetTests
{
    [Fact]
    public void TC052_RemovePet_DeletesExistingAliveOrDeadPetWithoutAffectingOthersOrMemorials()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 16, 28, 0, TimeSpan.Zero));
        var roster = new PetRosterService(clock);
        var state = new AppState();
        var workArea = new WorkAreaRect(0, 0, 1280, 720);

        var petA = roster.Adopt(state, "Mochi", PetSpecies.Cat, workArea).Pet!;
        var petB = roster.Adopt(state, "Chíp", PetSpecies.Bird, workArea).Pet!;
        petB.IsAlive = false;

        var resA = roster.RemovePet(state, petA.Id);
        Assert.True(resA.Succeeded);
        Assert.Single(state.Pets);
        Assert.Equal(petB.Id, state.Pets[0].Id);
        Assert.Empty(state.Memorials);

        var resB = roster.RemovePet(state, petB.Id);
        Assert.True(resB.Succeeded);
        Assert.Empty(state.Pets);
        Assert.Empty(state.Memorials);
    }

    [Fact]
    public void TC053_RemovePet_UnknownId_ReturnsFailureWithoutMutatingState()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 29, 16, 28, 0, TimeSpan.Zero));
        var roster = new PetRosterService(clock);
        var state = new AppState();
        roster.Adopt(state, "Bông", PetSpecies.Dog, new WorkAreaRect(0, 0, 1280, 720));

        var res = roster.RemovePet(state, Guid.NewGuid());

        Assert.False(res.Succeeded);
        Assert.Single(state.Pets);
    }
}
