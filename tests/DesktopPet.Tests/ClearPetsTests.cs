using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using Xunit;

namespace DesktopPet.Tests;

public class ClearPetsTests
{
    [Fact]
    public void ClearPersistsEmptyRosterWithoutResettingItems()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            var repo = new JsonStateRepository(path);
            var state = repo.Load().State;
            Assert.True(state.NeedsStarterPet);
            state.Pets.AddRange([new(), new() { IsInHouse = true }, new() { IsAlive = false }]);
            state.House.PositionX = 117;
            state.Settings.SeasonMode = SeasonThemeMode.Spring;
            PetRosterService.ClearPets(state);
            repo.Save(state);
            var loaded = repo.Load().State;
            Assert.Empty(loaded.Pets);
            Assert.False(loaded.NeedsStarterPet);
            Assert.Equal(117, loaded.House.PositionX);
            Assert.Equal(SeasonThemeMode.Spring, loaded.Settings.SeasonMode);
        }
        finally { File.Delete(path); }
    }
}
