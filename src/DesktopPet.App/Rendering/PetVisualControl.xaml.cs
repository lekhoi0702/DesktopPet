using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using MenuItem = System.Windows.Controls.MenuItem;

namespace DesktopPet.App.Rendering;

public partial class PetVisualControl : System.Windows.Controls.UserControl
{
    private const double DragThresholdPx = 5.0;

    private bool _pointerDown;
    private bool _dragging;
    private System.Windows.Point _downScreenPos;
    private double _dragStartPetX;
    private double _dragStartPetY;

    public Guid PetId { get; }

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

    private PetEntity? _lastPet;
    private readonly ScaleTransform _squashTransform = new(1.0, 1.0);
    private readonly TranslateTransform _hopTransform = new();
    private readonly RotateTransform _tiltTransform = new();
    private readonly ScaleTransform _shadowScaleTransform = new(1.0, 1.0);
    private readonly double _phaseOffset;
    private readonly long _startTick = Environment.TickCount64;
    private PetAnimationState _lastAnimState = PetAnimationState.Idle;
    private long _stateEnteredTick = Environment.TickCount64;

    public PetVisualControl(Guid petId)
    {
        PetId = petId;
        _phaseOffset = (Math.Abs(petId.GetHashCode()) % 1000) * 0.00628;
        InitializeComponent();

        var tg = new TransformGroup();
        tg.Children.Add(_squashTransform);
        tg.Children.Add(_tiltTransform);
        tg.Children.Add(_hopTransform);
        CharacterStage.RenderTransform = tg;
        CharacterStage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.94);

        GroundShadow.RenderTransform = _shadowScaleTransform;
        GroundShadow.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);

        SpriteImage.ContextMenu = new System.Windows.Controls.ContextMenu();
        SpriteImage.ContextMenuOpening += (_, _) => RefreshContextMenu();
    }

    public double SpritePixelSize => SpriteImage.Width;

    public void UpdateVisual(PetEntity pet, PetRuntimeState runtime)
    {
        _lastPet = pet;

        // Leave the title bar and its first row of buttons transparent to native input.
        if (runtime.IsPerchedOnWindow && runtime.PerchWindowTop is double top)
        {
            var bounds = new Rect(-256, -384, 768, Math.Max(0, 384 + top - pet.PositionY - 1));
            if (Clip is not RectangleGeometry clip || clip.Rect != bounds) Clip = new RectangleGeometry(bounds);
        }
        else if (runtime.IsClimbingEdge && runtime.DestinationWindow is { } frame)
        {
            // Cut out the window corner as the pet climbs past the caption buttons.
            var cutout = new Rect(frame.Origin - pet.PositionX, frame.Top - pet.PositionY,
                frame.Span, frame.Height);
            Clip = new CombinedGeometry(GeometryCombineMode.Exclude,
                new RectangleGeometry(new Rect(-256, -384, 768, 768)), new RectangleGeometry(cutout));
        }
        else if (Clip != null) Clip = null;

        var size = DesktopWorldEngine.GetPetSize(pet);
        if (Math.Abs(SpriteImage.Width - size) > 0.1)
        {
            SpriteImage.Width = size;
            SpriteImage.Height = size;
            LeftFoot.Width = size;
            LeftFoot.Height = size;
            RightFoot.Width = size;
            RightFoot.Height = size;
            CharacterStage.Width = size;
            CharacterStage.Height = size;
            FxLayer.Width = size;
            FxLayer.Height = size;
            RootCanvas.Width = size;
            RootCanvas.Height = size;

            var shadowW = size * 0.64;
            var shadowH = Math.Max(10.0, size * 0.12);
            GroundShadow.Width = shadowW;
            GroundShadow.Height = shadowH;
            Canvas.SetLeft(GroundShadow, (size - shadowW) / 2.0);
            Canvas.SetTop(GroundShadow, size * 0.95 - shadowH / 2.0);

            RepositionOverlay();
        }

        var nowTick = Environment.TickCount64;
        if (runtime.AnimationState != _lastAnimState)
        {
            _lastAnimState = runtime.AnimationState;
            _stateEnteredTick = nowTick;
        }

        var elapsedSec = (nowTick - _startTick) / 1000.0;
        var stateSec = (nowTick - _stateEnteredTick) / 1000.0;

        bool stepping = UpdateStride(pet, runtime, nowTick, size);
        if (!stepping)
        {
            SpriteImage.Source = ResolveStudioPose(pet, runtime, elapsedSec);
        }

        ApplyProceduralMotion(pet, runtime, elapsedSec, stateSec, stepping);
        UpdateFxParticles(pet, runtime, size, elapsedSec);
        UpdateOverlay(pet, runtime, size);
    }

    private ImageSource ResolveStudioPose(PetEntity pet, PetRuntimeState runtime, double elapsedSec)
    {
        int poseIndex = runtime.LadderFrame > 0 ? 3 + runtime.LadderFrame : (int)runtime.Pose;
        if (!runtime.OnRide && !runtime.IsFlying)
        {
            poseIndex = runtime.Gesture switch
            {
                WindowGesture.Climb => 4 + ((int)(runtime.ClimbProgress * 7) % 2),
                WindowGesture.Sit or WindowGesture.Peek => 1,
                WindowGesture.Slide => 2,
                WindowGesture.Lounge => 0,
                _ => 0
            };
            if (runtime.Gesture == WindowGesture.Lounge)
                return StudioSpriteLoader.GetPetSprite(pet.Species, pet.Stage, true, PetAnimationState.Sleep,
                    runtime.FacingRight, 0, runtime.AnimationFrameIndex, pet.OutfitId);
        }
        var pose = pet.IsAlive && poseIndex > 0
            ? StudioSpriteLoader.PlayPose(pet.Species, pet.Stage, poseIndex, runtime.FacingRight, pet.OutfitId)
            : null;
        ImageSource? flyingSprite = null;
        if (runtime.IsFlying && pose is null && pet.IsAlive && pet.Stage != GrowthStage.Egg &&
            runtime.AnimationState is not (PetAnimationState.Dragged or PetAnimationState.Hurt or PetAnimationState.Sleep or PetAnimationState.Dead))
        {
            int flapFrame = (int)Math.Floor((elapsedSec * 7.6) + _phaseOffset);
            flyingSprite = StudioSpriteLoader.GetFlyingSprite(pet.Species, pet.Stage, flapFrame, runtime.FacingRight, pet.OutfitId);
        }
        return pose ?? flyingSprite ?? StudioSpriteLoader.GetPetSprite(
            pet.Species, pet.Stage, pet.IsAlive, runtime.AnimationState, runtime.FacingRight,
            runtime.HopOffsetY, runtime.AnimationFrameIndex, pet.OutfitId);
    }

    private void UpdateOverlay(PetEntity pet, PetRuntimeState runtime, double size)
    {
        if (Umbrella.Visibility != Visibility.Collapsed)
        {
            Umbrella.Visibility = Visibility.Collapsed;
            RepositionOverlay();
        }

        // Speech & emotion bubble (FR-010)
        if (!string.IsNullOrWhiteSpace(runtime.SpeechText))
        {
            SpeechBorder.Visibility = Visibility.Visible;
            SpeechTextBlock.Text = runtime.SpeechText;
            if (!string.IsNullOrWhiteSpace(runtime.EmotionIcon))
            {
                EmotionImage.Source = VectorDrawingFactory.GetEmotionImage(runtime.EmotionIcon);
                EmotionImage.Visibility = Visibility.Visible;
            }
            else
            {
                EmotionImage.Visibility = Visibility.Collapsed;
            }
        }
        else if (!string.IsNullOrWhiteSpace(runtime.EmotionIcon))
        {
            SpeechBorder.Visibility = Visibility.Visible;
            SpeechTextBlock.Text = string.Empty;
            EmotionImage.Source = VectorDrawingFactory.GetEmotionImage(runtime.EmotionIcon);
            EmotionImage.Visibility = Visibility.Visible;
        }
        else
        {
            SpeechBorder.Visibility = Visibility.Collapsed;
        }

        // Hover badge text
        if (HoverBadge.Visibility != Visibility.Visible) return;
        var statusTag = !pet.IsAlive
            ? "Đã mất"
            : pet.Stage == GrowthStage.Egg
                ? $"Trứng ({pet.Exp}/30)"
                : pet.IsSick
                    ? $"{PetCareService.GetStageLabel(pet.Stage)} | ỐM! HP {pet.Health:0}%"
                    : $"{PetCareService.GetStageLabel(pet.Stage)} | No {pet.Satiety:0}% | Vui {pet.Happiness:0}%";
        HoverBadgeText.Text = $"{pet.Name} • {statusTag}";
    }

    private void RefreshContextMenu()
    {
        var menu = SpriteImage.ContextMenu;
        if (menu is null || _lastPet is null)
        {
            return;
        }

        menu.Items.Clear();
        var pet = _lastPet;

        var headerText = pet.IsAlive
            ? $"{pet.Name} • {PetCareService.GetStageLabel(pet.Stage)} | No:{pet.Satiety:0} Vui:{pet.Happiness:0} HP:{pet.Health:0} EXP:{pet.Exp}"
            : $"{pet.Name} • {(pet.DiedOfOldAge ? "Đã mất vì tuổi già" : "Đã mất")}";
        menu.Items.Add(new MenuItem { Header = headerText, IsEnabled = false, FontWeight = FontWeights.Bold });
        if (pet.IsAlive)
        {
            if (PetCareService.GetNextExpThreshold(pet.Stage) is int nextExp)
            {
                menu.Items.Add(new MenuItem { Header = $"Mốc lớn tiếp theo  {pet.Exp}/{nextExp} EXP", IsEnabled = false });
            }
            else if (pet.Stage is GrowthStage.Adult or GrowthStage.MiddleAged)
            {
                var nextAge = pet.Stage == GrowthStage.Adult
                    ? PetSimulationService.MiddleAgeStartsAt : PetSimulationService.SeniorAgeStartsAt;
                var nextStage = pet.Stage == GrowthStage.Adult ? GrowthStage.MiddleAged : GrowthStage.Senior;
                var minutes = Math.Max(0, (int)Math.Ceiling((nextAge - pet.TimeSinceAdulthood).TotalMinutes));
                var remaining = $"{minutes / 60} giờ {minutes % 60} phút";
                menu.Items.Add(new MenuItem
                {
                    Header = $"Đến tuổi {PetCareService.GetStageLabel(nextStage).ToLowerInvariant()}  {remaining} mở ứng dụng",
                    IsEnabled = false
                });
            }
            var bond = pet.Meetings > 0 ? $" • Gặp bạn {pet.Meetings} lần" : "";
            menu.Items.Add(new MenuItem { Header = Temperament.Of(pet.Id) + " • " + LifeStageProfile.For(pet.Stage).Disposition + bond, IsEnabled = false });
        }
        menu.Items.Add(new Separator());

        if (pet.IsAlive)
        {
            var interactItem = new MenuItem
            {
                Header = pet.Stage == GrowthStage.Egg ? "Ấp / Chạm trứng (+10 EXP)" : "Vuốt ve (+10 Vui, +5 EXP)"
            };
            interactItem.Click += (_, _) => PetClicked?.Invoke(PetId);
            menu.Items.Add(interactItem);

            if (pet.Stage != GrowthStage.Egg)
            {
                var feedMenu = new MenuItem
                {
                    Header = pet.Satiety >= 100 ? "Cho ăn (Đã no 100%)" : "Cho ăn",
                    IsEnabled = pet.Satiety < 100
                };

                foreach (var food in FoodCatalog.All)
                {
                    var foodCopy = food;
                    var foodIcon = CreateMenuIcon(VectorDrawingFactory.GetFoodImage(foodCopy.Type));
                    var item = new MenuItem
                    {
                        Header = $"{foodCopy.DisplayName} (+{foodCopy.SatietyGain:0} No, +{foodCopy.HappinessGain:0} Vui, +{foodCopy.ExpGain} EXP)",
                        Icon = foodIcon
                    };
                    item.Click += (_, _) => FeedRequested?.Invoke(PetId, foodCopy.Type);
                    feedMenu.Items.Add(item);
                }

                menu.Items.Add(feedMenu);

                var medItem = new MenuItem
                {
                    Header = pet.IsSick ? "Chữa bệnh (+25 HP, +5 EXP)" : "Chữa bệnh (Đang khỏe mạnh)",
                    IsEnabled = pet.IsSick,
                    Icon = CreateMenuIcon(VectorDrawingFactory.GetMedicineImage())
                };
                medItem.Click += (_, _) => MedicineRequested?.Invoke(PetId);
                menu.Items.Add(medItem);

                var homeItem = new MenuItem
                {
                    Header = "Về nhà nghỉ ngơi (Hồi sức khỏe nhanh)",
                    Icon = CreateMenuIcon(StudioSpriteLoader.GetHouseSprite(isOccupied: true))
                };
                homeItem.Click += (_, _) => SendToHouseRequested?.Invoke(PetId);
                menu.Items.Add(homeItem);

                var effectiveOutfitId = WardrobeService.ResolveEffectiveOutfitId(
                    pet,
                    StudioSpriteLoader.IsOutfitAvailableForRuntime);
                var currentOutfit = OutfitCatalog.GetOrDefault(effectiveOutfitId);
                var wardrobeItem = new MenuItem
                {
                    Header = currentOutfit.IsDefault ? "Tủ đồ" : $"Tủ đồ ({currentOutfit.DisplayName})",
                    Icon = CreateMenuIcon(StudioSpriteLoader.GetOutfitPreviewSprite(
                        currentOutfit.Id, pet.Species, pet.Stage, PetAnimationState.Idle, facingRight: false, frameIndex: 0))
                };
                wardrobeItem.Click += (_, _) => WardrobeRequested?.Invoke(PetId);
                menu.Items.Add(wardrobeItem);
            }

            menu.Items.Add(new Separator());
        }

        // 1-click quick spawn directly onto desktop without opening any window (CR-002)
        var spawnMenu = new MenuItem { Header = "Thả thêm pet mới" };
        foreach (var species in Enum.GetValues<PetSpecies>())
        {
            var sp = species;
            var spItem = new MenuItem
            {
                Header = $"Thả {GetSpeciesLabel(sp)}",
                Icon = CreateMenuIcon(StudioSpriteLoader.GetPetMenuPreview(sp))
            };
            spItem.Click += (_, _) => QuickSpawnRequested?.Invoke(sp);
            spawnMenu.Items.Add(spItem);
        }
        menu.Items.Add(spawnMenu);
        menu.Items.Add(new Separator());

        var renameItem = new MenuItem { Header = "Đổi tên pet" };
        renameItem.Click += (_, _) => RenameRequested?.Invoke(PetId);
        menu.Items.Add(renameItem);

        var deleteItem = new MenuItem { Header = $"Xóa {pet.Name} khỏi desktop" };
        deleteItem.Click += (_, _) => DeleteRequested?.Invoke(PetId);
        menu.Items.Add(deleteItem);
    }

    private static System.Windows.Controls.Image CreateMenuIcon(ImageSource source)
    {
        var img = new System.Windows.Controls.Image
        {
            Source = source,
            Width = 18,
            Height = 18
        };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        return img;
    }

    private void SpriteImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_lastPet is null)
        {
            return;
        }

        _pointerDown = true;
        _dragging = false;
        _downScreenPos = PointToScreen(e.GetPosition(this));
        _dragStartPetX = _lastPet.PositionX;
        _dragStartPetY = _lastPet.PositionY;
        SpriteImage.CaptureMouse();
        e.Handled = true;
    }

    private void SpriteImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_pointerDown)
        {
            return;
        }

        var currentScreen = PointToScreen(e.GetPosition(this));
        var dx = currentScreen.X - _downScreenPos.X;
        var dy = currentScreen.Y - _downScreenPos.Y;

        if (!_dragging && Math.Sqrt(dx * dx + dy * dy) >= DragThresholdPx)
        {
            _dragging = true;
            DragStarted?.Invoke(PetId);
        }

        if (_dragging)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var dipDx = dx / Math.Max(0.1, dpi.DpiScaleX);
            var dipDy = dy / Math.Max(0.1, dpi.DpiScaleY);
            DragMoved?.Invoke(PetId, _dragStartPetX + dipDx, _dragStartPetY + dipDy);
        }
    }

    private void SpriteImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown)
        {
            return;
        }

        _pointerDown = false;
        SpriteImage.ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            DragEnded?.Invoke(PetId);
        }
        else
        {
            PetClicked?.Invoke(PetId);
        }

        e.Handled = true;
    }

    private void SpriteImage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Visible;
        RepositionOverlay();
    }

    private void SpriteImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBadge.Visibility = Visibility.Collapsed;
        RepositionOverlay();
    }

    private void OverlayStack_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RepositionOverlay();
    }

    private void RepositionOverlay()
    {
        var w = OverlayStack.ActualWidth;
        var h = OverlayStack.ActualHeight;
        Canvas.SetLeft(OverlayStack, (SpriteImage.Width - w) / 2.0);
        Canvas.SetTop(OverlayStack, -h - 4.0 - (Umbrella.Visibility == Visibility.Visible ? SpriteImage.Width * .36 : 0));
    }

    private void ApplyProceduralMotion(PetEntity pet, PetRuntimeState runtime, double elapsedSec, double stateSec, bool stepping)
    {
        double scaleX = 1.0;
        double scaleY = 1.0;
        double offsetX = 0.0;
        double offsetY = runtime.HopOffsetY;
        double tilt = runtime.DynamicTiltDegrees;

        if (!pet.IsAlive || runtime.AnimationState == PetAnimationState.Dead)
        {
            GroundShadow.Visibility = Visibility.Visible;
            GroundShadow.Opacity = 0.75;
            _shadowScaleTransform.ScaleX = 0.9;
            _shadowScaleTransform.ScaleY = 1.0;
            SpriteImage.Opacity = 1.0;
        }
        else if (runtime.IsFlying && runtime.AnimationState is not (PetAnimationState.Dragged or PetAnimationState.Hurt or PetAnimationState.Sleep or PetAnimationState.Dead))
        {
            // Continuous rhythmic wingbeat lift and forward banking tilt while flying (never ground-running!)
            var flapPhase = (elapsedSec * 7.6 + _phaseOffset) * Math.PI;
            var flapWave = Math.Sin(flapPhase);
            offsetY = -4.5 - flapWave * 4.5;
            scaleX = 1.0 + 0.035 * flapWave;
            scaleY = 1.0 - 0.035 * flapWave;
            tilt = (runtime.FacingRight ? 6.0 : -6.0) + flapWave * 2.5;
            GroundShadow.Visibility = Visibility.Collapsed;
            SpriteImage.Opacity = 1.0;
        }
        else
        {
            SpriteImage.Opacity = runtime.AnimationState == PetAnimationState.Sick ? 0.92 : 1.0;

            switch (runtime.AnimationState)
            {
                case PetAnimationState.Walk:
                {
                    // Synchronize squash & stretch directly to hop arc height!
                    var airFactor = Math.Clamp(-runtime.HopOffsetY / 10.0, 0.0, 1.0);
                    if (airFactor > 0.18)
                    {
                        scaleX = 1.0 - 0.055 * airFactor;
                        scaleY = 1.0 + 0.065 * airFactor;
                    }
                    else
                    {
                        // Gentle cushioned mochi landing squish
                        scaleX = 1.045;
                        scaleY = 0.955;
                    }
                    GroundShadow.Visibility = Visibility.Visible;
                    var shadowFactor = Math.Clamp(1.0 - airFactor * 0.35, 0.55, 1.0);
                    _shadowScaleTransform.ScaleX = shadowFactor;
                    _shadowScaleTransform.ScaleY = shadowFactor;
                    GroundShadow.Opacity = 0.9 * shadowFactor;
                    break;
                }

                case PetAnimationState.Dragged:
                {
                    var wiggle = Math.Sin(elapsedSec * 9.0 + _phaseOffset);
                    scaleX = 0.94 + 0.015 * wiggle;
                    scaleY = 1.07 - 0.015 * wiggle;
                    GroundShadow.Visibility = Visibility.Collapsed;
                    break;
                }

                case PetAnimationState.Hurt:
                {
                    // Crisp diminishing impact squish + dizzy shiver
                    var decay = Math.Exp(-stateSec * 3.4);
                    var wobble = Math.Sin(stateSec * 28.0) * decay;
                    scaleX = 1.0 + 0.12 * decay - 0.03 * wobble;
                    scaleY = 1.0 - 0.11 * decay + 0.03 * wobble;
                    offsetX = wobble * 3.2;
                    GroundShadow.Visibility = Visibility.Visible;
                    _shadowScaleTransform.ScaleX = 1.08;
                    _shadowScaleTransform.ScaleY = 1.0;
                    GroundShadow.Opacity = 0.95;
                    break;
                }

                case PetAnimationState.Happy:
                case PetAnimationState.Eat:
                {
                    var joy = Math.Sin(elapsedSec * 8.5 + _phaseOffset);
                    var bounce = Math.Abs(joy);
                    scaleX = 1.04 - 0.06 * bounce;
                    scaleY = 0.96 + 0.07 * bounce;
                    offsetY -= bounce * 4.5 * LifeStageProfile.For(pet.Stage).Bounce;
                    tilt += joy * 3.2;
                    GroundShadow.Visibility = Visibility.Visible;
                    _shadowScaleTransform.ScaleX = 1.0 - bounce * 0.16;
                    _shadowScaleTransform.ScaleY = 1.0;
                    GroundShadow.Opacity = 0.85;
                    break;
                }

                case PetAnimationState.Sleep:
                {
                    var breath = Math.Sin(elapsedSec * 1.6 + _phaseOffset);
                    scaleX = 1.0 + 0.032 * breath;
                    scaleY = 1.0 - 0.032 * breath;
                    GroundShadow.Visibility = Visibility.Visible;
                    _shadowScaleTransform.ScaleX = 1.0 + 0.03 * breath;
                    _shadowScaleTransform.ScaleY = 1.0;
                    GroundShadow.Opacity = 0.85;
                    break;
                }

                case PetAnimationState.Sick:
                {
                    var shiver = Math.Sin(elapsedSec * 14.0 + _phaseOffset);
                    var breath = Math.Sin(elapsedSec * 2.1 + _phaseOffset);
                    scaleX = 1.0 + 0.02 * breath;
                    scaleY = 1.0 - 0.02 * breath;
                    offsetX = shiver * 1.1;
                    GroundShadow.Visibility = Visibility.Visible;
                    _shadowScaleTransform.ScaleX = 1.0;
                    _shadowScaleTransform.ScaleY = 1.0;
                    GroundShadow.Opacity = 0.85;
                    break;
                }

                default: // Idle — soft alive plushie breathing
                {
                    var breath = Math.Sin(elapsedSec * 2.7 + _phaseOffset);
                    scaleX = 1.0 + 0.024 * breath;
                    scaleY = 1.0 - 0.024 * breath;
                    GroundShadow.Visibility = Visibility.Visible;
                    _shadowScaleTransform.ScaleX = 1.0 + 0.02 * breath;
                    _shadowScaleTransform.ScaleY = 1.0;
                    GroundShadow.Opacity = 0.85;
                    break;
                }
            }
        }

        if (stepping)
        {
            scaleX = scaleY = 1;
            tilt = offsetY = 0;
            var pulse = Math.Cos(2 * _stridePhase);
            _shadowScaleTransform.ScaleX = 0.89 + 0.06 * pulse;
            _shadowScaleTransform.ScaleY = 0.92;
            GroundShadow.Opacity = 0.82 + 0.07 * pulse;
        }
        bool usingOutfit = StudioSpriteLoader.UsesOutfitSprite(pet.OutfitId, pet.Species, pet.Stage);
        if (stepping && (pet.Stage != GrowthStage.Adult || usingOutfit))
        {
            var weight = Math.Min(1, _strideSpeed / 42);
            var beat = Math.Sin(_stridePhase);
            var spring = pet.Species is PetSpecies.Slime or PetSpecies.Bunny ? 7
                : pet.Species == PetSpecies.Pepe ? 1.6 : 3;
            offsetY = -spring * weight * beat * beat * LifeStageProfile.For(pet.Stage).Bounce;
            scaleY += 0.028 * weight * (2 * beat * beat - 1);
            scaleX = 1 / scaleY;
            tilt = weight * beat * (pet.Species == PetSpecies.Penguin ? 5 : pet.Species == PetSpecies.Pepe ? 1.4 : 2);
        }
        if (AgeIllustration.UseIdleGesture(pet, runtime))
        {
            var direction = runtime.FacingRight ? 1 : -1;
            var gesture = Math.Sin(elapsedSec * 2.1 + _phaseOffset);
            if (stepping)
            {
                var stride = Math.Sin(_stridePhase);
                tilt = stride * (pet.Stage switch
                {
                    GrowthStage.Newborn => 2.2,
                    GrowthStage.Juvenile => 3.4,
                    GrowthStage.Teen => 4.0,
                    GrowthStage.MiddleAged => 2.2,
                    _ => 1.6
                });
                offsetY *= pet.Stage == GrowthStage.Newborn ? 0.35 : 1.0;
            }
            else if (runtime.AnimationState == PetAnimationState.Idle)
            {
                tilt += direction * (pet.Stage switch
                {
                    GrowthStage.Newborn => gesture * 0.6,
                    GrowthStage.Juvenile => Math.Pow(Math.Max(0, gesture), 3) * 4.5,
                    GrowthStage.Teen => gesture * 2.2,
                    GrowthStage.MiddleAged => gesture * 1.1,
                    _ => 1.4 + gesture * 0.7
                });
            }
        }
        if (runtime.NuzzleSeconds > 0 && runtime.AnimationState == PetAnimationState.Happy)
        {
            double lean = Math.Sin(Math.PI * runtime.NuzzleSeconds / 2) * (runtime.FacingRight ? 1 : -1);
            offsetX += lean * 6;
            tilt += lean * 5;
        }
        if (runtime.Playmate.HasValue && runtime.ActionLockRemainingSeconds > 0 &&
            runtime.AnimationState == PetAnimationState.Happy)
        {
            var beat = Math.Sin(runtime.ActionLockRemainingSeconds * Math.Tau) * runtime.PlayDirection;
            offsetY -= 12 * Math.Max(0,beat);
            tilt += 4 * beat;
        }
        if (runtime.OnRide)
        {
            GroundShadow.Visibility = Visibility.Collapsed;
            tilt += runtime.RideTilt;
            offsetY -= runtime.RideBounce;
            scaleX += runtime.RideSquash * .68;
            scaleY -= runtime.RideSquash;
        }
        if (runtime.IsPerchedOnWindow || runtime.IsClimbingEdge)
        {
            var direction = runtime.FacingRight ? 1 : -1;
            var wave = Math.Sin(runtime.PerchAge * 4.5);
            switch (runtime.Gesture)
            {
                case WindowGesture.Balance:
                    var recovery = runtime.BalanceSeconds / .28;
                    tilt += runtime.WindowLean * recovery;
                    offsetY -= runtime.WindowBounce * recovery;
                    scaleY -= .06 * recovery;
                    scaleX += .04 * recovery;
                    break;
                case WindowGesture.Climb when !runtime.IsFlying:
                    var pull = Math.Sin(runtime.ClimbProgress * Math.PI * 7);
                    tilt += direction * (8 + 4 * pull);
                    offsetY -= 3 * pull;
                    break;
                case WindowGesture.Peek:
                    var angle = pet.Species switch
                    {
                        PetSpecies.Owl => 17, PetSpecies.Bird => 12, PetSpecies.Fox => 8,
                        PetSpecies.RedPanda => 10, _ => 6
                    };
                    tilt += direction * angle * (.65 + .35 * wave);
                    offsetX += direction * (3 + 2 * wave);
                    break;
                case WindowGesture.Sit:
                    tilt += wave * (pet.Species == PetSpecies.Dog ? 5 : pet.Species == PetSpecies.Pepe ? 1.2 : 2);
                    if (pet.Species == PetSpecies.Pepe)
                    {
                        offsetY += 1.5;
                    }
                    else if (pet.Species == PetSpecies.Slime)
                    {
                        scaleY += .07 * wave;
                        scaleX -= .06 * wave;
                    }
                    break;
                case WindowGesture.Lounge:
                    scaleY += .025 * wave;
                    tilt += pet.Species == PetSpecies.Otter ? 5 * wave : 1.5 * wave;
                    break;
                case WindowGesture.Slide:
                    tilt += direction * 6;
                    offsetY -= Math.Abs(wave) * 2;
                    break;
                case WindowGesture.Yield:
                case WindowGesture.Chase:
                    tilt += direction * 6;
                    break;
            }
            if (runtime.IsPerchedOnWindow && runtime.AnimationState == PetAnimationState.Walk &&
                pet.Species is PetSpecies.Frog or PetSpecies.Bunny)
                offsetY -= Math.Abs(Math.Sin(runtime.PerchAge * 8)) * (pet.Species == PetSpecies.Frog ? 12 : 6);
        }
        if (runtime.StackedOnPetId.HasValue || runtime.IsPerchedOnWindow || runtime.IsClimbingEdge)
        {
            GroundShadow.Visibility = Visibility.Collapsed;
        }
        _squashTransform.ScaleX = scaleX;
        _squashTransform.ScaleY = scaleY;
        _hopTransform.X = offsetX;
        _hopTransform.Y = offsetY;
        _tiltTransform.Angle = tilt;
    }

    private void UpdateFxParticles(PetEntity pet, PetRuntimeState runtime, double size, double elapsedSec)
    {
        var fx = runtime.ActiveQuirkEffect;
        if (string.IsNullOrEmpty(fx) && pet.IsAlive && runtime.AnimationState == PetAnimationState.Sleep)
        {
            fx = "zzz";
        }

        if (!pet.IsAlive || string.IsNullOrEmpty(fx))
        {
            FxLayer.Visibility = Visibility.Collapsed;
            return;
        }

        FxLayer.Visibility = Visibility.Visible;
        FxDot1.Visibility = Visibility.Collapsed;
        FxDot2.Visibility = Visibility.Collapsed;
        FxDot3.Visibility = Visibility.Collapsed;
        FxText1.Visibility = Visibility.Collapsed;
        FxText2.Visibility = Visibility.Collapsed;

        switch (fx)
        {
            case "sparkle":
            {
                AnimateFxText(FxText1, "✦", elapsedSec * 1.4, 0.0, size * .24, size * .3, -10, -25, "#FFFFAE35");
                AnimateFxText(FxText2, "✧", elapsedSec * 1.4, .45, size * .71, size * .34, 10, -27, "#FFEF805C");
                break;
            }
            case "fire":
            {
                var dir = runtime.FacingRight ? 1.0 : -1.0;
                var originX = runtime.FacingRight ? size * 0.78 : size * 0.16;
                var originY = size * 0.56;
                AnimateFxDot(FxDot1, elapsedSec * 1.9, 0.0, originX, originY, dir * 24, -18, "#FFFF7A45", "#FF4B342E", 10);
                AnimateFxDot(FxDot2, elapsedSec * 1.9, 0.33, originX, originY, dir * 30, -24, "#FFFFC857", "#FF4B342E", 8);
                AnimateFxDot(FxDot3, elapsedSec * 1.9, 0.66, originX, originY, dir * 18, -28, "#FFFF9B71", "#FF4B342E", 7);
                break;
            }

            case "bubbles":
            {
                AnimateFxDot(FxDot1, elapsedSec * 1.1, 0.0, size * 0.22, size * 0.42, -8, -38, "#D8DAF5FF", "#FF4B342E", 12);
                AnimateFxDot(FxDot2, elapsedSec * 1.1, 0.38, size * 0.72, size * 0.36, 10, -44, "#D8FFE0F0", "#FF4B342E", 10);
                AnimateFxDot(FxDot3, elapsedSec * 1.1, 0.72, size * 0.48, size * 0.28, 4, -40, "#D8E4F8FF", "#FF4B342E", 8);
                break;
            }

            case "tears":
            {
                var dir = runtime.FacingRight ? 1.0 : -1.0;
                var eyeLeftX = runtime.FacingRight ? size * 0.46 : size * 0.34;
                var eyeRightX = runtime.FacingRight ? size * 0.64 : size * 0.52;
                var eyeY = size * 0.34;
                AnimateFxDot(FxDot1, elapsedSec * 1.25, 0.0, eyeLeftX, eyeY, -dir * 4, 28, "#E686D4FF", "#FF2E6DA4", 8);
                AnimateFxDot(FxDot2, elapsedSec * 1.25, 0.45, eyeRightX, eyeY + 2, dir * 4, 32, "#E6A6E3FF", "#FF2E6DA4", 7);
                AnimateFxDot(FxDot3, elapsedSec * 1.25, 0.78, eyeLeftX + dir * 2, eyeY + 6, 0, 26, "#D87AC8FF", "#FF2E6DA4", 6);
                break;
            }

            case "zzz":
            {
                AnimateFxText(FxText1, "Z", elapsedSec * 0.65, 0.0, size * 0.68, size * 0.22, 12, -26, "#FF8A72C8");
                AnimateFxText(FxText2, "z", elapsedSec * 0.65, 0.5, size * 0.78, size * 0.14, 16, -24, "#FFB39EE6");
                break;
            }

            case "zen":
            {
                AnimateFxText(FxText1, "✦", elapsedSec * 0.85, 0.0, size * 0.18, size * 0.18, -6, -16, "#FFFFC94A");
                AnimateFxText(FxText2, "✦", elapsedSec * 0.85, 0.5, size * 0.76, size * 0.16, 6, -18, "#FFFFDF78");
                break;
            }

            default: // sparkle / flight / slide
            {
                AnimateFxText(FxText1, "✦", elapsedSec * 1.4, 0.0, size * 0.16, size * 0.24, -10, -20, "#FFFFC94A");
                AnimateFxText(FxText2, "✧", elapsedSec * 1.4, 0.5, size * 0.78, size * 0.20, 10, -22, "#FFFF9E9E");
                break;
            }
        }
    }

    private static readonly Dictionary<string, System.Windows.Media.Brush> FxBrushCache = [];

    private static System.Windows.Media.Brush GetFrozenBrush(string hex)
    {
        if (FxBrushCache.TryGetValue(hex, out var cached)) return cached;
        var brush = (System.Windows.Media.Brush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        FxBrushCache[hex] = brush;
        return brush;
    }

    private static void AnimateFxDot(
        System.Windows.Shapes.Ellipse dot,
        double t,
        double phase,
        double startX,
        double startY,
        double dx,
        double dy,
        string fillHex,
        string strokeHex,
        double diameter)
    {
        var p = (t + phase) % 1.0;
        dot.Visibility = Visibility.Visible;
        dot.Width = diameter * (0.75 + 0.35 * Math.Sin(p * Math.PI));
        dot.Height = dot.Width;
        dot.Fill = GetFrozenBrush(fillHex);
        dot.Stroke = GetFrozenBrush(strokeHex);
        dot.StrokeThickness = 1.2;
        dot.Opacity = Math.Sin(p * Math.PI);
        Canvas.SetLeft(dot, startX + dx * p + Math.Sin(p * 6.0) * 3.0);
        Canvas.SetTop(dot, startY + dy * p);
    }

    private static void AnimateFxText(
        TextBlock tb,
        string glyph,
        double t,
        double phase,
        double startX,
        double startY,
        double dx,
        double dy,
        string colorHex)
    {
        var p = (t + phase) % 1.0;
        tb.Visibility = Visibility.Visible;
        tb.Text = glyph;
        tb.Foreground = GetFrozenBrush(colorHex);
        tb.Opacity = Math.Sin(p * Math.PI);
        Canvas.SetLeft(tb, startX + dx * p);
        Canvas.SetTop(tb, startY + dy * p);
    }

    public static string GetSpeciesLabel(PetSpecies species) => species switch
    {
        PetSpecies.Cat => "Mèo",
        PetSpecies.Dog => "Cún",
        PetSpecies.Slime => "Slime",
        PetSpecies.Bird => "Chim",
        PetSpecies.Bunny => "Thỏ",
        PetSpecies.Fox => "Cáo",
        PetSpecies.Dragon => "Rồng con",
        PetSpecies.Panda => "Gấu trúc",
        PetSpecies.Capybara => "Capybara",
        PetSpecies.Penguin => "Cánh cụt",
        PetSpecies.Otter => "Rái cá",
        PetSpecies.RedPanda => "Gấu mèo đỏ",
        PetSpecies.Frog => "Ếch lá",
        PetSpecies.Axolotl => "Kỳ nhông hồng",
        PetSpecies.Owl => "Cú mèo",
        PetSpecies.Pepe => "Ếch Suy (Pepe)",
        _ => species.ToString()
    };
}
















