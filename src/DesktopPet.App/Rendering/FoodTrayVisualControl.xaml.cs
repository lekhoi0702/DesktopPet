using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using MenuItem = System.Windows.Controls.MenuItem;

namespace DesktopPet.App.Rendering;

public partial class FoodTrayVisualControl : System.Windows.Controls.UserControl
{
    private const double DragThresholdPx = 5.0;

    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartX;
    private double _dragStartY;
    private PetFoodTrayState? _lastTray;

    public event Action? TrayClicked;
    public event Action<double, double>? TrayMoved;
    public event Action? TrayDragEnded;
    public event Action<FoodType>? RefillRequested;
    public event Action? EmptyTrayRequested;
    public event Action? HideTrayRequested;

    public FoodTrayVisualControl()
    {
        InitializeComponent();
        TrayImage.Width = DesktopWorldEngine.FoodTrayWidthPx;
        TrayImage.Height = DesktopWorldEngine.FoodTrayHeightPx;
        RootCanvas.Width = TrayImage.Width;
        RootCanvas.Height = TrayImage.Height;
        TrayImage.ContextMenu = new System.Windows.Controls.ContextMenu();
        TrayImage.ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public bool IsInteracting => _pointerDown || _dragging || (TrayImage.ContextMenu?.IsOpen == true);

    public void SetClickThroughMode(bool interactive)
    {
        if (IsHitTestVisible != interactive)
        {
            IsHitTestVisible = interactive;
            if (!interactive) HoverBadge.Visibility = Visibility.Collapsed;
        }
    }

    public void UpdateVisual(PetFoodTrayState tray, int frameIndex)
    {
        _lastTray = tray;
        var hasFood = tray.FoodType.HasValue && tray.ServingsRemaining > 0;
        TrayImage.Source = StudioSpriteLoader.GetFoodTraySprite(hasFood);

        if (tray.ServingsRemaining > 0 && tray.FoodType.HasValue)
        {
            var foodName = FoodCatalog.Get(tray.FoodType.Value).DisplayName;
            HoverBadgeText.Text = $"Khay đồ ăn • {foodName} ({tray.ServingsRemaining}/{PetFoodTrayState.MaxServings})";
        }
        else
        {
            HoverBadgeText.Text = "Khay đồ ăn • Đang trống (Click đổ đầy!)";
        }
    }

    private void RefreshContextMenu()
    {
        var menu = TrayImage.ContextMenu;
        if (menu is null || _lastTray is null) return;

        menu.Items.Clear();
        var header = _lastTray.ServingsRemaining > 0 && _lastTray.FoodType.HasValue
            ? $"Khay đồ ăn: {FoodCatalog.Get(_lastTray.FoodType.Value).DisplayName} ({_lastTray.ServingsRemaining}/{PetFoodTrayState.MaxServings} phần)"
            : "Khay đồ ăn (Đang trống)";
        menu.Items.Add(new MenuItem { Header = header, IsEnabled = false, FontWeight = FontWeights.Bold });
        menu.Items.Add(new Separator());

        foreach (var food in FoodCatalog.All)
        {
            var f = food;
            var icon = new System.Windows.Controls.Image
            {
                Source = VectorDrawingFactory.GetFoodImage(f.Type),
                Width = 18,
                Height = 18
            };
            RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);
            var item = new MenuItem
            {
                Header = $"Đổ đầy {f.DisplayName} (+{f.SatietyGain:0} No, +{f.HappinessGain:0} Vui, +{f.ExpGain} EXP)",
                Icon = icon
            };
            item.Click += (_, _) => RefillRequested?.Invoke(f.Type);
            menu.Items.Add(item);
        }

        menu.Items.Add(new Separator());

        var emptyItem = new MenuItem
        {
            Header = "Dọn sạch khay",
            IsEnabled = _lastTray.ServingsRemaining > 0
        };
        emptyItem.Click += (_, _) => EmptyTrayRequested?.Invoke();
        menu.Items.Add(emptyItem);

        var hideItem = new MenuItem { Header = "Ẩn khay đồ ăn" };
        hideItem.Click += (_, _) => HideTrayRequested?.Invoke();
        menu.Items.Add(hideItem);
    }

    private void TrayImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_lastTray is null) return;
        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartX = _lastTray.PositionX;
        _dragStartY = _lastTray.PositionY;
        TrayImage.CaptureMouse();
        e.Handled = true;
    }

    private void TrayImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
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
            TrayMoved?.Invoke(_dragStartX + dipDx, _dragStartY + dipDy);
        }
    }

    private void TrayImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        TrayImage.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            TrayDragEnded?.Invoke();
        }
        else
        {
            TrayClicked?.Invoke();
        }

        e.Handled = true;
    }

    private void TrayImage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Visible;
        RepositionBadge();
    }

    private void TrayImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Collapsed;
    }

    private void HoverBadge_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RepositionBadge();
    }

    private void RepositionBadge()
    {
        Canvas.SetLeft(HoverBadge, (TrayImage.Width - HoverBadge.ActualWidth) / 2.0);
        Canvas.SetTop(HoverBadge, -HoverBadge.ActualHeight - 4.0);
    }
}
