using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using MenuItem = System.Windows.Controls.MenuItem;

namespace DesktopPet.App.Rendering;

public partial class BathTubVisualControl : System.Windows.Controls.UserControl
{
    private const double DragThresholdPx = 5.0;

    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartX;
    private double _dragStartY;
    private PetBathTubState? _lastBath;
    private long _lastSplashTick = -10_000;
    private readonly ScaleTransform _splashScale = new(1.0, 1.0);

    public event Action? BathClicked;
    public event Action<double, double>? BathMoved;
    public event Action? BathDragEnded;
    public event Action? HideBathRequested;

    public BathTubVisualControl()
    {
        InitializeComponent();
        BathImage.Width = DesktopWorldEngine.BathTubWidthPx;
        BathImage.Height = DesktopWorldEngine.BathTubHeightPx;
        RootCanvas.Width = BathImage.Width;
        RootCanvas.Height = BathImage.Height;
        BathImage.RenderTransform = _splashScale;
        BathImage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.9);

        BathImage.ContextMenu = new System.Windows.Controls.ContextMenu();
        BathImage.ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public bool IsInteracting => _pointerDown || _dragging || (BathImage.ContextMenu?.IsOpen == true);

    public void SetClickThroughMode(bool interactive)
    {
        if (IsHitTestVisible != interactive)
        {
            IsHitTestVisible = interactive;
            if (!interactive) HoverBadge.Visibility = Visibility.Collapsed;
        }
    }

    public void UpdateVisual(PetBathTubState bathTub, bool hasBathingPet)
    {
        _lastBath = bathTub;
        var splashElapsed = (Environment.TickCount64 - _lastSplashTick) / 1000.0;
        var isSplashing = splashElapsed >= 0 && splashElapsed < 0.4;

        BathImage.Source = StudioSpriteLoader.GetBathTubSprite(hasBathingPet || isSplashing);

        if (isSplashing)
        {
            var t = splashElapsed / 0.4;
            var pop = Math.Sin(t * Math.PI) * 0.06;
            _splashScale.ScaleX = 1.0 + pop;
            _splashScale.ScaleY = 1.0 - pop;
        }
        else
        {
            _splashScale.ScaleX = 1.0;
            _splashScale.ScaleY = 1.0;
        }

        HoverBadgeText.Text = hasBathingPet
            ? "Bồn tắm bong bóng • Bé đang tắm sạch bong~"
            : "Bồn tắm bong bóng • Kéo pet thả vào hoặc click tắm!";
    }

    private void RefreshContextMenu()
    {
        var menu = BathImage.ContextMenu;
        if (menu is null) return;

        menu.Items.Clear();
        menu.Items.Add(new MenuItem { Header = "Bồn tắm bong bóng", IsEnabled = false, FontWeight = FontWeights.Bold });
        menu.Items.Add(new Separator());

        var splashItem = new MenuItem { Header = "Gọi bé vào tắm bong bóng (+18 Vui, +15 HP)" };
        splashItem.Click += (_, _) =>
        {
            _lastSplashTick = Environment.TickCount64;
            BathClicked?.Invoke();
        };
        menu.Items.Add(splashItem);

        menu.Items.Add(new Separator());

        var hideItem = new MenuItem { Header = "Ẩn bồn tắm bong bóng" };
        hideItem.Click += (_, _) => HideBathRequested?.Invoke();
        menu.Items.Add(hideItem);
    }

    private void BathImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_lastBath is null) return;
        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartX = _lastBath.PositionX;
        _dragStartY = _lastBath.PositionY;
        BathImage.CaptureMouse();
        e.Handled = true;
    }

    private void BathImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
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
            BathMoved?.Invoke(_dragStartX + dipDx, _dragStartY + dipDy);
        }
    }

    private void BathImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        BathImage.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            BathDragEnded?.Invoke();
        }
        else
        {
            _lastSplashTick = Environment.TickCount64;
            BathClicked?.Invoke();
        }

        e.Handled = true;
    }

    private void BathImage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Visible;
        RepositionBadge();
    }

    private void BathImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Collapsed;
    }

    private void HoverBadge_SizeChanged(object sender, SizeChangedEventArgs e) => RepositionBadge();

    private void RepositionBadge()
    {
        Canvas.SetLeft(HoverBadge, (BathImage.Width - HoverBadge.ActualWidth) / 2.0);
        Canvas.SetTop(HoverBadge, -HoverBadge.ActualHeight - 4.0);
    }
}
