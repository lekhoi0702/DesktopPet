using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using Xunit;

namespace DesktopPet.Tests;

public class ItemHoverAutoHideTests
{
    [Fact]
    public void HoveringOverItemHidesAndPassesClicksThroughByDefault()
    {
        Assert.False(ItemHoverPolicy.IsInteractive(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: false, isContextMenuOpen: false));

        Assert.True(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: false, isContextMenuOpen: false,
            anyPetDragging: false, cursorX: 140, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));

        // Outside hover margin stays visible
        Assert.False(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: false, isContextMenuOpen: false,
            anyPetDragging: false, cursorX: 300, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));
    }

    [Fact]
    public void HoldingAltRestoresInteractivityAndVisibility()
    {
        Assert.True(ItemHoverPolicy.IsInteractive(
            autoHideEnabled: true, altKeyDown: true, isItemDragging: false, isContextMenuOpen: false));

        Assert.False(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: true, altKeyDown: true, isItemDragging: false, isContextMenuOpen: false,
            anyPetDragging: false, cursorX: 140, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));
    }

    [Fact]
    public void DraggingPetKeepsItemsVisibleAsDropTargetsWhileClickThroughRemainsSafe()
    {
        Assert.False(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: false, isContextMenuOpen: false,
            anyPetDragging: true, cursorX: 140, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));
    }

    [Fact]
    public void ActiveItemDragOrOpenMenuStaysVisibleEvenAfterReleasingAlt()
    {
        Assert.True(ItemHoverPolicy.IsInteractive(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: true, isContextMenuOpen: false));
        Assert.False(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: true, isContextMenuOpen: false,
            anyPetDragging: false, cursorX: 140, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));

        Assert.True(ItemHoverPolicy.IsInteractive(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: false, isContextMenuOpen: true));
        Assert.False(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: true, altKeyDown: false, isItemDragging: false, isContextMenuOpen: true,
            anyPetDragging: false, cursorX: 140, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));
    }

    [Fact]
    public void DisablingAutoHideMakesItemsAlwaysInteractiveAndVisible()
    {
        Assert.True(ItemHoverPolicy.IsInteractive(
            autoHideEnabled: false, altKeyDown: false, isItemDragging: false, isContextMenuOpen: false));
        Assert.False(ItemHoverPolicy.ShouldHide(
            autoHideEnabled: false, altKeyDown: false, isItemDragging: false, isContextMenuOpen: false,
            anyPetDragging: false, cursorX: 140, cursorY: 1020, left: 100, top: 1000, width: 80, height: 50));
    }

    [Fact]
    public void AutoHideSettingDefaultsTrueForOldSavesAndPersistsWhenToggled()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, """{"pets":[],"settings":{}}""");
            var repo = new JsonStateRepository(path);
            var loadedOld = repo.Load().State;
            Assert.True(loadedOld.Settings.AutoHideItemsOnHover);

            loadedOld.Settings.AutoHideItemsOnHover = false;
            repo.Save(loadedOld);

            var reloaded = repo.Load().State;
            Assert.False(reloaded.Settings.AutoHideItemsOnHover);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }
    }

    [Fact]
    public void FreshAppStateHidesAllDesktopItemsByDefault()
    {
        var state = new AppState();
        Assert.True(state.Settings.PetsVisible);
        Assert.False(state.Settings.PlaygroundVisible);
        Assert.False(state.House.IsVisible);
        Assert.False(state.FoodTray.IsVisible);
        Assert.False(state.BallLauncher.IsVisible);
        Assert.False(state.BathTub.IsVisible);
        Assert.False(state.SleepBed.IsVisible);
    }
}
