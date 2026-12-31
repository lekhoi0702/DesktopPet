using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using DesktopPet.App.Rendering;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Image = System.Windows.Controls.Image;

namespace DesktopPet.App.Windows;

public partial class WardrobeDialog : Window
{
    private enum PreviewPoseMode
    {
        Idle,
        Walk,
        Sleep,
        Fly
    }

    private readonly PetEntity _pet;
    private readonly Func<Guid, string, WardrobeChangeResult> _applyOutfitCallback;
    private readonly DispatcherTimer _previewTimer;
    private readonly ScaleTransform _previewScale = new(1.0, 1.0);
    private readonly TranslateTransform _previewTranslate = new();
    private readonly RotateTransform _previewRotate = new();

    private string _selectedOutfitId;
    private PreviewPoseMode _poseMode = PreviewPoseMode.Idle;
    private bool _previewFacingRight;
    private bool _darkBackdrop;
    private double _animElapsed;
    private GrowthStage _renderedStage;

    public Guid PetId => _pet.Id;

    public WardrobeDialog(PetEntity pet, Func<Guid, string, WardrobeChangeResult> applyOutfitCallback)
    {
        _pet = pet ?? throw new ArgumentNullException(nameof(pet));
        _applyOutfitCallback = applyOutfitCallback ?? throw new ArgumentNullException(nameof(applyOutfitCallback));

        InitializeComponent();

        var tg = new TransformGroup();
        tg.Children.Add(_previewScale);
        tg.Children.Add(_previewRotate);
        tg.Children.Add(_previewTranslate);
        PreviewSpriteImage.RenderTransform = tg;
        PreviewSpriteImage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.92);

        _selectedOutfitId = WardrobeService.ResolveEffectiveOutfitId(
            _pet,
            StudioSpriteLoader.IsOutfitAvailableForRuntime);
        _renderedStage = _pet.Stage;

        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
        _previewTimer.Tick += (_, _) => TickPreviewAnimation(0.045);

        Loaded += (_, _) =>
        {
            RefreshAll(rebuildCards: true);
            _previewTimer.Start();
        };
        Closed += (_, _) => _previewTimer.Stop();
    }

    /// <summary>
    /// Called by DesktopAppController if the pet ages up, gets renamed, or changes state while the dialog is open.
    /// </summary>
    public void RefreshPetState()
    {
        if (!WardrobeService.CanOpenWardrobe(_pet))
        {
            Close();
            return;
        }

        bool stageChanged = _pet.Stage != _renderedStage;
        _renderedStage = _pet.Stage;

        if (!IsSelectableForCurrentPet(_selectedOutfitId))
        {
            _selectedOutfitId = OutfitCatalog.DefaultOutfitId;
        }

        if (_poseMode == PreviewPoseMode.Fly && !CanCurrentPetFly())
        {
            _poseMode = PreviewPoseMode.Idle;
        }

        RefreshAll(rebuildCards: stageChanged || true);
    }

    private bool CanCurrentPetFly() =>
        DesktopWorldEngine.CanFly(_pet.Species) && _pet.Stage is not (GrowthStage.Egg or GrowthStage.Newborn);

    private bool IsSelectableForCurrentPet(string outfitId)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (OutfitCatalog.IsDefault(normalized))
        {
            return true;
        }

        return OutfitCatalog.IsSupported(normalized, _pet.Species, _pet.Stage) &&
               StudioSpriteLoader.IsOutfitAvailableForRuntime(normalized, _pet.Species, _pet.Stage);
    }

    private void RefreshAll(bool rebuildCards)
    {
        var equippedId = WardrobeService.ResolveEffectiveOutfitId(
            _pet,
            StudioSpriteLoader.IsOutfitAvailableForRuntime);
        var equippedDef = OutfitCatalog.GetOrDefault(equippedId);

        TitleText.Text = $"Tủ đồ của {_pet.Name}";
        SubtitleText.Text =
            $"{PetVisualControl.GetSpeciesLabel(_pet.Species)} • {PetCareService.GetStageLabel(_pet.Stage)} • Đang mặc: {equippedDef.DisplayName}";

        bool canFly = CanCurrentPetFly();
        PoseFlyBtn.Visibility = canFly ? Visibility.Visible : Visibility.Collapsed;
        if (!canFly && _poseMode == PreviewPoseMode.Fly)
        {
            _poseMode = PreviewPoseMode.Idle;
        }

        UpdatePoseButtonHighlights();
        UpdateSelectedDetails();
        if (rebuildCards)
        {
            BuildOutfitCards(equippedId);
        }

        if (StatusNoticeText.Visibility != Visibility.Visible)
        {
            int extraCount = OutfitCatalog.All.Count(o => !o.IsDefault && IsSelectableForCurrentPet(o.Id));
            if (extraCount == 0)
            {
                StatusNoticeText.Text =
                    $"Trang phục cho {PetVisualControl.GetSpeciesLabel(_pet.Species)} đang được hoàn thiện.";
                StatusNoticeText.Visibility = Visibility.Visible;
            }
        }

        UpdatePreviewSprite();
    }

    private void BuildOutfitCards(string equippedId)
    {
        OutfitGrid.Children.Clear();

        var outfitsForPet = OutfitCatalog.All
            .Where(o => o.IsDefault || OutfitCatalog.IsSupported(o.Id, _pet.Species, _pet.Stage))
            .OrderByDescending(o => o.IsDefault)
            .ThenByDescending(o => !o.IsDefault && StudioSpriteLoader.HasFullStagePoses(o.Id, _pet.Species, _pet.Stage))
            .ToArray();

        foreach (var outfit in outfitsForPet)
        {
            bool available = IsSelectableForCurrentPet(outfit.Id);
            bool isSelected = string.Equals(_selectedOutfitId, outfit.Id, StringComparison.OrdinalIgnoreCase);
            bool isEquipped = string.Equals(equippedId, outfit.Id, StringComparison.OrdinalIgnoreCase);
            bool hasFullPoses = !outfit.IsDefault && StudioSpriteLoader.HasFullStagePoses(outfit.Id, _pet.Species, _pet.Stage);

            var cardBorder = new Border
            {
                Margin = new Thickness(4),
                Padding = new Thickness(8, 8, 8, 8),
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(isSelected ? 2.2 : 1.3),
                BorderBrush = CreateBrush(isSelected ? "#FF4B342E" : available ? "#FFE1CAB6" : "#FFEAE0D6"),
                Background = CreateBrush(isSelected ? "#FFFFF2E2" : available ? "#FFFFFFFF" : "#FFF8F3ED"),
                Opacity = available ? 1.0 : 0.62,
                Cursor = available ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow
            };

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(70) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var thumbHost = new Grid();
            var thumbImage = new Image
            {
                Width = 64,
                Height = 64,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Source = StudioSpriteLoader.GetOutfitPreviewSprite(
                    available ? outfit.Id : OutfitCatalog.DefaultOutfitId,
                    _pet.Species,
                    _pet.Stage,
                    PetAnimationState.Idle,
                    facingRight: false,
                    frameIndex: 0)
            };
            RenderOptions.SetBitmapScalingMode(thumbImage, BitmapScalingMode.HighQuality);
            thumbHost.Children.Add(thumbImage);

            if (isEquipped)
            {
                thumbHost.Children.Add(CreateBadge("Đang mặc", "#FFF2847E", "#FFFFFFFF"));
            }
            else if (hasFullPoses)
            {
                thumbHost.Children.Add(CreateBadge("Đủ động tác", "#FF5B7BB8", "#FFFFFFFF"));
            }
            else if (!available)
            {
                thumbHost.Children.Add(CreateBadge("Sắp có", "#FFD8C5B5", "#FF5C463D"));
            }

            Grid.SetRow(thumbHost, 0);
            rootGrid.Children.Add(thumbHost);

            var labelRow = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            labelRow.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = CreateBrush(outfit.AccentHex),
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            labelRow.Children.Add(new TextBlock
            {
                Text = outfit.DisplayName,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 11.5,
                FontWeight = isSelected ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = CreateBrush("#FF4B342E"),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            Grid.SetRow(labelRow, 1);
            rootGrid.Children.Add(labelRow);

            cardBorder.Child = rootGrid;

            if (available)
            {
                var capturedId = outfit.Id;
                cardBorder.MouseLeftButtonUp += (_, _) =>
                {
                    _selectedOutfitId = capturedId;
                    StatusNoticeText.Visibility = Visibility.Collapsed;
                    RefreshAll(rebuildCards: true);
                };
            }
            else
            {
                cardBorder.ToolTip = $"Bộ {outfit.DisplayName} đang được hoàn thiện cho {PetVisualControl.GetSpeciesLabel(_pet.Species)}.";
            }

            OutfitGrid.Children.Add(cardBorder);
        }
    }

    private static Border CreateBadge(string text, string bgHex, string fgHex) => new()
    {
        Background = CreateBrush(bgHex),
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(6, 1.5, 6, 1.5),
        HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
        Child = new TextBlock
        {
            Text = text,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
            FontSize = 9.5,
            FontWeight = FontWeights.Bold,
            Foreground = CreateBrush(fgHex)
        }
    };

    private void UpdateSelectedDetails()
    {
        var def = OutfitCatalog.GetOrDefault(_selectedOutfitId);
        SelectedOutfitNameText.Text = def.IsDefault
            ? def.DisplayName
            : $"{def.DisplayName} • {def.CollectionName}";
        SelectedOutfitDescText.Text = def.Description;
        SelectedOutfitDescText.Visibility = string.IsNullOrWhiteSpace(def.Description)
            ? Visibility.Collapsed
            : Visibility.Visible;
        SelectedAccentDot.Fill = CreateBrush(def.AccentHex);
        EquipButton.IsEnabled = IsSelectableForCurrentPet(_selectedOutfitId);
    }

    private void UpdatePoseButtonHighlights()
    {
        ApplyPoseButtonStyle(PoseIdleBtn, _poseMode == PreviewPoseMode.Idle);
        ApplyPoseButtonStyle(PoseWalkBtn, _poseMode == PreviewPoseMode.Walk);
        ApplyPoseButtonStyle(PoseSleepBtn, _poseMode == PreviewPoseMode.Sleep);
        ApplyPoseButtonStyle(PoseFlyBtn, _poseMode == PreviewPoseMode.Fly);
    }

    private static void ApplyPoseButtonStyle(Button button, bool active)
    {
        button.Background = CreateBrush(active ? "#FF4B342E" : "#FFF4E8DB");
        button.Foreground = CreateBrush(active ? "#FFFFFBF4" : "#FF4B342E");
        button.BorderBrush = CreateBrush(active ? "#FF4B342E" : "#FFD8BDA6");
    }

    private void TickPreviewAnimation(double dt)
    {
        _animElapsed += dt;
        UpdatePreviewSprite();
    }

    private void UpdatePreviewSprite()
    {
        int frameIndex = _poseMode switch
        {
            PreviewPoseMode.Walk => (int)Math.Floor(_animElapsed * 4.2) % 2,
            PreviewPoseMode.Fly => (int)Math.Floor(_animElapsed * 7.2) % 2,
            _ => 0
        };

        var animState = _poseMode switch
        {
            PreviewPoseMode.Walk => PetAnimationState.Walk,
            PreviewPoseMode.Sleep => PetAnimationState.Sleep,
            _ => PetAnimationState.Idle
        };

        PreviewSpriteImage.Source = StudioSpriteLoader.GetOutfitPreviewSprite(
            _selectedOutfitId,
            _pet.Species,
            _pet.Stage,
            animState,
            _previewFacingRight,
            frameIndex,
            isFlyingPreview: _poseMode == PreviewPoseMode.Fly);

        double sx = 1.0, sy = 1.0, ty = 0.0, tilt = 0.0;
        switch (_poseMode)
        {
            case PreviewPoseMode.Idle:
            {
                var breath = Math.Sin(_animElapsed * 2.7);
                sx = 1.0 + 0.024 * breath;
                sy = 1.0 - 0.024 * breath;
                PreviewShadow.Visibility = Visibility.Visible;
                PreviewSleepZzz.Visibility = Visibility.Collapsed;
                break;
            }
            case PreviewPoseMode.Walk:
            {
                var phase = _animElapsed * 4.2 * Math.PI;
                var beat = Math.Sin(phase);
                ty = -4.0 * beat * beat;
                tilt = beat * 2.8;
                sx = 1.0 - 0.02 * (2 * beat * beat - 1);
                sy = 1.0 / sx;
                PreviewShadow.Visibility = Visibility.Visible;
                PreviewSleepZzz.Visibility = Visibility.Collapsed;
                break;
            }
            case PreviewPoseMode.Sleep:
            {
                var breath = Math.Sin(_animElapsed * 1.7);
                sx = 1.0 + 0.032 * breath;
                sy = 1.0 - 0.032 * breath;
                PreviewShadow.Visibility = Visibility.Visible;
                PreviewSleepZzz.Visibility = Visibility.Visible;
                PreviewSleepZzz.Opacity = 0.45 + 0.55 * Math.Abs(Math.Sin(_animElapsed * 1.4));
                break;
            }
            case PreviewPoseMode.Fly:
            {
                var flapWave = Math.Sin(_animElapsed * 7.2 * Math.PI);
                ty = -14.0 - flapWave * 5.0;
                sx = 1.0 + 0.032 * flapWave;
                sy = 1.0 - 0.032 * flapWave;
                tilt = (_previewFacingRight ? 5.5 : -5.5) + flapWave * 2.2;
                PreviewShadow.Visibility = Visibility.Collapsed;
                PreviewSleepZzz.Visibility = Visibility.Collapsed;
                break;
            }
        }

        _previewScale.ScaleX = sx;
        _previewScale.ScaleY = sy;
        _previewTranslate.Y = ty;
        _previewRotate.Angle = tilt;
    }

    private static Brush CreateBrush(string hex)
    {
        var brush = (Brush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void PoseIdleBtn_Click(object sender, RoutedEventArgs e)
    {
        _poseMode = PreviewPoseMode.Idle;
        UpdatePoseButtonHighlights();
        UpdatePreviewSprite();
    }

    private void PoseWalkBtn_Click(object sender, RoutedEventArgs e)
    {
        _poseMode = PreviewPoseMode.Walk;
        UpdatePoseButtonHighlights();
        UpdatePreviewSprite();
    }

    private void PoseSleepBtn_Click(object sender, RoutedEventArgs e)
    {
        _poseMode = PreviewPoseMode.Sleep;
        UpdatePoseButtonHighlights();
        UpdatePreviewSprite();
    }

    private void PoseFlyBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!CanCurrentPetFly()) return;
        _poseMode = PreviewPoseMode.Fly;
        UpdatePoseButtonHighlights();
        UpdatePreviewSprite();
    }

    private void FlipButton_Click(object sender, RoutedEventArgs e)
    {
        _previewFacingRight = !_previewFacingRight;
        UpdatePreviewSprite();
    }

    private void BackdropButton_Click(object sender, RoutedEventArgs e)
    {
        _darkBackdrop = !_darkBackdrop;
        PreviewStageBorder.Background = CreateBrush(_darkBackdrop ? "#FF202938" : "#FFFDF6EA");
        PreviewStageBorder.BorderBrush = CreateBrush(_darkBackdrop ? "#FF475772" : "#FFE2CCB8");
        BackdropButton.Content = _darkBackdrop ? "Nền sáng" : "Nền tối";
    }

    private void ResetDefaultButton_Click(object sender, RoutedEventArgs e)
    {
        _selectedOutfitId = OutfitCatalog.DefaultOutfitId;
        StatusNoticeText.Visibility = Visibility.Collapsed;
        RefreshAll(rebuildCards: true);
    }

    private void EquipButton_Click(object sender, RoutedEventArgs e)
    {
        if (!WardrobeService.CanOpenWardrobe(_pet))
        {
            Close();
            return;
        }

        // If the pet aged up while previewing, refresh preview first before committing
        if (_pet.Stage != _renderedStage)
        {
            RefreshPetState();
            StatusNoticeText.Text = $"{_pet.Name} vừa lớn lên thành {PetCareService.GetStageLabel(_pet.Stage)}! Bản xem trước đã được cập nhật — bấm Mặc ngay lần nữa để xác nhận.";
            StatusNoticeText.Visibility = Visibility.Visible;
            return;
        }

        var result = _applyOutfitCallback(_pet.Id, _selectedOutfitId);
        if (result.Succeeded)
        {
            Close();
        }
        else
        {
            StatusNoticeText.Text = result.Message;
            StatusNoticeText.Visibility = Visibility.Visible;
            RefreshAll(rebuildCards: true);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
