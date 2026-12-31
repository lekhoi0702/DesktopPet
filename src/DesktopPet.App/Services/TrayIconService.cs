using DesktopPet.App.Rendering;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using WinForms = System.Windows.Forms;

namespace DesktopPet.App.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ToolStripMenuItem _visibilityItem;
    private readonly WinForms.ToolStripMenuItem _houseVisibilityItem;
    private readonly WinForms.ToolStripMenuItem _foodTrayVisibilityItem;
    private readonly WinForms.ToolStripMenuItem _ballLauncherVisibilityItem;
    private readonly WinForms.ToolStripMenuItem _bathTubVisibilityItem;
    private readonly WinForms.ToolStripMenuItem _sleepBedVisibilityItem;
    private readonly WinForms.ToolStripMenuItem _laserModeItem;
    private readonly Dictionary<SeasonThemeMode, WinForms.ToolStripMenuItem> _seasonItems = [];
    private readonly WinForms.ToolStripMenuItem _alwaysOnTopItem;
    private readonly WinForms.ToolStripMenuItem _autoStartItem;

    public event Action<PetSpecies>? QuickSpawnRequested;
    public event Action? ClearPetsRequested;
    private readonly WinForms.ToolStripMenuItem _clearPets = new("Xóa tất cả pet");
    public event Action? ToggleVisibilityRequested;
    public event Action? TogglePlayground;
    public event Action? ToggleWeather;
    public event Action? ToggleAutoHideItems;
    public event Action? HideAllItemsRequested;
    private readonly WinForms.ToolStripMenuItem _play = new("Hiển thị khu vui chơi");
    private readonly WinForms.ToolStripMenuItem _weather = new("Ngày đêm và thời tiết mô phỏng");
    private readonly WinForms.ToolStripMenuItem _autoHideItems = new("Tự ẩn vật phẩm khi rê chuột (giữ Alt để chạm)");
    private readonly WinForms.ToolStripMenuItem _hideAllItems = new("Ẩn tất cả vật phẩm");
    public event Action? ToggleHouseVisibilityRequested;
    public event Action? ToggleFoodTrayVisibilityRequested;
    public event Action? ToggleBallLauncherVisibilityRequested;
    public event Action? ToggleBathTubVisibilityRequested;
    public event Action? ToggleSleepBedVisibilityRequested;
    public event Action? ToggleLaserModeRequested;
    public event Action<SeasonThemeMode>? SeasonModeSelected;
    public event Action? ToggleAlwaysOnTopRequested;
    public event Action? ToggleAutoStartRequested;
    public event Action? ExitRequested;
    internal WinForms.ToolStripMenuItem UpdateItem { get; } = new("Kiểm tra cập nhật");
    internal WinForms.ToolStripMenuItem HistoryItem { get; } = new("Lịch sử cập nhật");

    public TrayIconService()
    {
        var menu = new WinForms.ContextMenuStrip();

        var spawnMenu = new WinForms.ToolStripMenuItem("Thả thêm pet mới");
        var speciesList = new (PetSpecies Species, string Label)[]
        {
            (PetSpecies.Cat, "Thả Mèo"),
            (PetSpecies.Bunny, "Thả Thỏ"),
            (PetSpecies.Fox, "Thả Cáo"),
            (PetSpecies.Dragon, "Thả Rồng con"),
            (PetSpecies.Panda, "Thả Gấu trúc"),
            (PetSpecies.Capybara, "Thả Capybara"),
            (PetSpecies.Penguin, "Thả Cánh cụt"),
            (PetSpecies.Dog, "Thả Cún"),
            (PetSpecies.Bird, "Thả Chim"),
            (PetSpecies.Slime, "Thả Slime")
        };
        foreach (var entry in speciesList)
        {
            var sp = entry.Species;
            var item = new WinForms.ToolStripMenuItem(entry.Label);
            item.Click += (_, _) => QuickSpawnRequested?.Invoke(sp);
            spawnMenu.DropDownItems.Add(item);
        }
        spawnMenu.DropDownItems.Add(new WinForms.ToolStripSeparator());
        var newSpeciesList = new (PetSpecies Species, string Label)[]
        {
            (PetSpecies.Otter, "Thả Rái cá (Mới)"),
            (PetSpecies.RedPanda, "Thả Gấu mèo đỏ (Mới)"),
            (PetSpecies.Frog, "Thả Ếch lá (Mới)"),
            (PetSpecies.Axolotl, "Thả Kỳ nhông hồng (Mới)"),
            (PetSpecies.Owl, "Thả Cú mèo (Mới)"),
            (PetSpecies.Pepe, "Thả Ếch Suy (Pepe) (Mới)")
        };
        foreach (var entry in newSpeciesList)
        {
            var sp = entry.Species;
            var item = new WinForms.ToolStripMenuItem(entry.Label);
            item.Click += (_, _) => QuickSpawnRequested?.Invoke(sp);
            spawnMenu.DropDownItems.Add(item);
        }

        _visibilityItem = new WinForms.ToolStripMenuItem("Hiển thị Pet trên Desktop") { CheckOnClick = false };
        _visibilityItem.Click += (_, _) => ToggleVisibilityRequested?.Invoke();

        _houseVisibilityItem = new WinForms.ToolStripMenuItem("Hiển thị Nhà cho Pet") { CheckOnClick = false };
        _houseVisibilityItem.Click += (_, _) => ToggleHouseVisibilityRequested?.Invoke();

        _foodTrayVisibilityItem = new WinForms.ToolStripMenuItem("Hiển thị Khay đồ ăn") { CheckOnClick = false };
        _foodTrayVisibilityItem.Click += (_, _) => ToggleFoodTrayVisibilityRequested?.Invoke();

        _ballLauncherVisibilityItem = new WinForms.ToolStripMenuItem("Hiển thị Máy ném bóng") { CheckOnClick = false };
        _ballLauncherVisibilityItem.Click += (_, _) => ToggleBallLauncherVisibilityRequested?.Invoke();

        _bathTubVisibilityItem = new WinForms.ToolStripMenuItem("Hiển thị Bồn tắm bong bóng") { CheckOnClick = false };
        _bathTubVisibilityItem.Click += (_, _) => ToggleBathTubVisibilityRequested?.Invoke();

        _sleepBedVisibilityItem = new WinForms.ToolStripMenuItem("Hiển thị Nệm ngủ ấm") { CheckOnClick = false };
        _sleepBedVisibilityItem.Click += (_, _) => ToggleSleepBedVisibilityRequested?.Invoke();

        _laserModeItem = new WinForms.ToolStripMenuItem("Bật tia laser đùa với pet") { CheckOnClick = false };
        _laserModeItem.Click += (_, _) => ToggleLaserModeRequested?.Invoke();


        var seasonMenu = new WinForms.ToolStripMenuItem("Khung nền 4 mùa");
        var seasonEntries = new (SeasonThemeMode Mode, string Label)[]
        {
            (SeasonThemeMode.Auto, "Tự động đổi mùa (mỗi 15 phút)"),
            (SeasonThemeMode.Spring, "Mùa Xuân (Hoa anh đào)"),
            (SeasonThemeMode.Summer, "Mùa Hạ (Nắng hè xanh mát)"),
            (SeasonThemeMode.Autumn, "Mùa Thu (Lá phong vàng)"),
            (SeasonThemeMode.Winter, "Mùa Đông (Tuyết rơi ấm áp)"),
            (SeasonThemeMode.Off, "Tắt khung nền mùa")
        };
        foreach (var entry in seasonEntries)
        {
            var mode = entry.Mode;
            var sItem = new WinForms.ToolStripMenuItem(entry.Label) { CheckOnClick = false };
            sItem.Click += (_, _) => SeasonModeSelected?.Invoke(mode);
            _seasonItems[mode] = sItem;
            seasonMenu.DropDownItems.Add(sItem);
        }

        _alwaysOnTopItem = new WinForms.ToolStripMenuItem("Luôn nổi trên cùng (Always-on-top)") { CheckOnClick = false };
        _alwaysOnTopItem.Click += (_, _) => ToggleAlwaysOnTopRequested?.Invoke();

        _autoStartItem = new WinForms.ToolStripMenuItem("Khởi động cùng Windows") { CheckOnClick = false };
        _autoStartItem.Click += (_, _) => ToggleAutoStartRequested?.Invoke();

        var exitItem = new WinForms.ToolStripMenuItem("Thoát ứng dụng");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(spawnMenu);
        menu.Items.Add(_laserModeItem);
        menu.Items.Add(seasonMenu);
        _play.Click += (_,_) => TogglePlayground?.Invoke();
        _weather.Click += (_,_) => ToggleWeather?.Invoke();
        _autoHideItems.Click += (_,_) => ToggleAutoHideItems?.Invoke();
        _hideAllItems.Click += (_,_) => HideAllItemsRequested?.Invoke();
        menu.Items.Add(_weather);
        menu.Items.Add(_play);
        menu.Items.Add(_autoHideItems);
        menu.Items.Add(_hideAllItems);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        _clearPets.Click += (_, _) => ClearPetsRequested?.Invoke();
        menu.Items.Add(_clearPets);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(_visibilityItem);
        menu.Items.Add(_houseVisibilityItem);
        menu.Items.Add(_foodTrayVisibilityItem);
        menu.Items.Add(_ballLauncherVisibilityItem);
        menu.Items.Add(_bathTubVisibilityItem);
        menu.Items.Add(_sleepBedVisibilityItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(_alwaysOnTopItem);
        menu.Items.Add(_autoStartItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(UpdateItem);
        menu.Items.Add(HistoryItem);
        menu.Items.Add(exitItem);

        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = StudioSpriteLoader.CreateTrayIcon(),
            Text = "DesktopPet — Thú Ảo 2D Cartoon",
            Visible = true,
            ContextMenuStrip = menu
        };

        // Double-click toggles desktop visibility cleanly without opening any window
        _notifyIcon.DoubleClick += (_, _) => ToggleVisibilityRequested?.Invoke();
    }

    public void UpdateMenuState(
        AppSettings settings,
        PetHouseState house,
        PetFoodTrayState foodTray,
        PetBallLauncherState ballLauncher,
        PetBathTubState bathTub,
        PetSleepBedState sleepBed,
        bool isLaserActive,
        bool hasPets,
        SeasonThemeMode? activeSeason = null)
    {
        _clearPets.Enabled = hasPets;
        _play.Checked = settings.PlaygroundVisible;
        _weather.Checked = settings.WeatherEnabled;
        _autoHideItems.Checked = settings.AutoHideItemsOnHover;
        _hideAllItems.Enabled = settings.PlaygroundVisible || house.IsVisible || foodTray.IsVisible ||
            ballLauncher.IsVisible || bathTub.IsVisible || sleepBed.IsVisible;
        _visibilityItem.Checked = settings.PetsVisible;
        _houseVisibilityItem.Checked = house.IsVisible;
        _foodTrayVisibilityItem.Checked = foodTray.IsVisible;
        _ballLauncherVisibilityItem.Checked = ballLauncher.IsVisible;
        _bathTubVisibilityItem.Checked = bathTub.IsVisible;
        _sleepBedVisibilityItem.Checked = sleepBed.IsVisible;
        _laserModeItem.Checked = isLaserActive;
        if (_seasonItems.TryGetValue(SeasonThemeMode.Auto, out var autoSeasonItem))
        {
            autoSeasonItem.Text = settings.SeasonMode == SeasonThemeMode.Auto && activeSeason.HasValue
                ? $"Tự động đổi mùa (mỗi 15 phút — {SeasonResolver.GetSeasonLabel(activeSeason.Value)})"
                : "Tự động đổi mùa (mỗi 15 phút)";
        }
        foreach (var (mode, item) in _seasonItems)
        {
            item.Checked = settings.SeasonMode == mode;
        }
        _alwaysOnTopItem.Checked = settings.WindowLayerMode == WindowLayerMode.AlwaysOnTop;
        _autoStartItem.Checked = settings.StartWithWindows;
    }

    public void ShowBalloon(string title, string message)
    {
        try
        {
            _notifyIcon.ShowBalloonTip(3000, title, message, WinForms.ToolTipIcon.Info);
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Icon?.Dispose();
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
    }
}


