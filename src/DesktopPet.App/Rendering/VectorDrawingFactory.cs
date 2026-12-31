using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopPet.Core.Models;
using DesktopPet.Core.Sprites;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;
using WpfPen = System.Windows.Media.Pen;
using WpfPoint = System.Windows.Point;

namespace DesktopPet.App.Rendering;

public static class VectorDrawingFactory
{
    private static readonly Dictionary<(PetSpecies, GrowthStage, PetAnimationState, PetFacingAngle, int, bool, bool), ImageSource> PetImageCache = [];
    private static readonly Dictionary<FoodType, ImageSource> FoodImageCache = [];
    private static readonly Dictionary<string, ImageSource> EmotionImageCache = [];
    private static readonly Dictionary<(bool, int), ImageSource> HouseImageCache = [];
    private static readonly Dictionary<(FoodType?, bool, int), ImageSource> FoodTrayImageCache = [];
    private static ImageSource? _medicineImage;
    private static ImageSource? _ballImage;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static ImageSource GetPetImage(
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        int frameIndex,
        bool flipHorizontal,
        PetFacingAngle angle = PetFacingAngle.Front,
        bool isBlinking = false)
    {
        var blink = isBlinking && state is PetAnimationState.Idle or PetAnimationState.Walk;
        var frames = VectorSpriteCatalog.GetPetFrames(species, stage, state, angle, blink);
        var idx = Math.Abs(frameIndex) % frames.Count;
        var key = (species, stage, state, angle, idx, flipHorizontal, blink);

        if (PetImageCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var img = BuildDrawingImage(frames[idx], flipHorizontal);
        PetImageCache[key] = img;
        return img;
    }

    public static ImageSource GetFoodImage(FoodType foodType)
    {
        if (FoodImageCache.TryGetValue(foodType, out var cached))
        {
            return cached;
        }

        var img = BuildDrawingImage(VectorSpriteCatalog.GetFoodSprite(foodType), flipHorizontal: false);
        FoodImageCache[foodType] = img;
        return img;
    }

    public static ImageSource GetMedicineImage()
    {
        return _medicineImage ??= BuildDrawingImage(VectorSpriteCatalog.GetMedicineSprite(), flipHorizontal: false);
    }

    public static ImageSource GetBallImage()
    {
        return _ballImage ??= BuildDrawingImage(VectorSpriteCatalog.GetBallSprite(), flipHorizontal: false);
    }

    public static ImageSource GetHouseImage(bool isOccupied, int frameIndex)
    {
        var f = Math.Abs(frameIndex) % 2;
        var key = (isOccupied, f);
        if (HouseImageCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var img = BuildDrawingImage(VectorSpriteCatalog.GetHouseSprite(isOccupied, f), flipHorizontal: false);
        HouseImageCache[key] = img;
        return img;
    }

    public static ImageSource GetFoodTrayImage(FoodType? foodType, int servingsRemaining, int frameIndex)
    {
        var hasFood = foodType.HasValue && servingsRemaining > 0;
        var f = hasFood ? Math.Abs(frameIndex) % 2 : 0;
        var key = (hasFood ? foodType : null, hasFood, f);
        if (FoodTrayImageCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var img = BuildDrawingImage(VectorSpriteCatalog.GetFoodTraySprite(foodType, servingsRemaining, f), flipHorizontal: false);
        FoodTrayImageCache[key] = img;
        return img;
    }

    public static ImageSource GetEmotionImage(string emotionKey)
    {
        var normalized = string.IsNullOrWhiteSpace(emotionKey) ? "sparkle" : emotionKey.Trim().ToLowerInvariant();
        if (EmotionImageCache.TryGetValue(normalized, out var cached))
        {
            return cached;
        }

        var img = BuildDrawingImage(VectorSpriteCatalog.GetEmotionSprite(normalized), flipHorizontal: false);
        EmotionImageCache[normalized] = img;
        return img;
    }

    public static Icon CreateTrayIcon()
    {
        // Render anti-aliased 32x32 vector cartoon Cat icon for Windows System Tray
        var source = GetPetImage(PetSpecies.Cat, GrowthStage.Baby, PetAnimationState.Idle, 0, flipHorizontal: false);
        const int size = 32;

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(source, new Rect(0, 0, size, size));
        }

        var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        ms.Position = 0;

        using var bmp = new Bitmap(ms);
        var hIcon = bmp.GetHicon();
        try
        {
            using var tempIcon = Icon.FromHandle(hIcon);
            return (Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static DrawingImage BuildDrawingImage(VectorSprite sprite, bool flipHorizontal)
    {
        var rootGroup = new DrawingGroup();

        // Invisible viewbox frame so DrawingImage keeps exact 100x100 aspect & smooth transforms
        rootGroup.Children.Add(new GeometryDrawing(
            System.Windows.Media.Brushes.Transparent,
            null,
            new RectangleGeometry(new Rect(0, 0, sprite.ViewBoxWidth, sprite.ViewBoxHeight))));

        var contentGroup = new DrawingGroup();
        var transformGroup = new TransformGroup();

        var cx = sprite.ViewBoxWidth / 2.0;
        var cy = sprite.ViewBoxHeight / 2.0;

        // Apply squash-and-stretch anchored near pet feet, plus gentle tilt & optional horizontal flip
        transformGroup.Children.Add(new ScaleTransform(
            flipHorizontal ? -sprite.ScaleX : sprite.ScaleX,
            sprite.ScaleY,
            cx,
            sprite.ViewBoxHeight * 0.85));

        if (Math.Abs(sprite.TiltDegrees) > 0.01)
        {
            transformGroup.Children.Add(new RotateTransform(
                flipHorizontal ? -sprite.TiltDegrees : sprite.TiltDegrees,
                cx,
                sprite.ViewBoxHeight * 0.8));
        }

        if (Math.Abs(sprite.OffsetX) > 0.01 || Math.Abs(sprite.OffsetY) > 0.01)
        {
            transformGroup.Children.Add(new TranslateTransform(sprite.OffsetX, sprite.OffsetY));
        }

        contentGroup.Transform = transformGroup;

        foreach (var shape in sprite.Shapes)
        {
            var drawing = BuildShapeDrawing(shape);
            if (drawing is not null)
            {
                contentGroup.Children.Add(drawing);
            }
        }

        rootGroup.Children.Add(contentGroup);

        var image = new DrawingImage(rootGroup);
        image.Freeze();
        return image;
    }

    private static Drawing? BuildShapeDrawing(VectorShape shape)
    {
        Geometry? geometry = shape switch
        {
            VectorEllipseShape e => new EllipseGeometry(new WpfPoint(e.CenterX, e.CenterY), e.RadiusX, e.RadiusY),
            VectorRoundedRectShape r => new RectangleGeometry(new Rect(r.X, r.Y, r.Width, r.Height), r.CornerRadius, r.CornerRadius),
            VectorPathShape p => Geometry.Parse(p.PathData),
            _ => null
        };

        if (geometry is null)
        {
            return null;
        }

        if (Math.Abs(shape.RotationDegrees) > 0.01)
        {
            geometry = geometry.Clone();
            geometry.Transform = new RotateTransform(shape.RotationDegrees, shape.PivotX, shape.PivotY);
        }

        var brush = CreateBrush(shape.Fill);
        var pen = CreatePen(shape.Stroke);

        var gd = new GeometryDrawing(brush, pen, geometry);
        if (shape.Opacity < 0.999)
        {
            var opacityGroup = new DrawingGroup { Opacity = shape.Opacity };
            opacityGroup.Children.Add(gd);
            return opacityGroup;
        }

        return gd;
    }

    private static WpfBrush? CreateBrush(VectorFill? fill)
    {
        if (fill is null)
        {
            return null;
        }

        var startColor = ToWpfColor(fill.PrimaryArgb);
        if (fill.GradientEndArgb is null)
        {
            return new SolidColorBrush(startColor);
        }

        var endColor = ToWpfColor(fill.GradientEndArgb.Value);
        if (fill.IsRadial)
        {
            return new RadialGradientBrush(startColor, endColor)
            {
                Center = new WpfPoint(0.5, 0.5),
                GradientOrigin = new WpfPoint(0.45, 0.42),
                RadiusX = 0.52,
                RadiusY = 0.52
            };
        }

        var angleRad = fill.GradientAngleDegrees * Math.PI / 180.0;
        var dx = Math.Cos(angleRad) * 0.5;
        var dy = Math.Sin(angleRad) * 0.5;

        return new LinearGradientBrush(
            startColor,
            endColor,
            new WpfPoint(0.5 - dx, 0.5 - dy),
            new WpfPoint(0.5 + dx, 0.5 + dy));
    }

    private static WpfPen? CreatePen(VectorStroke? stroke)
    {
        if (stroke is null || stroke.Thickness <= 0)
        {
            return null;
        }

        return new WpfPen(new SolidColorBrush(ToWpfColor(stroke.ColorArgb)), stroke.Thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
    }

    private static WpfColor ToWpfColor(uint argb) => WpfColor.FromArgb(
        (byte)((argb >> 24) & 0xFF),
        (byte)((argb >> 16) & 0xFF),
        (byte)((argb >> 8) & 0xFF),
        (byte)(argb & 0xFF));
}
