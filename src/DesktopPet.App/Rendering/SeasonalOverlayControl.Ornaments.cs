using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DesktopPet.Core.Models;
using Color = System.Windows.Media.Color;

namespace DesktopPet.App.Rendering;

public partial class SeasonalOverlayControl
{
    private readonly RotateTransform _bell = new(0, 184, 38);
    private readonly RotateTransform _tip = new();
    private readonly RotateTransform _crystal = new(0, 186, 149);
    private readonly RotateTransform _farCrystal = new(0, 309, 148);
    private readonly List<Ellipse> _lights = [];

    private void SetupOrnaments()
    {
        Chime.RenderTransform = _bell;
        LeftTip.RenderTransform = _tip;
        LeftPendant.RenderTransform = _crystal;
        RightPendant.RenderTransform = _farCrystal;
        var glow = new RadialGradientBrush();
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(255,255,255,243), 0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(185,255,211,94), 0.22));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,166,41), 1));
        glow.Freeze();
        void Light(Canvas parent, double x, double y)
        {
            var light = new Ellipse { Width = 56, Height = 56, Fill = glow };
            Canvas.SetLeft(light, x - 28);
            Canvas.SetTop(light, y - 28);
            parent.Children.Add(light);
            _lights.Add(light);
        }
        // Bulb centers in the 640 x 256 branch artwork.
        Light(LeftLights, 19, 65);
        Light(LeftLights, 202, 116);
        Light(LeftLights, 240, 32);
        Light(LeftLights, 431, 46);
        Light(RightLights, 256, 60);
        Light(RightLights, 309, 79);
        Light(RightLights, 425, 29);
        Light(RightLights, 531, 166);
        Light(RightLights, 619, 61);
    }

    private void SetOrnaments(SeasonThemeMode season)
    {
        bool winter = season == SeasonThemeMode.Winter;
        bool summer = season == SeasonThemeMode.Summer;
        LeftLights.Visibility = RightLights.Visibility = winter ? Visibility.Visible : Visibility.Collapsed;
        LeftPendant.Source = winter || summer ? StudioSpriteLoader.GetSeasonCornerSprite(season, false, "_pendant") : null;
        LeftTip.Source = winter || summer ? StudioSpriteLoader.GetSeasonCornerSprite(season, false, "_tip") : null;
        RightPendant.Source = winter ? StudioSpriteLoader.GetSeasonCornerSprite(season, true, "_pendant") : null;
        _tip.CenterX = summer ? 185 : 333;
        _tip.CenterY = summer ? 155 : 128;
        _bell.Angle = _crystal.Angle = _tip.Angle = _farCrystal.Angle = 0;
    }

    private void AnimateOrnaments(SeasonThemeMode season, double t)
    {
        if (season == SeasonThemeMode.Summer)
        {
            // The light paper strip follows the heavier glass bell with a delay.
            _bell.Angle = 4.1 * Math.Sin(t * 2.23) + 1.9 * Math.Sin(t * 1.17 - 0.5);
            _tip.Angle = 7 * Math.Sin(t * 2.23 - 0.68) + 3.4 * Math.Sin(t * 3.8);
        }
        else if (season == SeasonThemeMode.Winter)
        {
            _crystal.Angle = 3.7 * Math.Sin(t * 2.42);
            _tip.Angle = 4.6 * Math.Sin(t * 2.86 + 0.5);
            _farCrystal.Angle = 3.8 * Math.Sin(t * 2.48 - 1.1);
            for (int i = 0; i < _lights.Count; i++)
                _lights[i].Opacity = 0.52 + 0.34 * Math.Sin(t * (1.4 + i * 0.08) + i * 2.2);
        }
    }
}
