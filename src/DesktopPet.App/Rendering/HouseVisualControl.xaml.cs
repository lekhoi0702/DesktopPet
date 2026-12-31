using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using MenuItem = System.Windows.Controls.MenuItem;

namespace DesktopPet.App.Rendering;

public partial class HouseVisualControl : System.Windows.Controls.UserControl
{
    private const double DragThresholdPx = 5.0;

    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartX;
    private double _dragStartY;
    private PetHouseState? _lastHouse;
    private int _occupantCount;
    private string _occupantNames = string.Empty;

    public event Action? HouseClicked;
    public event Action<double, double>? HouseMoved;
    public event Action? HouseDragEnded;
    public event Action? CallAllHomeRequested;
    public event Action? CallPetsOutRequested;
    public event Action? HideHouseRequested;
    public event Action<PetSpecies>? QuickSpawnRequested;

    public HouseVisualControl()
    {
        InitializeComponent();
        HouseImage.Width = DesktopWorldEngine.HouseWidthPx;
        HouseImage.Height = DesktopWorldEngine.HouseHeightPx;
        RootCanvas.Width = HouseImage.Width;
        RootCanvas.Height = HouseImage.Height;
        HouseImage.ContextMenu = new System.Windows.Controls.ContextMenu();
        HouseImage.ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public double HouseVisualWidth => HouseImage.Width;
    public double HouseVisualHeight => HouseImage.Height;
    public bool IsInteracting => _pointerDown || _dragging || (HouseImage.ContextMenu?.IsOpen == true);

    public void SetClickThroughMode(bool interactive)
    {
        if (IsHitTestVisible != interactive)
        {
            IsHitTestVisible = interactive;
            if (!interactive) HoverBadge.Visibility = Visibility.Collapsed;
        }
    }

    public void UpdateVisual(PetHouseState house, IReadOnlyList<PetEntity> occupants, int frameIndex, bool night = false)
    {
        _lastHouse = house;
        _occupantCount = occupants.Count;
        _occupantNames = occupants.Count > 0 ? string.Join(", ", occupants.Select(p => p.Name)) : string.Empty;

        var isOccupied = _occupantCount > 0;
        HouseImage.Source = StudioSpriteLoader.GetHouseSprite(isOccupied || night);

        HoverBadgeText.Text = isOccupied
            ? $"Nhà của Pet • {_occupantNames} đang nghỉ (Click gọi ra)"
            : "Nhà của Pet • Kéo pet thả vào để nghỉ ấm";
    }

    private void RefreshContextMenu()
    {
        var menu = HouseImage.ContextMenu;
        if (menu is null) return;

        menu.Items.Clear();
        var title = _occupantCount > 0
            ? $"Nhà của Pet ({_occupantCount} bé đang nghỉ: {_occupantNames})"
            : "Nhà của Pet (Đang trống)";
        menu.Items.Add(new MenuItem { Header = title, IsEnabled = false, FontWeight = FontWeights.Bold });
        menu.Items.Add(new Separator());

        var callOutItem = new MenuItem
        {
            Header = "Gọi pet ra chơi",
            IsEnabled = _occupantCount > 0
        };
        callOutItem.Click += (_, _) => CallPetsOutRequested?.Invoke();
        menu.Items.Add(callOutItem);

        var callHomeItem = new MenuItem { Header = "Gọi tất cả pet về nhà nghỉ" };
        callHomeItem.Click += (_, _) => CallAllHomeRequested?.Invoke();
        menu.Items.Add(callHomeItem);

        menu.Items.Add(new Separator());

        var pepeIcon = new System.Windows.Controls.Image
        {
            Source = StudioSpriteLoader.GetPetMenuPreview(PetSpecies.Pepe),
            Width = 18,
            Height = 18
        };
        RenderOptions.SetBitmapScalingMode(pepeIcon, BitmapScalingMode.HighQuality);
        var spawnPepeItem = new MenuItem
        {
            Header = $"Thả thêm {PetVisualControl.GetSpeciesLabel(PetSpecies.Pepe)}",
            Icon = pepeIcon
        };
        spawnPepeItem.Click += (_, _) => QuickSpawnRequested?.Invoke(PetSpecies.Pepe);
        menu.Items.Add(spawnPepeItem);

        var hazenIcon = new System.Windows.Controls.Image
        {
            Source = StudioSpriteLoader.GetPetMenuPreview(PetSpecies.Hazen),
            Width = 18,
            Height = 18
        };
        RenderOptions.SetBitmapScalingMode(hazenIcon, BitmapScalingMode.HighQuality);
        var spawnHazenItem = new MenuItem
        {
            Header = $"Thả thêm {PetVisualControl.GetSpeciesLabel(PetSpecies.Hazen)}",
            Icon = hazenIcon
        };
        spawnHazenItem.Click += (_, _) => QuickSpawnRequested?.Invoke(PetSpecies.Hazen);
        menu.Items.Add(spawnHazenItem);

        var hideItem = new MenuItem { Header = "Ẩn ngôi nhà" };
        hideItem.Click += (_, _) => HideHouseRequested?.Invoke();
        menu.Items.Add(hideItem);
    }

    private void HouseImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_lastHouse is null) return;
        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartX = _lastHouse.PositionX;
        _dragStartY = _lastHouse.PositionY;
        HouseImage.CaptureMouse();
        e.Handled = true;
    }

    private void HouseImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_pointerDown) return;
        var currentScreen = PointToScreen(e.GetPosition(this));
        var dx = currentScreen.X - _downScreenPos.X;
        var dy = currentScreen.Y - _downScreenPos.Y;

        if (!_dragging && Math.Sqrt(dx * dx + dy * dy) >= DragThresholdPx)
        {
            _dragging = true;
        }

        if (_dragging)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var dipDx = dx / Math.Max(0.1, dpi.DpiScaleX);
            var dipDy = dy / Math.Max(0.1, dpi.DpiScaleY);
            HouseMoved?.Invoke(_dragStartX + dipDx, _dragStartY + dipDy);
        }
    }

    private void HouseImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        HouseImage.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            HouseDragEnded?.Invoke();
        }
        else
        {
            HouseClicked?.Invoke();
        }

        e.Handled = true;
    }

    private void HouseImage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Visible;
        RepositionBadge();
    }

    private void HouseImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Collapsed;
    }

    private void HoverBadge_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RepositionBadge();
    }

    private void RepositionBadge()
    {
        Canvas.SetLeft(HoverBadge, (HouseImage.Width - HoverBadge.ActualWidth) / 2.0);
        Canvas.SetTop(HoverBadge, -HoverBadge.ActualHeight - 4.0);
    }
}


