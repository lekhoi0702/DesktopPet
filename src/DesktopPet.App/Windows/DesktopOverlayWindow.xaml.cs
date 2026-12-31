using DesktopPet.Core.Services;
using System.Windows;
using System.Windows.Controls;
using DesktopPet.App.Interop;
using DesktopPet.App.Rendering;
using DesktopPet.Core.Models;
using Microsoft.Win32;

namespace DesktopPet.App.Windows;

public partial class DesktopOverlayWindow : Window
{
    private readonly Win32WindowInterop _win32Interop = new();
    private readonly HashSet<Guid> _activeIds = [];
    private readonly Dictionary<Guid, PetVisualControl> _petControls = [];
    private readonly PlaygroundLayer _playground = new();
    public PlaygroundLayer Playground => _playground;
    private readonly PairImpactLayer _pairImpactLayer = new();
    private readonly SeasonalOverlayControl _seasonalOverlay = new();
    private readonly HouseVisualControl _houseControl = new();
    private readonly FoodTrayVisualControl _foodTrayControl = new();
    private readonly BallLauncherVisualControl _ballLauncherControl = new();
    private readonly BathTubVisualControl _bathTubControl = new();
    private readonly SleepBedVisualControl _sleepBedControl = new();
    private readonly System.Windows.Media.RotateTransform _ballRotateTransform = new();
    private readonly System.Windows.Media.RotateTransform _interactProp1Rotate = new();
    private readonly System.Windows.Media.RotateTransform _interactProp2Rotate = new();
    private readonly System.Windows.Media.ScaleTransform _laserPulseTransform = new(1.0, 1.0);
    private double _ballRotationAngle;
    private double _houseOpacity = 1.0;
    private double _sleepBedOpacity = 1.0;
    private double _bathTubOpacity = 1.0;
    private double _foodTrayOpacity = 1.0;
    private double _ballLauncherOpacity = 1.0;
    private WindowLayerMode _layerMode = WindowLayerMode.AlwaysOnTop;

    public event Action<Guid>? PetClicked;
    public event Action<Guid>? DragStarted;
    public event Action<Guid, double, double>? DragMoved;
    public event Action<Guid>? DragEnded;
    public event Action<Guid, FoodType>? FeedRequested;
    public event Action<Guid>? MedicineRequested;
    public event Action<Guid>? SendToHouseRequested;
    public event Action<Guid>? WardrobeRequested;
    public event Action<PetSpecies>? QuickSpawnRequested;
    public event Action<Guid>? RenameRequested;
    public event Action<Guid>? DeleteRequested;
    public event Action<Guid>? PepeClimbRequested;
    public event Action<Guid, PepeActivity>? PepeActionRequested;
    public event Action<Guid>? HazenClimbRequested;
    public event Action<Guid, HazenActivity>? HazenActionRequested;
    public event Action<Guid, PepeHazenSceneId>? PepeHazenSceneRequested;
    public event Action? HouseClicked;
    public event Action<double, double>? HouseMoved;
    public event Action? HouseDragEnded;
    public event Action? CallAllHomeRequested;
    public event Action? CallPetsOutRequested;
    public event Action? HideHouseRequested;
    public event Action? FoodTrayClicked;
    public event Action<double, double>? FoodTrayMoved;
    public event Action? FoodTrayDragEnded;
    public event Action<FoodType>? FoodTrayRefillRequested;
    public event Action? FoodTrayEmptyRequested;
    public event Action? HideFoodTrayRequested;
    public event Action? BallLauncherClicked;
    public event Action<double, double>? BallLauncherMoved;
    public event Action? BallLauncherDragEnded;
    public event Action? HideBallLauncherRequested;
    public event Action? BathTubClicked;
    public event Action<double, double>? BathTubMoved;
    public event Action? BathTubDragEnded;
    public event Action? HideBathTubRequested;
    public event Action? SleepBedClicked;
    public event Action<double, double>? SleepBedMoved;
    public event Action? SleepBedDragEnded;
    public event Action? HideSleepBedRequested;
    public event Action<WorkAreaRect>? WorkAreaChanged;

    public DesktopOverlayWindow()
    {
        InitializeComponent();
        BallImage.Source = StudioSpriteLoader.GetBallSprite();
        BallImage.RenderTransform = _ballRotateTransform;
        BallImage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        InteractProp1.RenderTransform = _interactProp1Rotate;
        InteractProp1.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        InteractProp2.RenderTransform = _interactProp2Rotate;
        InteractProp2.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        LaserDot.RenderTransform = _laserPulseTransform;
        LaserDot.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);

        WireHouseControl();
        WireFoodTrayControl();
        WireBallLauncherControl();
        WireBathTubControl();
        WireSleepBedControl();

        System.Windows.Controls.Panel.SetZIndex(_seasonalOverlay, -100);
        WorldCanvas.Children.Insert(0, _seasonalOverlay);
        WorldCanvas.Children.Add(Playground);
        System.Windows.Controls.Panel.SetZIndex(Playground,-5);
        System.Windows.Controls.Panel.SetZIndex(_pairImpactLayer, 850);
        WorldCanvas.Children.Add(_pairImpactLayer);
        WorldCanvas.Children.Insert(1, _houseControl);
        WorldCanvas.Children.Insert(2, _sleepBedControl);
        WorldCanvas.Children.Insert(3, _bathTubControl);
        WorldCanvas.Children.Insert(4, _foodTrayControl);
        WorldCanvas.Children.Insert(5, _ballLauncherControl);
        SyncToPrimaryWorkArea();

        SourceInitialized += (_, _) => _win32Interop.Attach(this, _layerMode);
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Closed += (_, _) =>
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _win32Interop.Dispose();
        };
    }

    public WorkAreaRect CurrentWorkArea
    {
        get
        {
            var wa = SystemParameters.WorkArea;
            return new WorkAreaRect(0, 0, Math.Max(320, wa.Width), Math.Max(240, wa.Height));
        }
    }

    public void SetLayerMode(WindowLayerMode mode)
    {
        _layerMode = mode;
        _win32Interop.ApplyLayerMode(this, mode);
    }

    public void SyncToPrimaryWorkArea()
    {
        var wa = SystemParameters.WorkArea;
        Left = wa.Left;
        Top = wa.Top;
        Width = Math.Max(320, wa.Width);
        Height = Math.Max(240, wa.Height);
    }

    public IReadOnlyList<WindowPlatformRect> GetOpenWindowPlatforms()
        => _win32Interop.GetOpenWindowTopEdges(this);

    public bool TryGetCursorPosition(out double x, out double y)
        => _win32Interop.TryGetCursorPositionInOverlay(this, out x, out y);

    public void RenderWorld(
        IReadOnlyList<PetEntity> pets,
        Func<PetEntity, PetRuntimeState> runtimeResolver,
        BallRuntimeState ball,
        LaserPointerState laser,
        PetHouseState house,
        PetFoodTrayState foodTray,
        PetBallLauncherState ballLauncher,
        PetBathTubState bathTub,
        PetSleepBedState sleepBed,
        PlaygroundState playground,
        SeasonThemeMode? activeSeason,
        double dtSeconds,
        int propAnimFrame, Ambience sky, PlaySession? swing, PlaySession? board, bool playgroundVisible, bool autoHideItemsOnHover = true,
        IReadOnlyList<InteractPropRenderState>? interactProps = null,
        IReadOnlyList<PairImpactEffectState>? pairEffects = null)
    {
        // Render 100% click-through 4-Season Desktop Ambiance Frame with cursor hover auto-hide (CR-022, CR-023)
        var wa = CurrentWorkArea;
        double? cursorX = null;
        double? cursorY = null;
        if (TryGetCursorPosition(out var cx, out var cy))
        {
            cursorX = cx;
            cursorY = cy;
        }
        bool altKeyDown = _win32Interop.IsAltKeyDown();
        bool anyPetDragging = pets.Any(p => runtimeResolver(p).IsDragging);
        double fadeDt = Math.Clamp(dtSeconds, 0, 0.1);

        Playground.Draw(
            wa, swing, playgroundVisible, board, playground,
            autoHideItemsOnHover, altKeyDown, anyPetDragging, cursorX, cursorY, fadeDt);
        _seasonalOverlay.Weather = sky;
        _seasonalOverlay.UpdateSeason(activeSeason, wa.Width, wa.Height, dtSeconds, cursorX, cursorY);

        void ApplyItemAutoHide(
            UIElement element,
            Action<bool> setInteractive,
            ref double opacity,
            bool interacting,
            double left,
            double top,
            double width,
            double height)
        {
            bool interactive = ItemHoverPolicy.IsInteractive(autoHideItemsOnHover, altKeyDown, interacting, false);
            setInteractive(interactive);
            bool hide = ItemHoverPolicy.ShouldHide(
                autoHideItemsOnHover, altKeyDown, interacting, false, anyPetDragging,
                cursorX, cursorY, left, top, width, height);
            opacity = SeasonMotion.Fade(opacity, hide ? 0.0 : 1.0, fadeDt);
            element.Opacity = opacity;
        }

        // Render Pet House (CR-006; zero-jitter fixed Canvas anchor)
        if (house.IsVisible)
        {
            _houseControl.Visibility = Visibility.Visible;
            var occupants = pets.Where(p => p.IsAlive && p.IsInHouse).ToList();
            _houseControl.UpdateVisual(house, occupants, propAnimFrame, sky.Night);
            Canvas.SetLeft(_houseControl, house.PositionX);
            Canvas.SetTop(_houseControl, house.PositionY);
            ApplyItemAutoHide(
                _houseControl, _houseControl.SetClickThroughMode, ref _houseOpacity, _houseControl.IsInteracting,
                house.PositionX, house.PositionY, DesktopWorldEngine.HouseWidthPx, DesktopWorldEngine.HouseHeightPx);
        }
        else
        {
            _houseControl.Visibility = Visibility.Collapsed;
        }

        // Render Cozy Sleep Bed (CR-020)
        if (sleepBed.IsVisible)
        {
            _sleepBedControl.Visibility = Visibility.Visible;
            var hasSleeper = pets.Any(p => p.IsAlive && p.IsOnSleepBed);
            _sleepBedControl.UpdateVisual(sleepBed, hasSleeper);
            Canvas.SetLeft(_sleepBedControl, sleepBed.PositionX);
            Canvas.SetTop(_sleepBedControl, sleepBed.PositionY);
            ApplyItemAutoHide(
                _sleepBedControl, _sleepBedControl.SetClickThroughMode, ref _sleepBedOpacity, _sleepBedControl.IsInteracting,
                sleepBed.PositionX, sleepBed.PositionY, DesktopWorldEngine.SleepBedWidthPx, DesktopWorldEngine.SleepBedHeightPx);
        }
        else
        {
            _sleepBedControl.Visibility = Visibility.Collapsed;
        }

        // Render Bubble Bath (CR-020)
        if (bathTub.IsVisible)
        {
            _bathTubControl.Visibility = Visibility.Visible;
            var hasBather = pets.Any(p => p.IsAlive && runtimeResolver(p).IsBathing);
            _bathTubControl.UpdateVisual(bathTub, hasBather);
            Canvas.SetLeft(_bathTubControl, bathTub.PositionX);
            Canvas.SetTop(_bathTubControl, bathTub.PositionY);
            ApplyItemAutoHide(
                _bathTubControl, _bathTubControl.SetClickThroughMode, ref _bathTubOpacity, _bathTubControl.IsInteracting,
                bathTub.PositionX, bathTub.PositionY, DesktopWorldEngine.BathTubWidthPx, DesktopWorldEngine.BathTubHeightPx);
        }
        else
        {
            _bathTubControl.Visibility = Visibility.Collapsed;
        }

        // Render Pet Food Tray (CR-008; zero-jitter fixed Canvas anchor)
        if (foodTray.IsVisible)
        {
            _foodTrayControl.Visibility = Visibility.Visible;
            _foodTrayControl.UpdateVisual(foodTray, propAnimFrame);
            Canvas.SetLeft(_foodTrayControl, foodTray.PositionX);
            Canvas.SetTop(_foodTrayControl, foodTray.PositionY);
            ApplyItemAutoHide(
                _foodTrayControl, _foodTrayControl.SetClickThroughMode, ref _foodTrayOpacity, _foodTrayControl.IsInteracting,
                foodTray.PositionX, foodTray.PositionY, DesktopWorldEngine.FoodTrayWidthPx, DesktopWorldEngine.FoodTrayHeightPx);
        }
        else
        {
            _foodTrayControl.Visibility = Visibility.Collapsed;
        }

        // Render Automatic Ball Launcher Machine (CR-016; click to fire ball!)
        if (ballLauncher.IsVisible)
        {
            _ballLauncherControl.Visibility = Visibility.Visible;
            var facingRight = DesktopPet.Core.Services.DesktopWorldEngine.IsBallLauncherFacingRight(ballLauncher, CurrentWorkArea);
            _ballLauncherControl.UpdateVisual(ballLauncher, facingRight);
            Canvas.SetLeft(_ballLauncherControl, ballLauncher.PositionX);
            Canvas.SetTop(_ballLauncherControl, ballLauncher.PositionY);
            ApplyItemAutoHide(
                _ballLauncherControl, _ballLauncherControl.SetClickThroughMode, ref _ballLauncherOpacity, _ballLauncherControl.IsInteracting,
                ballLauncher.PositionX, ballLauncher.PositionY, DesktopWorldEngine.BallLauncherWidthPx, DesktopWorldEngine.BallLauncherHeightPx);
        }
        else
        {
            _ballLauncherControl.Visibility = Visibility.Collapsed;
        }

        _activeIds.Clear();

        foreach (var pet in pets)
        {
            _activeIds.Add(pet.Id);
            StudioSpriteLoader.PrepareStage(pet.Species, pet.Stage, pet.OutfitId);
            if (!_petControls.TryGetValue(pet.Id, out var control))
            {
                control = CreatePetControl(pet.Id);
                _petControls[pet.Id] = control;
                WorldCanvas.Children.Add(control);
            }

            // Hide pets currently resting warmly inside the house
            if (pet.IsAlive && pet.IsInHouse && house.IsVisible)
            {
                control.Visibility = Visibility.Collapsed;
                continue;
            }

            control.Visibility = Visibility.Visible;
            var runtime = runtimeResolver(pet);
            control.UpdateVisual(pet, runtime, laser.IsActive);

            // Stacked riders render cleanly in front of host pet; dragged pets always on top!
            var zIndex = runtime.IsDragging ? 800 : runtime.OnRide ? 600 : 100;
            if (runtime.StackedOnPetId.HasValue)
            {
                int depth = 1;
                var curr = runtime.StackedOnPetId;
                int guard = 0;
                while (curr.HasValue && guard++ < 6)
                {
                    var host = pets.FirstOrDefault(p => p.Id == curr.Value);
                    if (host is null) break;
                    depth++;
                    curr = runtimeResolver(host).StackedOnPetId;
                }
                zIndex = 100 + depth * 20;
            }
            System.Windows.Controls.Panel.SetZIndex(control, zIndex);

            // Subpixel movement without remeasuring every child of the canvas.
            if (control.RenderTransform is not System.Windows.Media.TranslateTransform position)
            {
                position = new System.Windows.Media.TranslateTransform();
                control.RenderTransform = position;
            }
            position.X = pet.PositionX;
            position.Y = pet.PositionY;
        }

        // Remove visuals for deleted pets
        if (_petControls.Count > _activeIds.Count)
        {
            foreach (var id in _petControls.Keys.Where(id => !_activeIds.Contains(id)).ToArray())
            {
                WorldCanvas.Children.Remove(_petControls[id]);
                _petControls.Remove(id);
            }
        }

        // Render mini-game ball (FR-011) with silky rolling spin
        if (ball.IsActive)
        {
            BallImage.Visibility = Visibility.Visible;
            BallImage.Width = ball.Radius * 2.0;
            BallImage.Height = ball.Radius * 2.0;
            _ballRotationAngle = (_ballRotationAngle + ball.VelocityX * 0.035) % 360.0;
            _ballRotateTransform.Angle = _ballRotationAngle;
            Canvas.SetLeft(BallImage, ball.X - ball.Radius);
            Canvas.SetTop(BallImage, ball.Y - ball.Radius);
        }
        else
        {
            BallImage.Visibility = Visibility.Collapsed;
        }

        // Render Pepe & Hazen pair interaction props (single instance per prop, 100% click-through)
        RenderInteractProp(InteractProp1, _interactProp1Rotate, interactProps is { Count: > 0 } ? interactProps[0] : null);
        RenderInteractProp(InteractProp2, _interactProp2Rotate, interactProps is { Count: > 1 } ? interactProps[1] : null);

        // Render Pepe & Hazen combat/interaction collision FX (shockwaves, hit bursts, sparks, dust)
        _pairImpactLayer.UpdateEffects(pairEffects, wa);

        // Render Laser Pointer Dot (CR-020)
        if (laser.IsActive)
        {
            LaserDot.Visibility = Visibility.Visible;
            var pulse = 1.0 + 0.16 * Math.Sin(Environment.TickCount64 * 0.015);
            _laserPulseTransform.ScaleX = pulse;
            _laserPulseTransform.ScaleY = pulse;
            Canvas.SetLeft(LaserDot, laser.X - LaserDot.Width / 2.0);
            Canvas.SetTop(LaserDot, laser.Y - LaserDot.Height / 2.0);
        }
        else
        {
            LaserDot.Visibility = Visibility.Collapsed;
        }
    }

    private static void RenderInteractProp(
        System.Windows.Controls.Image image,
        System.Windows.Media.RotateTransform rotateTransform,
        InteractPropRenderState? prop)
    {
        if (prop is not { Kind: not InteractPropKind.None } p)
        {
            image.Visibility = Visibility.Collapsed;
            return;
        }

        var sprite = StudioSpriteLoader.GetInteractPropSprite(p.Kind);
        if (sprite is null)
        {
            image.Visibility = Visibility.Collapsed;
            return;
        }

        image.Source = sprite;
        image.Width = p.Size;
        image.Height = p.Size;
        rotateTransform.Angle = p.RotationDegrees;
        Canvas.SetLeft(image, p.CenterX - p.Size / 2.0);
        Canvas.SetTop(image, p.CenterY - p.Size / 2.0);
        image.Visibility = Visibility.Visible;
    }

    private PetVisualControl CreatePetControl(Guid petId)
    {
        var control = new PetVisualControl(petId);
        control.PetClicked += id => PetClicked?.Invoke(id);
        control.DragStarted += id => DragStarted?.Invoke(id);
        control.DragMoved += (id, x, y) => DragMoved?.Invoke(id, x, y);
        control.DragEnded += id => DragEnded?.Invoke(id);
        control.FeedRequested += (id, food) => FeedRequested?.Invoke(id, food);
        control.MedicineRequested += id => MedicineRequested?.Invoke(id);
        control.SendToHouseRequested += id => SendToHouseRequested?.Invoke(id);
        control.WardrobeRequested += id => WardrobeRequested?.Invoke(id);
        control.QuickSpawnRequested += sp => QuickSpawnRequested?.Invoke(sp);
        control.RenameRequested += id => RenameRequested?.Invoke(id);
        control.DeleteRequested += id => DeleteRequested?.Invoke(id);
        control.PepeClimbRequested += id => PepeClimbRequested?.Invoke(id);
        control.PepeActionRequested += (id, act) => PepeActionRequested?.Invoke(id, act);
        control.HazenClimbRequested += id => HazenClimbRequested?.Invoke(id);
        control.HazenActionRequested += (id, act) => HazenActionRequested?.Invoke(id, act);
        control.PepeHazenSceneRequested += (id, scene) => PepeHazenSceneRequested?.Invoke(id, scene);
        return control;
    }

    private void WireHouseControl()
    {
        _houseControl.HouseClicked += () => HouseClicked?.Invoke();
        _houseControl.HouseMoved += (x, y) => HouseMoved?.Invoke(x, y);
        _houseControl.HouseDragEnded += () => HouseDragEnded?.Invoke();
        _houseControl.CallAllHomeRequested += () => CallAllHomeRequested?.Invoke();
        _houseControl.CallPetsOutRequested += () => CallPetsOutRequested?.Invoke();
        _houseControl.HideHouseRequested += () => HideHouseRequested?.Invoke();
        _houseControl.QuickSpawnRequested += sp => QuickSpawnRequested?.Invoke(sp);
    }

    private void WireFoodTrayControl()
    {
        _foodTrayControl.TrayClicked += () => FoodTrayClicked?.Invoke();
        _foodTrayControl.TrayMoved += (x, y) => FoodTrayMoved?.Invoke(x, y);
        _foodTrayControl.TrayDragEnded += () => FoodTrayDragEnded?.Invoke();
        _foodTrayControl.RefillRequested += f => FoodTrayRefillRequested?.Invoke(f);
        _foodTrayControl.EmptyTrayRequested += () => FoodTrayEmptyRequested?.Invoke();
        _foodTrayControl.HideTrayRequested += () => HideFoodTrayRequested?.Invoke();
    }

    private void WireBallLauncherControl()
    {
        _ballLauncherControl.LauncherClicked += () => BallLauncherClicked?.Invoke();
        _ballLauncherControl.LauncherMoved += (x, y) => BallLauncherMoved?.Invoke(x, y);
        _ballLauncherControl.LauncherDragEnded += () => BallLauncherDragEnded?.Invoke();
        _ballLauncherControl.HideLauncherRequested += () => HideBallLauncherRequested?.Invoke();
    }

    private void WireBathTubControl()
    {
        _bathTubControl.BathClicked += () => BathTubClicked?.Invoke();
        _bathTubControl.BathMoved += (x, y) => BathTubMoved?.Invoke(x, y);
        _bathTubControl.BathDragEnded += () => BathTubDragEnded?.Invoke();
        _bathTubControl.HideBathRequested += () => HideBathTubRequested?.Invoke();
    }

    private void WireSleepBedControl()
    {
        _sleepBedControl.BedClicked += () => SleepBedClicked?.Invoke();
        _sleepBedControl.BedMoved += (x, y) => SleepBedMoved?.Invoke(x, y);
        _sleepBedControl.BedDragEnded += () => SleepBedDragEnded?.Invoke();
        _sleepBedControl.HideBedRequested += () => HideSleepBedRequested?.Invoke();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            SyncToPrimaryWorkArea();
            WorkAreaChanged?.Invoke(CurrentWorkArea);
        });
    }
}













