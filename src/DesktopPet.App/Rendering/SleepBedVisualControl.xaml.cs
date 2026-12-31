using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using MenuItem = System.Windows.Controls.MenuItem;

namespace DesktopPet.App.Rendering;

public partial class SleepBedVisualControl : System.Windows.Controls.UserControl
{
    private const double DragThresholdPx = 5.0;

    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartX;
    private double _dragStartY;
    private PetSleepBedState? _lastBed;
    private bool _hasSleeper;

    public event Action? BedClicked;
    public event Action<double, double>? BedMoved;
    public event Action? BedDragEnded;
    public event Action? HideBedRequested;

    public SleepBedVisualControl()
    {
        InitializeComponent();
        BedImage.Width = DesktopWorldEngine.SleepBedWidthPx;
        BedImage.Height = DesktopWorldEngine.SleepBedHeightPx;
        RootCanvas.Width = BedImage.Width;
        RootCanvas.Height = BedImage.Height;
        BedImage.ContextMenu = new System.Windows.Controls.ContextMenu();
        BedImage.ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public bool IsInteracting => _pointerDown || _dragging || (BedImage.ContextMenu?.IsOpen == true);

    public void SetClickThroughMode(bool interactive)
    {
        if (IsHitTestVisible != interactive)
        {
            IsHitTestVisible = interactive;
            if (!interactive) HoverBadge.Visibility = Visibility.Collapsed;
        }
    }

    public void UpdateVisual(PetSleepBedState bed, bool hasSleeper)
    {
        _lastBed = bed;
        _hasSleeper = hasSleeper;
        BedImage.Source = StudioSpriteLoader.GetSleepBedSprite(hasSleeper);

        HoverBadgeText.Text = hasSleeper
            ? "Nệm ngủ ấm • Bé đang ngủ khò khò (Click đánh thức)"
            : "Nệm ngủ ấm • Kéo pet thả vào hoặc click gọi lên ngủ!";
    }

    private void RefreshContextMenu()
    {
        var menu = BedImage.ContextMenu;
        if (menu is null) return;

        menu.Items.Clear();
        menu.Items.Add(new MenuItem { Header = "Nệm ngủ ấm áp", IsEnabled = false, FontWeight = FontWeights.Bold });
        menu.Items.Add(new Separator());

        var actionItem = new MenuItem
        {
            Header = _hasSleeper ? "Đánh thức bé dậy chơi" : "Gọi một bé lên nệm ngủ"
        };
        actionItem.Click += (_, _) => BedClicked?.Invoke();
        menu.Items.Add(actionItem);

        menu.Items.Add(new Separator());

        var hideItem = new MenuItem { Header = "Ẩn nệm ngủ ấm" };
        hideItem.Click += (_, _) => HideBedRequested?.Invoke();
        menu.Items.Add(hideItem);
    }

    private void BedImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_lastBed is null) return;
        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartX = _lastBed.PositionX;
        _dragStartY = _lastBed.PositionY;
        BedImage.CaptureMouse();
        e.Handled = true;
    }

    private void BedImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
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
            BedMoved?.Invoke(_dragStartX + dipDx, _dragStartY + dipDy);
        }
    }

    private void BedImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        BedImage.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            BedDragEnded?.Invoke();
        }
        else
        {
            BedClicked?.Invoke();
        }

        e.Handled = true;
    }

    private void BedImage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Visible;
        RepositionBadge();
    }

    private void BedImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Collapsed;
    }

    private void HoverBadge_SizeChanged(object sender, SizeChangedEventArgs e) => RepositionBadge();

    private void RepositionBadge()
    {
        Canvas.SetLeft(HoverBadge, (BedImage.Width - HoverBadge.ActualWidth) / 2.0);
        Canvas.SetTop(HoverBadge, -HoverBadge.ActualHeight - 4.0);
    }
}
