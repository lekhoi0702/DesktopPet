using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Image = System.Windows.Controls.Image;
using Cursors = System.Windows.Input.Cursors;
using MenuItem = System.Windows.Controls.MenuItem;
using ContextMenu = System.Windows.Controls.ContextMenu;

namespace DesktopPet.App.Rendering;

public sealed class PlaygroundLayer : Canvas
{
    private const double DragThresholdPx = 5.0;

    private readonly Canvas[] _toys = [new(), new(), new()];
    private readonly ScaleTransform[] _scales = [new(1, 1), new(1, 1), new(1, 1)];
    private readonly double[] _opacities = [1.0, 1.0, 1.0];
    private readonly RotateTransform _seat = new(0, 33, 5);
    private readonly RotateTransform _board = new(0, 90, 25);
    private double _lastWidth, _lastHeight;

    private Ride? _activeDragToy;
    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartX;
    private double _dragStartY;

    public event Action<Ride>? Requested;
    public event Action<Ride, double, double>? ToyMoved;
    public event Action? ToyDragEnded;
    public event Action? ResetLayoutRequested;
    public event Action? HideRequested;

    public PlaygroundLayer()
    {
        foreach (var kind in Enum.GetValues<Ride>())
        {
            var index = (int)kind;
            var toy = _toys[index];
            toy.Width = PlaySession.ToyBaseWidth;
            toy.Height = PlaySession.ToyBaseHeight;
            toy.RenderTransform = _scales[index];
            toy.Cursor = Cursors.Hand;
            toy.ToolTip = kind switch
            {
                Ride.Swing => "Xích đu • Click để gọi pet chơi, kéo để di dời",
                Ride.Slide => "Cầu trượt • Click để gọi pet chơi, kéo để di dời",
                _ => "Bập bênh • Click để gọi 2 pet chơi, kéo để di dời"
            };
            toy.ContextMenu = CreateContextMenu(kind);

            var currentKind = kind;
            toy.MouseLeftButtonDown += (_, e) => OnToyMouseDown(toy, currentKind, e);
            toy.MouseMove += (_, e) => OnToyMouseMove(currentKind, e);
            toy.MouseLeftButtonUp += (_, e) => OnToyMouseUp(toy, currentKind, e);
            toy.LostMouseCapture += (_, _) =>
            {
                if (_activeDragToy == currentKind)
                {
                    _pointerDown = false;
                    _dragging = false;
                    _activeDragToy = null;
                }
            };

            Children.Add(toy);
        }

        Image Add(Ride kind, string name, double x, double y, double w, double h)
        {
            var sprite = new Image { Source = StudioSpriteLoader.PlayArt(name), Width = w, Height = h, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.HighQuality);
            SetLeft(sprite, x);
            SetTop(sprite, y);
            _toys[(int)kind].Children.Add(sprite);
            return sprite;
        }

        Add(Ride.Swing, "frame", 0, 0, 180, 116);
        var seat = Add(Ride.Swing, "chair", 57, 9, 66, 97);
        seat.RenderTransform = _seat;
        Add(Ride.Slide, "slide", 0, 17, 180, 99);
        Add(Ride.Seesaw, "base", 60, 74, 60, 42);
        Add(Ride.Seesaw, "board", 0, 61, 180, 34).RenderTransform = _board;
    }

    private ContextMenu CreateContextMenu(Ride kind)
    {
        var label = kind switch
        {
            Ride.Swing => "Xích đu",
            Ride.Slide => "Cầu trượt",
            _ => "Bập bênh"
        };
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = label, IsEnabled = false, FontWeight = FontWeights.Bold });
        menu.Items.Add(new Separator());

        var playItem = new MenuItem { Header = kind == Ride.Seesaw ? "Gọi 2 bé tới chơi bập bênh" : $"Gọi bé tới chơi {label.ToLowerInvariant()}" };
        playItem.Click += (_, _) => Requested?.Invoke(kind);
        menu.Items.Add(playItem);

        var resetItem = new MenuItem { Header = "Đặt lại vị trí khu vui chơi" };
        resetItem.Click += (_, _) => ResetLayoutRequested?.Invoke();
        menu.Items.Add(resetItem);

        menu.Items.Add(new Separator());

        var hideItem = new MenuItem { Header = "Ẩn khu vui chơi" };
        hideItem.Click += (_, _) => HideRequested?.Invoke();
        menu.Items.Add(hideItem);
        return menu;
    }

    private void OnToyMouseDown(Canvas toy, Ride kind, MouseButtonEventArgs e)
    {
        _activeDragToy = kind;
        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartX = GetLeft(toy);
        _dragStartY = GetTop(toy);
        if (double.IsNaN(_dragStartX)) _dragStartX = 0;
        if (double.IsNaN(_dragStartY)) _dragStartY = 0;
        toy.CaptureMouse();
        e.Handled = true;
    }

    private void OnToyMouseMove(Ride kind, System.Windows.Input.MouseEventArgs e)
    {
        if (!_pointerDown || _activeDragToy != kind) return;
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
            ToyMoved?.Invoke(kind, _dragStartX + dipDx, _dragStartY + dipDy);
        }
    }

    private void OnToyMouseUp(Canvas toy, Ride kind, MouseButtonEventArgs e)
    {
        if (!_pointerDown || _activeDragToy != kind) return;
        _pointerDown = false;
        _activeDragToy = null;
        toy.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            ToyDragEnded?.Invoke();
        }
        else
        {
            Requested?.Invoke(kind);
        }

        e.Handled = true;
    }

    public void Draw(
        WorkAreaRect area,
        PlaySession? session,
        bool show,
        PlaySession? board = null,
        PlaygroundState? playground = null,
        bool autoHideOnHover = false,
        bool altKeyDown = false,
        bool anyPetDragging = false,
        double? cursorX = null,
        double? cursorY = null,
        double dtSeconds = 0.016)
    {
        Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        if (_lastWidth != area.Width || _lastHeight != area.Height)
        {
            _lastWidth = Width = area.Width;
            _lastHeight = Height = area.Height;
        }

        double k = PlaySession.Scale(area);
        double toyW = PlaySession.ToyBaseWidth * k;
        double toyH = PlaySession.ToyBaseHeight * k;
        double dt = Math.Clamp(dtSeconds, 0, 0.1);
        foreach (var kind in Enum.GetValues<Ride>())
        {
            var index = (int)kind;
            var toy = _toys[index];
            if (Math.Abs(_scales[index].ScaleX - k) > 0.0001)
            {
                _scales[index].ScaleX = k;
                _scales[index].ScaleY = k;
            }

            double left, top;
            var saved = playground is not null ? DesktopWorldEngine.GetToyState(playground, kind) : null;
            if (saved is not null && saved.PositionX >= 0 && saved.PositionY >= 0)
            {
                left = saved.PositionX;
                top = saved.PositionY;
            }
            else
            {
                (left, top) = PlaySession.DefaultPosition(kind, area);
            }

            if (double.IsNaN(GetLeft(toy)) || Math.Abs(GetLeft(toy) - left) > 0.01)
                SetLeft(toy, left);
            if (double.IsNaN(GetTop(toy)) || Math.Abs(GetTop(toy) - top) > 0.01)
                SetTop(toy, top);

            bool draggingThis = _activeDragToy == kind && (_pointerDown || _dragging);
            bool menuOpen = toy.ContextMenu?.IsOpen == true;
            bool interactive = ItemHoverPolicy.IsInteractive(autoHideOnHover, altKeyDown, draggingThis, menuOpen);
            if (toy.IsHitTestVisible != interactive)
                toy.IsHitTestVisible = interactive;

            bool hide = ItemHoverPolicy.ShouldHide(
                autoHideOnHover, altKeyDown, draggingThis, menuOpen, anyPetDragging,
                cursorX, cursorY, left, top, toyW, toyH);
            _opacities[index] = SeasonMotion.Fade(_opacities[index], hide ? 0.0 : 1.0, dt);
            toy.Opacity = _opacities[index];
        }

        _seat.Angle = session?.Kind == Ride.Swing ? session.Angle : 0;
        _board.Angle = board?.Angle ?? (session?.Kind == Ride.Seesaw ? session.Angle : 0);
    }
}
