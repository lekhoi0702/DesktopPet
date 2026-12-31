using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DesktopPet.Core.Models;

namespace DesktopPet.App.Rendering;

/// <summary>
/// Lightweight, 100% click-through vector FX layer that renders cartoon combat impacts,
/// shockwaves, sparks, dust puffs, wind gusts, and camera flashes for Pepe × Hazen scenes.
/// </summary>
public sealed class PairImpactLayer : FrameworkElement
{
    private static readonly System.Windows.Media.Pen InkPen = CreatePen(System.Windows.Media.Color.FromRgb(45, 30, 24), 1.8);
    private static readonly System.Windows.Media.Pen ThinInkPen = CreatePen(System.Windows.Media.Color.FromRgb(45, 30, 24), 1.3);
    private static readonly Typeface ComicTypeface = new(new System.Windows.Media.FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);

    private readonly List<PairImpactEffectState> _effects = [];

    public PairImpactLayer()
    {
        IsHitTestVisible = false;
        Visibility = Visibility.Collapsed;
    }

    public void UpdateEffects(IReadOnlyList<PairImpactEffectState>? effects, WorkAreaRect area)
    {
        if (Math.Abs(Width - area.Width) > 0.5 || Math.Abs(Height - area.Height) > 0.5)
        {
            Width = area.Width;
            Height = area.Height;
        }

        _effects.Clear();
        if (effects is { Count: > 0 })
        {
            for (int i = 0; i < effects.Count; i++)
            {
                _effects.Add(effects[i]);
            }
            if (Visibility != Visibility.Visible)
            {
                Visibility = Visibility.Visible;
            }
            InvalidateVisual();
        }
        else if (Visibility != Visibility.Collapsed)
        {
            Visibility = Visibility.Collapsed;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (_effects.Count == 0) return;

        for (int i = 0; i < _effects.Count; i++)
        {
            var fx = _effects[i];
            switch (fx.Kind)
            {
                case PairImpactKind.BlockShockwave:
                    DrawBlockShockwave(dc, fx);
                    break;
                case PairImpactKind.HitBurst:
                    DrawHitBurst(dc, fx);
                    break;
                case PairImpactKind.ClashExplosion:
                    DrawClashExplosion(dc, fx);
                    break;
                case PairImpactKind.DustPuff:
                    DrawDustPuff(dc, fx);
                    break;
                case PairImpactKind.FistSpark:
                    DrawFistSpark(dc, fx);
                    break;
                case PairImpactKind.CameraFlash:
                    DrawCameraFlash(dc, fx);
                    break;
                case PairImpactKind.WindGust:
                    DrawWindGust(dc, fx);
                    break;
            }
        }
    }

    private static void DrawBlockShockwave(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p);
        double alpha = Math.Clamp(1.0 - Math.Pow(p, 1.6), 0.0, 1.0);
        double s = fx.Intensity;

        // Expanding crisp guard shockwave ring
        double ringR = (10.0 + 32.0 * ease) * s;
        var ringPen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 230), 255, 196, 61), 3.2 * (1.0 - 0.45 * p));
        dc.DrawEllipse(null, ringPen, new System.Windows.Point(fx.CenterX, fx.CenterY), ringR * 0.72, ringR);

        // Guard contact starburst
        if (p < 0.75)
        {
            double burstScale = (1.0 - p / 0.75) * s;
            var star = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 8, 9.0 * burstScale, 20.0 * burstScale, p * 0.6);
            var fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 245), 224, 251, 252));
            fill.Freeze();
            dc.DrawGeometry(fill, ThinInkPen, star);
        }

        // Flying metallic guard sparks
        DrawRadialSparks(dc, fx.CenterX, fx.CenterY, 6, 10.0 * s, 38.0 * s, p, alpha,
            System.Windows.Media.Color.FromRgb(255, 224, 102), angleOffset: fx.Direction > 0 ? -0.3 : Math.PI - 0.3);

        if (!string.IsNullOrEmpty(fx.Label))
        {
            DrawComicLabel(dc, fx.Label, fx.CenterX, fx.CenterY - 26.0 * s - 12.0 * ease, 13.5 * s, alpha,
                System.Windows.Media.Color.FromRgb(128, 237, 255));
        }
    }

    private static void DrawHitBurst(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p);
        double alpha = Math.Clamp(1.0 - Math.Pow(p, 1.7), 0.0, 1.0);
        double s = fx.Intensity;

        // Sharp cartoon impact starburst
        double outerR = (15.0 + 22.0 * ease) * s;
        double innerR = (7.0 + 6.0 * ease) * s;
        var star = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 9, innerR, outerR, 0.25);
        var outerBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 245), 255, 107, 53));
        outerBrush.Freeze();
        dc.DrawGeometry(outerBrush, InkPen, star);

        // Hot cream inner flash
        if (p < 0.65)
        {
            double coreAlpha = (1.0 - p / 0.65);
            var coreStar = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 7, innerR * 0.55, outerR * 0.58, 0.6);
            var coreBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(coreAlpha * 250), 255, 243, 176));
            coreBrush.Freeze();
            dc.DrawGeometry(coreBrush, null, coreStar);
        }

        DrawRadialSparks(dc, fx.CenterX, fx.CenterY, 7, 12.0 * s, 42.0 * s, p, alpha,
            System.Windows.Media.Color.FromRgb(255, 175, 64), angleOffset: 0.2);

        if (!string.IsNullOrEmpty(fx.Label))
        {
            DrawComicLabel(dc, fx.Label, fx.CenterX + fx.Direction * 8.0, fx.CenterY - 24.0 * s - 14.0 * ease, 14.5 * s, alpha,
                System.Windows.Media.Color.FromRgb(255, 120, 65));
        }
    }

    private static void DrawClashExplosion(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p);
        double alpha = Math.Clamp(1.0 - Math.Pow(p, 2.2), 0.0, 1.0);
        double s = fx.Intensity;

        // Bright radial impact aura
        double auraR = (22.0 + 36.0 * ease) * s;
        var auraBrush = new RadialGradientBrush(
            System.Windows.Media.Color.FromArgb((byte)(alpha * 220), 255, 248, 200),
            System.Windows.Media.Color.FromArgb(0, 255, 120, 30));
        auraBrush.Freeze();
        dc.DrawEllipse(auraBrush, null, new System.Windows.Point(fx.CenterX, fx.CenterY), auraR, auraR);

        // Double expanding shockwave rings
        double ring1R = (10.0 + 48.0 * ease) * s;
        var ring1Pen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 235), 255, 145, 36), 3.6 * (1.0 - 0.5 * p));
        dc.DrawEllipse(null, ring1Pen, new System.Windows.Point(fx.CenterX, fx.CenterY), ring1R, ring1R * 0.88);

        if (p > 0.12)
        {
            double ring2P = Math.Clamp((p - 0.12) / 0.88, 0.0, 1.0);
            double ring2R = (12.0 + 54.0 * (1.0 - (1.0 - ring2P) * (1.0 - ring2P))) * s;
            var ring2Pen = CreatePen(System.Windows.Media.Color.FromArgb((byte)((1.0 - ring2P) * 200), 255, 230, 109), 2.2);
            dc.DrawEllipse(null, ring2Pen, new System.Windows.Point(fx.CenterX, fx.CenterY), ring2R * 1.08, ring2R * 0.92);
        }

        // Giant 12-point comic clash starburst
        double starOuter = (20.0 + 26.0 * ease) * s * (1.0 - 0.25 * p);
        double starInner = (9.0 + 7.0 * ease) * s * (1.0 - 0.2 * p);
        var star = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 12, starInner, starOuter, p * 0.35);
        var starBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 250), 255, 209, 102));
        starBrush.Freeze();
        dc.DrawGeometry(starBrush, InkPen, star);

        // White-hot center core
        var core = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 8, starInner * 0.55, starOuter * 0.58, -p * 0.4);
        var coreBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 255), 255, 252, 235));
        coreBrush.Freeze();
        dc.DrawGeometry(coreBrush, null, core);

        // High-energy flying shards
        DrawRadialSparks(dc, fx.CenterX, fx.CenterY, 10, 16.0 * s, 56.0 * s, p, alpha,
            System.Windows.Media.Color.FromRgb(255, 230, 109), angleOffset: 0.15);

        if (!string.IsNullOrEmpty(fx.Label))
        {
            double popY = fx.CenterY - 34.0 * s - 16.0 * ease;
            DrawComicLabel(dc, fx.Label, fx.CenterX, popY, 17.5 * s, alpha,
                System.Windows.Media.Color.FromRgb(255, 214, 70));
        }
    }

    private static void DrawFistSpark(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p);
        double alpha = Math.Clamp(1.0 - Math.Pow(p, 1.6), 0.0, 1.0);
        double s = fx.Intensity;

        var star = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 6, 5.0 * s, (11.0 + 10.0 * ease) * s, 0.3);
        var fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 245), 255, 214, 102));
        fill.Freeze();
        dc.DrawGeometry(fill, ThinInkPen, star);

        DrawRadialSparks(dc, fx.CenterX, fx.CenterY, 4, 9.0 * s, 26.0 * s, p, alpha,
            System.Windows.Media.Color.FromRgb(255, 190, 90), angleOffset: 0.4);
    }

    private static void DrawDustPuff(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p);
        double alpha = Math.Clamp(Math.Sin(p * Math.PI) * 1.1, 0.0, 1.0) * (1.0 - 0.35 * p);
        double s = fx.Intensity;

        var fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 210), 238, 232, 220));
        fill.Freeze();
        var stroke = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 130), 110, 92, 82), 1.1);

        for (int k = -1; k <= 1; k++)
        {
            double spreadX = fx.Direction * (6.0 + 14.0 * ease) + k * 7.0 * s;
            double driftY = -Math.Abs(k) * 2.5 - 8.0 * ease;
            double r = (5.5 + 4.5 * ease - Math.Abs(k) * 1.1) * s;
            dc.DrawEllipse(fill, stroke, new System.Windows.Point(fx.CenterX + spreadX, fx.CenterY + driftY), r, r * 0.78);
        }
    }

    private static void DrawCameraFlash(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double alpha = Math.Clamp(Math.Sin(p * Math.PI) * 1.2, 0.0, 1.0);
        double s = fx.Intensity * (0.65 + 0.55 * Math.Sin(p * Math.PI));

        double auraR = 32.0 * s;
        var aura = new RadialGradientBrush(
            System.Windows.Media.Color.FromArgb((byte)(alpha * 245), 255, 255, 250),
            System.Windows.Media.Color.FromArgb(0, 255, 240, 180));
        aura.Freeze();
        dc.DrawEllipse(aura, null, new System.Windows.Point(fx.CenterX, fx.CenterY), auraR, auraR);

        var cross = BuildStarburstGeometry(fx.CenterX, fx.CenterY, 4, 3.5 * s, 26.0 * s, 0.0);
        var crossBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 255), 255, 255, 255));
        crossBrush.Freeze();
        dc.DrawGeometry(crossBrush, null, cross);
    }

    private static void DrawWindGust(DrawingContext dc, PairImpactEffectState fx)
    {
        double p = Math.Clamp(fx.Progress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p);
        double alpha = Math.Clamp(1.0 - Math.Pow(p, 1.5), 0.0, 1.0);
        double s = fx.Intensity;
        double dir = fx.Direction >= 0 ? 1.0 : -1.0;

        var windPen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 210), 220, 244, 255), 2.4);
        var rimPen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 140), 110, 148, 170), 3.6);

        for (int row = -1; row <= 1; row++)
        {
            double y = fx.CenterY + row * 9.0 * s;
            double x0 = fx.CenterX + dir * (6.0 + 26.0 * ease - Math.Abs(row) * 4.0);
            double len = (24.0 - Math.Abs(row) * 5.0) * s;
            var p0 = new System.Windows.Point(x0, y);
            var p1 = new System.Windows.Point(x0 + dir * len, y + row * 2.5);
            dc.DrawLine(rimPen, p0, p1);
            dc.DrawLine(windPen, p0, p1);
        }
    }

    private static void DrawRadialSparks(
        DrawingContext dc,
        double cx,
        double cy,
        int count,
        double startDist,
        double endDist,
        double progress,
        double alpha,
        System.Windows.Media.Color color,
        double angleOffset)
    {
        double ease = 1.0 - (1.0 - progress) * (1.0 - progress);
        var sparkPen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 240), color.R, color.G, color.B), 2.4 * (1.0 - 0.4 * progress));
        var outlinePen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 210), 45, 30, 24), 4.0 * (1.0 - 0.4 * progress));

        for (int i = 0; i < count; i++)
        {
            double a = angleOffset + i * (Math.Tau / count);
            double r0 = startDist + (endDist - startDist) * (ease * 0.65);
            double r1 = r0 + 8.0 + 6.0 * (1.0 - progress);
            var p0 = new System.Windows.Point(cx + Math.Cos(a) * r0, cy + Math.Sin(a) * r0);
            var p1 = new System.Windows.Point(cx + Math.Cos(a) * r1, cy + Math.Sin(a) * r1);
            dc.DrawLine(outlinePen, p0, p1);
            dc.DrawLine(sparkPen, p0, p1);
        }
    }

    private static StreamGeometry BuildStarburstGeometry(
        double cx,
        double cy,
        int points,
        double innerRadius,
        double outerRadius,
        double rotationRad)
    {
        var geom = new StreamGeometry();
        using (var ctx = geom.Open())
        {
            int total = points * 2;
            for (int i = 0; i < total; i++)
            {
                double r = (i % 2 == 0) ? outerRadius : innerRadius;
                double a = rotationRad + i * (Math.PI / points);
                var pt = new System.Windows.Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
                if (i == 0) ctx.BeginFigure(pt, isFilled: true, isClosed: true);
                else ctx.LineTo(pt, isStroked: true, isSmoothJoin: false);
            }
        }
        geom.Freeze();
        return geom;
    }

    private static void DrawComicLabel(
        DrawingContext dc,
        string text,
        double cx,
        double cy,
        double fontSize,
        double alpha,
        System.Windows.Media.Color fillColor)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            System.Windows.FlowDirection.LeftToRight,
            ComicTypeface,
            fontSize,
            System.Windows.Media.Brushes.White,
            1.0);
        var origin = new System.Windows.Point(cx - formatted.Width / 2.0, cy - formatted.Height / 2.0);
        var outlineGeo = formatted.BuildGeometry(origin);
        var outlinePen = CreatePen(System.Windows.Media.Color.FromArgb((byte)(alpha * 245), 45, 30, 24), 3.2);
        var fillBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(alpha * 255), fillColor.R, fillColor.G, fillColor.B));
        fillBrush.Freeze();
        dc.DrawGeometry(fillBrush, outlinePen, outlineGeo);
    }

    private static System.Windows.Media.Pen CreatePen(System.Windows.Media.Color color, double thickness)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var pen = new System.Windows.Media.Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }
}
