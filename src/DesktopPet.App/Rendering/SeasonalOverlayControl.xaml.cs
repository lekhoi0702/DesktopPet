using DesktopPet.Core.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Sprite = System.Windows.Controls.Image;
using DesktopPet.Core.Models;
using WpfColor = System.Windows.Media.Color;

namespace DesktopPet.App.Rendering;

public partial class SeasonalOverlayControl : System.Windows.Controls.UserControl
{
    private const int ParticleCount = 8;

    private sealed class AmbientParticle
    {
        public required Sprite Visual { get; init; }
        public required TranslateTransform Translate { get; init; }
        public required RotateTransform Rotate { get; init; }
        public required ScaleTransform Flutter { get; init; }
        public bool Butterfly { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double SpeedY { get; set; }
        public double DriftX { get; set; }
        public double SwayAmp { get; set; }
        public double SwayFreq { get; set; }
        public double Phase { get; set; }
        public double SpinSpeed { get; set; }
        public double Angle { get; set; }
        public double BaseOpacity { get; set; }
    }

    private readonly List<AmbientParticle> _particles = [];
    private readonly RotateTransform _leftSway = new();
    private readonly RotateTransform _rightSway = new();
    private readonly Random _rng = new(42);
    private readonly SeasonTransition _transition = new();
    private SeasonThemeMode? _currentSeason;
    private double _lastWidth;
    private double _lastHeight;
    private double _elapsedSeconds;
    private double _leftCornerOpacity = 1.0;
    private double _rightCornerOpacity = 1.0;
    private double _groundOpacity = 1.0;

    public SeasonalOverlayControl()
    {
        InitializeComponent();

        LeftBranch.RenderTransform = _leftSway;
        RightBranch.RenderTransform = _rightSway;
        SetupOrnaments();
        SetupWeather();

        for (int i = 0; i < ParticleCount; i++)
        {
            var translate = new TranslateTransform();
            var rotate = new RotateTransform();
            var tg = new TransformGroup();
            var flutter = new ScaleTransform();
            tg.Children.Add(flutter);
            tg.Children.Add(rotate);
            tg.Children.Add(translate);

            var shape = new Sprite
            {
                Stretch = Stretch.Uniform,
                IsHitTestVisible = false,
                RenderTransform = tg,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
            };

            RenderOptions.SetBitmapScalingMode(shape, BitmapScalingMode.HighQuality);
            ParticleCanvas.Children.Add(shape);
            _particles.Add(new AmbientParticle
            {
                Visual = shape,
                Flutter = flutter,
                Translate = translate,
                Rotate = rotate,
                Phase = _rng.NextDouble() * Math.PI * 2.0
            });
        }
    }

    public void UpdateSeason(
        SeasonThemeMode? activeSeason,
        double width,
        double height,
        double dtSeconds,
        double? cursorX = null,
        double? cursorY = null)
    {
        if (width < 100 || height < 100)
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        var dt = Math.Clamp(dtSeconds, 0, 0.1);
        var transition = _transition.Step(activeSeason, dt);
        if (!transition.DisplayedSeason.HasValue)
        {
            Visibility = Visibility.Collapsed;
            _currentSeason = null;
            return;
        }

        var displayedSeason = transition.DisplayedSeason.Value;
        var transitionAlpha = transition.Opacity;
        Visibility = Visibility.Visible;
        var sizeChanged = Math.Abs(_lastWidth - width) > 1.0 || Math.Abs(_lastHeight - height) > 1.0;
        if (sizeChanged)
        {
            _lastWidth = width;
            _lastHeight = height;
            Width = width;
            Height = height;
            RootCanvas.Width = width;
            RootCanvas.Height = height;
            ParticleCanvas.Width = width;
            ParticleCanvas.Height = height;

            var cornerW = Math.Min(width * 0.29, Math.Min(430, height * 0.54));
            LeftBranch.Width = RightBranch.Width = cornerW;
            LeftBranch.Height = RightBranch.Height = cornerW * 0.4;
            Canvas.SetLeft(TopRightGlow, width - 300.0);
        }

        if (_currentSeason != displayedSeason || sizeChanged)
        {
            LayoutGround(displayedSeason, width, height);
            var seasonChanged = _currentSeason != displayedSeason;
            _currentSeason = displayedSeason;
            if (seasonChanged)
            {
                ApplySeasonVisuals(displayedSeason, width, height);
            }
            else
            {
                ResetParticlesForSeason(displayedSeason, width, height);
            }
        }

        if (transition.DisplayedSeason == activeSeason || transition.DisplayedSeasonChanged)
        {
            _displayedWeather = Weather;
        }

        // Silky 60 FPS subtle breeze sway on branches, smooth season fade & cursor-hover auto-hide (CR-023)
        _elapsedSeconds += dt;
        _leftSway.Angle = SeasonMotion.Breeze(displayedSeason, _elapsedSeconds, false);
        _rightSway.Angle = SeasonMotion.Breeze(displayedSeason, _elapsedSeconds, true);
        AnimateOrnaments(displayedSeason, _elapsedSeconds);

        UpdateHoverAutoFade(width, height, dt, cursorX, cursorY, transitionAlpha);
        DrawWeather(width, height, cursorX, cursorY, transitionAlpha);
        StepParticles(displayedSeason, width, height, dt, cursorX, cursorY, transitionAlpha);
    }

    private void LayoutGround(SeasonThemeMode season, double width, double height)
    {
        if (StudioSpriteLoader.GetSeasonGroundSprite(season) is not BitmapSource art)
        {
            GroundStripImage.Source = null;
            return;
        }

        // Keep the detailed ends intact. Repeat only the quiet center, alternating
        // direction so adjacent edges match and the final tile meets the right end.
        const int end = 810;
        int middle = art.PixelWidth - 2 * end;
        double target = Math.Clamp(height * 0.036, 26, 40);
        double extra = width * art.PixelHeight / target - art.PixelWidth;
        int pairs = Math.Max(0, (int)Math.Round(extra / (2 * middle)));
        double scale = width / (art.PixelWidth + 2 * pairs * middle);
        double stripHeight = Math.Ceiling(art.PixelHeight * scale);
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawRectangle(System.Windows.Media.Brushes.Transparent, null, new Rect(0, 0, width, stripHeight));
            BitmapSource Slice(int start, int length) =>
                new CroppedBitmap(art, new Int32Rect(start, 0, length, art.PixelHeight));
            var center = Slice(end, middle);
            var reverse = new TransformedBitmap(center, new ScaleTransform(-1, 1));
            double x = Math.Round(end * scale);
            dc.DrawImage(Slice(0, end), new Rect(0, 0, x, stripHeight));
            for (int i = 0; i <= pairs * 2; i++)
            {
                double next = Math.Round((end + (i + 1) * middle) * scale);
                dc.DrawImage(i % 2 == 0 ? center : reverse, new Rect(x, 0, next - x, stripHeight));
                x = next;
            }
            dc.DrawImage(Slice(end + middle, end), new Rect(x, 0, width - x, stripHeight));
        }
        var source = new DrawingImage(drawing);
        source.Freeze();
        GroundStripImage.Source = source;
        GroundStripImage.Width = width;
        GroundStripImage.Height = stripHeight;
        Canvas.SetTop(GroundStripImage, height - stripHeight);
    }

    private void UpdateHoverAutoFade(double width, double height, double dt, double? cursorX, double? cursorY, double transitionAlpha)
    {
        bool hoverLeft = false;
        bool hoverRight = false;
        bool hoverGround = false;

        if (cursorX.HasValue && cursorY.HasValue)
        {
            var cx = cursorX.Value;
            var cy = cursorY.Value;
            var cw = LeftBranch.Width;
            var ch = LeftBranch.Height;
            var gh = GroundStripImage.Height;

            if (cx >= -10 && cx <= cw + 28 && cy >= -10 && cy <= ch + 24)
            {
                hoverLeft = true;
            }

            if (cx >= width - cw - 28 && cx <= width + 10 && cy >= -10 && cy <= ch + 24)
            {
                hoverRight = true;
            }

            if (cx >= -10 && cx <= width + 10 && cy >= height - gh - 22 && cy <= height + 16)
            {
                hoverGround = true;
            }
        }

        _leftCornerOpacity = SeasonMotion.Fade(_leftCornerOpacity, hoverLeft ? 0.0 : 1.0, dt);
        _rightCornerOpacity = SeasonMotion.Fade(_rightCornerOpacity, hoverRight ? 0.0 : 1.0, dt);
        _groundOpacity = SeasonMotion.Fade(_groundOpacity, hoverGround ? 0.0 : 1.0, dt);

        LeftBranch.Opacity = _leftCornerOpacity * transitionAlpha;
        TopLeftGlow.Opacity = 0.22 * _leftCornerOpacity * transitionAlpha;

        RightBranch.Opacity = _rightCornerOpacity * transitionAlpha;
        TopRightGlow.Opacity = 0.22 * _rightCornerOpacity * transitionAlpha;

        GroundStripImage.Opacity = _groundOpacity * transitionAlpha;
    }

    private void ApplySeasonVisuals(SeasonThemeMode season, double width, double height)
    {
        CornerLeftImage.Source = StudioSpriteLoader.GetSeasonCornerSprite(season, isRight: false);
        CornerRightImage.Source = StudioSpriteLoader.GetSeasonCornerSprite(season, isRight: true);
        SetOrnaments(season);


        var glowColor = season switch
        {
            SeasonThemeMode.Spring => WpfColor.FromArgb(200, 255, 192, 214),
            SeasonThemeMode.Summer => WpfColor.FromArgb(215, 255, 228, 128),
            SeasonThemeMode.Autumn => WpfColor.FromArgb(200, 246, 160, 96),
            _ => WpfColor.FromArgb(205, 178, 224, 255)
        };

        var glowBrush = new RadialGradientBrush(glowColor, WpfColor.FromArgb(0, glowColor.R, glowColor.G, glowColor.B));
        glowBrush.Freeze();
        TopLeftGlow.Fill = glowBrush;
        TopRightGlow.Fill = glowBrush;

        ResetParticlesForSeason(season, width, height);
    }

    private void ResetParticlesForSeason(SeasonThemeMode season, double width, double height)
    {
        var count = (int)Math.Clamp(Math.Round(width * height / 340000), 4, ParticleCount);
        for (int i = 0; i < _particles.Count; i++)
        {
            var p = _particles[i];
            p.Visual.Visibility = i < count ? Visibility.Visible : Visibility.Collapsed;
            if (i >= count) continue;

            var variant = i % 4;
            p.Visual.Source = StudioSpriteLoader.GetSeasonParticle(season, variant);
            p.Butterfly = season == SeasonThemeMode.Summer && variant == 0;
            var depth = _rng.NextDouble();
            var size = season switch
            {
                SeasonThemeMode.Spring when variant % 2 == 1 => 12,
                SeasonThemeMode.Autumn => 16,
                _ => 14
            };
            p.Visual.Width = p.Visual.Height = size + depth * 4;
            p.BaseOpacity = 0.82 + depth * 0.16;
            p.X = (i + _rng.NextDouble()) * width / count;
            p.Y = _rng.NextDouble() * height;
            p.Phase = _rng.NextDouble() * Math.Tau;
            p.Angle = _rng.NextDouble() * 360;
            var snow = season == SeasonThemeMode.Winter;
            p.SpeedY = p.Butterfly ? -28 - depth * 24 : (snow ? 17 : 26) + depth * 20;
            p.DriftX = _rng.NextDouble() * 16 - 8;
            p.SwayAmp = (snow ? 12 : 26) + depth * 18;
            p.SwayFreq = (snow ? 0.55 : 0.86) + depth * 0.62;
            p.SpinSpeed = (snow ? 9 : 24) * (1 + depth) * (_rng.Next(2) == 0 ? -1 : 1);
        }
    }

    private void StepParticles(SeasonThemeMode season, double width, double height,
        double dt, double? cursorX, double? cursorY, double transitionAlpha)
    {
        foreach (var p in _particles)
        {
            if (p.Visual.Visibility != Visibility.Visible) break;
            p.Y += p.SpeedY * dt;
            p.X += p.DriftX * dt;
            p.Angle = (p.Angle + p.SpinSpeed * dt) % 360;
            if (p.Y > height + 42 || p.Y < -42)
            {
                p.Y = p.SpeedY > 0 ? -40 : height + 40;
                p.X = _rng.NextDouble() * width;
            }
            // Wrap only after the full arc of the sprite has left the screen.
            var margin = p.SwayAmp + 36;
            if (p.X > width + margin) p.X = -margin;
            else if (p.X < -margin) p.X = width + margin;

            var phase = _elapsedSeconds * p.SwayFreq + p.Phase;
            var x = p.X + Math.Sin(phase) * p.SwayAmp;
            var y = p.Y + Math.Sin(phase * 2) * (p.Butterfly ? 11 : 3);
            var radius = p.Visual.Width / 2;
            p.Translate.X = x - radius;
            p.Translate.Y = y - radius;
            p.Rotate.Angle = p.Butterfly ? 24 * Math.Cos(phase) : p.Angle + 12 * Math.Sin(phase);
            p.Flutter.ScaleX = p.Butterfly ? 0.8 + 0.2 * Math.Cos(phase * 10)
                : season == SeasonThemeMode.Winter ? 1 : 0.91 + 0.09 * Math.Sin(phase * 2);

            var opacity = p.BaseOpacity * Math.Clamp(Math.Min(y, height - y) / 56, 0, 1);
            if (cursorX.HasValue && cursorY.HasValue)
            {
                var dx = x - cursorX.Value;
                var dy = y - cursorY.Value;
                var u = Math.Clamp((Math.Sqrt(dx * dx + dy * dy) - radius - 12) / 44, 0, 1);
                opacity *= u * u * (3 - 2 * u);
            }
            p.Visual.Opacity = opacity * transitionAlpha;
        }
    }
}




