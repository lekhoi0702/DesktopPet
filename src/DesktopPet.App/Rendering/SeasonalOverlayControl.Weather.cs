using DesktopPet.Core.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Image = System.Windows.Controls.Image;
using Color = System.Windows.Media.Color;

namespace DesktopPet.App.Rendering;

public partial class SeasonalOverlayControl
{
    public Ambience Weather { get; set; }
    private Ambience _displayedWeather;
    private readonly Image _orb = new() { Width=46, Height=40 };
    private readonly Canvas _weather = new() { IsHitTestVisible=false };
    private readonly TranslateTransform _orbPosition = new();
    private readonly Ellipse[] _motes = new Ellipse[6];
    private readonly TranslateTransform[] _drifts = new TranslateTransform[6];
    private readonly Ellipse _mist = new() { Height=70 };

    private RadialGradientBrush _firefly = null!;

    private void SetupWeather()
    {
        RootCanvas.Children.Insert(0,_weather);
        _weather.Children.Add(_mist);
        _mist.Fill = new RadialGradientBrush(Color.FromArgb(73,255,255,255),Colors.Transparent);
        _orb.RenderTransform = _orbPosition;
        _weather.Children.Add(_orb);
        var light = new RadialGradientBrush(Colors.LightYellow,Colors.Transparent);
        light.GradientStops.Add(new GradientStop(Color.FromArgb(190,255,216,71),0.32));
        light.Freeze();
        _firefly=light;
        for (int i=0;i<_motes.Length;i++)
        {
            _drifts[i]=new TranslateTransform();
            _motes[i]=new Ellipse { RenderTransform=_drifts[i],Width=14,Height=14,Fill=light };
            _weather.Children.Add(_motes[i]);
        }
    }

    private void DrawWeather(double w, double h, double? cx, double? cy, double transitionAlpha)
    {
        var weather = _displayedWeather;
        _weather.Opacity = transitionAlpha;
        var t = _elapsedSeconds;
        double Fade(double x,double y) => cx is double mx && cy is double my
            ? Math.Clamp((Math.Sqrt((x-mx)*(x-mx)+(y-my)*(y-my))-38)/45,0,1) : 1;
        _orb.Visibility = weather.Night || weather.Morning ? Visibility.Visible : Visibility.Collapsed;
        if (_orb.Visibility == Visibility.Visible)
        {
            _orb.Source = StudioSpriteLoader.PlayArt(weather.Night ? "moon" : "sun");
            _orbPosition.X = LeftBranch.Width * .78;
            _orbPosition.Y = LeftBranch.Height * .39 + 3*Math.Sin(t);
            _orb.Opacity = .9*Fade(_orbPosition.X+23,_orbPosition.Y+20)*_leftCornerOpacity;
        }
        _mist.Visibility = weather.Morning ? Visibility.Visible : Visibility.Collapsed;
        _mist.Width = w;
        Canvas.SetTop(_mist,h-73);
        _mist.Opacity = _groundOpacity*(.65+.24*Math.Sin(.61*t));
        for (int i=0;i<_motes.Length;i++)
        {
            var v = _motes[i];
            v.Visibility = weather.Night && !weather.Snow ? Visibility.Visible : Visibility.Collapsed;
            if(v.Visibility!=Visibility.Visible) continue;
            var phase = t*(.62+.047*i)+i*3.4;
            var x = (i+.5)*w/_motes.Length + 26*Math.Sin(phase);
            var y = h-80+36*Math.Cos(phase*1.6);
            double opacity = .55+.42*Math.Sin(phase*2);
            v.Width = 14;
            v.Height = 14;
            v.Fill = _firefly;
            _drifts[i].X=x;
            _drifts[i].Y=y;
            v.Opacity = opacity * Fade(x,y) * _groundOpacity;
        }
    }
}
