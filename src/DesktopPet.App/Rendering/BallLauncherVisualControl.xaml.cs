using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using MenuItem = System.Windows.Controls.MenuItem;

namespace DesktopPet.App.Rendering;

public partial class BallLauncherVisualControl : System.Windows.Controls.UserControl
{
    private const double DragThresholdPx = 5.0;
    private const double FireAnimDurationSeconds = 0.34;

    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartX;
    private double _dragStartY;
    private PetBallLauncherState? _lastLauncher;
    private long _lastFireTick = -10_000;

    private readonly ScaleTransform _recoilScale = new(1.0, 1.0);
    private readonly TranslateTransform _recoilShift = new();

    public event Action? LauncherClicked;
    public event Action<double, double>? LauncherMoved;
    public event Action? LauncherDragEnded;
    public event Action? HideLauncherRequested;

    public BallLauncherVisualControl()
    {
        InitializeComponent();
        LauncherImage.Width = DesktopWorldEngine.BallLauncherWidthPx;
        LauncherImage.Height = DesktopWorldEngine.BallLauncherHeightPx;
        RootCanvas.Width = LauncherImage.Width;
        RootCanvas.Height = LauncherImage.Height;

        var tg = new TransformGroup();
        tg.Children.Add(_recoilScale);
        tg.Children.Add(_recoilShift);
        LauncherImage.RenderTransform = tg;
        LauncherImage.RenderTransformOrigin = new System.Windows.Point(0.55, 0.92);

        LauncherImage.ContextMenu = new System.Windows.Controls.ContextMenu();
        LauncherImage.ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public bool IsInteracting => _pointerDown || _dragging || (LauncherImage.ContextMenu?.IsOpen == true);

    public void SetClickThroughMode(bool interactive)
    {
        if (IsHitTestVisible != interactive)
        {
            IsHitTestVisible = interactive;
            if (!interactive) HoverBadge.Visibility = Visibility.Collapsed;
        }
    }

    public void TriggerFireAnimation()
    {
        _lastFireTick = Environment.TickCount64;
    }

    public void UpdateVisual(PetBallLauncherState launcher, bool facingRight)
    {
        _lastLauncher = launcher;

        var elapsedSinceFire = (Environment.TickCount64 - _lastFireTick) / 1000.0;
        var isFiring = elapsedSinceFire >= 0 && elapsedSinceFire < FireAnimDurationSeconds;

        LauncherImage.Source = StudioSpriteLoader.GetBallLauncherSprite(isFiring, facingRight);

        if (isFiring)
        {
            // Bouncy cartoon recoil squash-and-pop back
            var t = elapsedSinceFire / FireAnimDurationSeconds;
            var impulse = Math.Sin(t * Math.PI) * (1.0 - t * 0.45);
            var recoilDir = facingRight ? -1.0 : 1.0;
            _recoilScale.ScaleX = 1.0 + 0.09 * impulse;
            _recoilScale.ScaleY = 1.0 - 0.09 * impulse;
            _recoilShift.X = recoilDir * 4.5 * impulse;
            _recoilShift.Y = 0;
        }
        else
        {
            _recoilScale.ScaleX = 1.0;
            _recoilScale.ScaleY = 1.0;
            _recoilShift.X = 0;
            _recoilShift.Y = 0;
        }
    }

    private void RefreshContextMenu()
    {
        var menu = LauncherImage.ContextMenu;
        if (menu is null) return;

        menu.Items.Clear();
        menu.Items.Add(new MenuItem { Header = "Máy ném bóng tự động", IsEnabled = false, FontWeight = FontWeights.Bold });
        menu.Items.Add(new Separator());

        var fireIcon = new System.Windows.Controls.Image
        {
            Source = StudioSpriteLoader.GetBallSprite(),
            Width = 18,
            Height = 18
        };
        RenderOptions.SetBitmapScalingMode(fireIcon, BitmapScalingMode.HighQuality);

        var fireItem = new MenuItem
        {
            Header = "Bắn bóng ngay!",
            Icon = fireIcon
        };
        fireItem.Click += (_, _) =>
        {
            TriggerFireAnimation();
            LauncherClicked?.Invoke();
        };
        menu.Items.Add(fireItem);

        menu.Items.Add(new Separator());

        var hideItem = new MenuItem { Header = "Ẩn máy ném bóng" };
        hideItem.Click += (_, _) => HideLauncherRequested?.Invoke();
        menu.Items.Add(hideItem);
    }

    private void LauncherImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_lastLauncher is null) return;
        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartX = _lastLauncher.PositionX;
        _dragStartY = _lastLauncher.PositionY;
        LauncherImage.CaptureMouse();
        e.Handled = true;
    }

    private void LauncherImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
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
            LauncherMoved?.Invoke(_dragStartX + dipDx, _dragStartY + dipDy);
        }
    }

    private void LauncherImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        LauncherImage.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            LauncherDragEnded?.Invoke();
        }
        else
        {
            TriggerFireAnimation();
            LauncherClicked?.Invoke();
        }

        e.Handled = true;
    }

    private void LauncherImage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Visible;
        RepositionBadge();
    }

    private void LauncherImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Collapsed;
    }

    private void HoverBadge_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RepositionBadge();
    }

    private void RepositionBadge()
    {
        Canvas.SetLeft(HoverBadge, (LauncherImage.Width - HoverBadge.ActualWidth) / 2.0);
        Canvas.SetTop(HoverBadge, -HoverBadge.ActualHeight - 4.0);
    }
}
