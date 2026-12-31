using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;

namespace DesktopPet.App.Rendering;

/// <summary>
/// Slices, calibrates, anchors, and caches all 90 Pepe (Ếch Suy) poses from the 10 transparent
/// sprite sheets into uniform 256x256 frozen BitmapSources so every pose shares consistent
/// anatomical scale, grounded foot baseline, and tight window-edge hand contact.
/// </summary>
public static class PepeMotionSpriteLoader
{
    private const int OutputSize = 256;
    private const double VirtualSize = 420.0;
    private const double VirtualBaselineY = 413.0;
    private const double ToOutputScale = OutputSize / VirtualSize;

    private static readonly Dictionary<PepeSheet, BitmapSource?> SheetCache = [];
    private static readonly Dictionary<(PepeSheet Sheet, int Frame, bool Flip), BitmapSource?> FrameCache = [];
    private static readonly Dictionary<(string Name, bool Flip), BitmapSource?> InteractCache = [];

    private static readonly IReadOnlyDictionary<PepeSheet, string> SheetNames = new Dictionary<PepeSheet, string>
    {
        [PepeSheet.Walk] = "walk",
        [PepeSheet.Wall] = "wall",
        [PepeSheet.Climb] = "climb",
        [PepeSheet.Jump] = "jump",
        [PepeSheet.Fall] = "fall",
        [PepeSheet.Rest] = "rest",
        [PepeSheet.Mood] = "mood",
        [PepeSheet.Touch] = "touch",
        [PepeSheet.Splat] = "splat",
        [PepeSheet.Play] = "play"
    };

    // Per-sheet scale calibration so Pepe's standing height stays uniform (~372 virtual px) across all 10 sheets.
    private static readonly IReadOnlyDictionary<PepeSheet, double> SheetScale = new Dictionary<PepeSheet, double>
    {
        [PepeSheet.Walk] = 1.06,
        [PepeSheet.Wall] = 1.00,
        [PepeSheet.Climb] = 0.98,
        [PepeSheet.Jump] = 1.03,
        [PepeSheet.Fall] = 1.00,
        [PepeSheet.Rest] = 0.98,
        [PepeSheet.Mood] = 1.00,
        [PepeSheet.Touch] = 1.00,
        [PepeSheet.Splat] = 1.00,
        [PepeSheet.Play] = 1.02
    };

    // Exact source rectangles (x, y, width, height) in the 1254x1254 transparent sheets.
    private static readonly IReadOnlyDictionary<PepeSheet, Int32Rect[]> FrameRects = new Dictionary<PepeSheet, Int32Rect[]>
    {
        [PepeSheet.Splat] =
        [
            new(60, 40, 354, 306), new(482, 10, 238, 356), new(875, 70, 226, 318),
            new(88, 462, 172, 352), new(487, 413, 224, 401), new(879, 468, 175, 362),
            new(92, 846, 180, 401), new(476, 836, 220, 390), new(795, 856, 402, 370)
        ],
        [PepeSheet.Walk] =
        [
            new(147, 36, 191, 348), new(513, 47, 217, 335), new(887, 41, 271, 339),
            new(118, 453, 245, 344), new(513, 447, 193, 349), new(893, 440, 257, 358),
            new(94, 859, 277, 349), new(497, 856, 254, 352), new(877, 859, 269, 349)
        ],
        [PepeSheet.Wall] =
        [
            new(87, 86, 201, 304), new(504, 53, 222, 338), new(922, 22, 207, 372),
            new(83, 437, 205, 372), new(505, 425, 238, 359), new(920, 425, 242, 368),
            new(86, 843, 214, 386), new(502, 848, 214, 363), new(910, 846, 260, 384)
        ],
        [PepeSheet.Climb] =
        [
            new(95, 36, 249, 361), new(491, 17, 250, 385), new(916, 20, 247, 381),
            new(129, 430, 180, 385), new(506, 432, 219, 369), new(881, 436, 332, 372),
            new(82, 858, 259, 383), new(483, 846, 273, 395), new(867, 899, 346, 325)
        ],
        [PepeSheet.Jump] =
        [
            new(95, 49, 255, 342), new(506, 103, 258, 289), new(859, 41, 331, 349),
            new(39, 447, 349, 328), new(453, 449, 346, 279), new(895, 463, 276, 342),
            new(65, 889, 302, 326), new(468, 949, 305, 275), new(896, 854, 282, 363)
        ],
        [PepeSheet.Fall] =
        [
            new(95, 31, 273, 368), new(431, 39, 353, 356), new(833, 86, 390, 232),
            new(21, 574, 380, 182), new(448, 533, 356, 224), new(875, 516, 352, 233),
            new(52, 905, 313, 315), new(479, 869, 289, 346), new(927, 846, 230, 377)
        ],
        [PepeSheet.Rest] =
        [
            new(118, 20, 247, 383), new(493, 79, 295, 321), new(923, 91, 228, 312),
            new(100, 464, 246, 349), new(445, 450, 357, 365), new(899, 443, 264, 370),
            new(95, 889, 257, 323), new(435, 962, 355, 239), new(886, 848, 320, 376)
        ],
        [PepeSheet.Mood] =
        [
            new(122, 22, 208, 375), new(521, 20, 212, 376), new(939, 26, 211, 370),
            new(109, 444, 244, 370), new(519, 442, 218, 373), new(932, 444, 215, 371),
            new(79, 854, 301, 379), new(512, 863, 222, 370), new(929, 857, 218, 375)
        ],
        [PepeSheet.Touch] =
        [
            new(119, 29, 208, 374), new(482, 44, 278, 360), new(928, 34, 231, 367),
            new(73, 438, 251, 366), new(445, 437, 313, 372), new(914, 440, 233, 369),
            new(50, 853, 283, 377), new(420, 875, 346, 348), new(798, 866, 420, 361)
        ],
        [PepeSheet.Play] =
        [
            new(114, 26, 219, 366), new(516, 25, 223, 366), new(925, 26, 227, 365),
            new(111, 446, 223, 358), new(460, 444, 327, 363), new(857, 441, 381, 366),
            new(79, 864, 261, 364), new(487, 864, 252, 365), new(919, 863, 238, 366)
        ]
    };

    public static bool IsActiveFor(PetEntity pet) => PepePoseResolver.UsesDetailedSheet(pet);

    public static BitmapSource? GetFrame(PepePoseSpec pose) =>
        GetFrame(pose.Sheet, pose.Frame, pose.FlipHorizontal);

    public static BitmapSource? GetFrame(PepeSheet sheet, int frame1To9, bool flipHorizontal)
    {
        int clampedFrame = Math.Clamp(frame1To9, 1, 9);
        var key = (sheet, clampedFrame, flipHorizontal);
        if (FrameCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var sheetImg = LoadSheet(sheet);
        if (sheetImg is null)
        {
            FrameCache[key] = null;
            return null;
        }

        var rect = FrameRects[sheet][clampedFrame - 1];
        if (rect.X + rect.Width > sheetImg.PixelWidth || rect.Y + rect.Height > sheetImg.PixelHeight)
        {
            FrameCache[key] = null;
            return null;
        }

        var cropped = new CroppedBitmap(sheetImg, rect);
        cropped.Freeze();

        var scale = SheetScale[sheet];
        var virtualW = rect.Width * scale;
        var virtualH = rect.Height * scale;
        var fit = Math.Min(1.0, Math.Min((VirtualSize - 4.0) / virtualW, (VirtualSize - 6.0) / virtualH));
        virtualW *= fit;
        virtualH *= fit;

        double virtualX;
        double virtualY;
        if (sheet == PepeSheet.Splat)
        {
            // Register the palm, not the impact marks or stars. Frames 2–6 keep
            // the same hand height while the legs fold and drop beneath the hips.
            virtualX = clampedFrame == 1 ? -16 : 0;
            virtualY = clampedFrame switch
            {
                1 => 60,
                2 => 10,
                3 => 70,
                4 => 62,
                5 => 13,
                6 => 57,
                7 => 12,
                8 => 18,
                _ => 34
            };
        }
        else if (sheet == PepeSheet.Wall)
        {
            // Hands/feet face LEFT in wall.png -> hug left edge so hands grip window border tightly
            virtualX = 6.0;
            virtualY = (VirtualSize - virtualH) * 0.5;
        }
        else if (sheet == PepeSheet.Touch && clampedFrame is 4 or 5 or 6)
        {
            // Dragged limp/wriggle/sulk -> hang near upper-center beneath cursor
            virtualX = (VirtualSize - virtualW) * 0.5;
            virtualY = 18.0;
        }
        else if (sheet == PepeSheet.Climb && clampedFrame is 4 or 5 or 6 or 9)
        {
            // Hanging / chin-up / hooking knee / free fall -> centered vertically
            virtualX = (VirtualSize - virtualW) * 0.5;
            virtualY = (VirtualSize - virtualH) * 0.5;
        }
        else
        {
            // Grounded standing/walking/sitting/lying/jumping/playing -> feet anchored on consistent baseline
            virtualX = (VirtualSize - virtualW) * 0.5;
            virtualY = Math.Max(2.0, VirtualBaselineY - virtualH);
        }

        var destRect = new Rect(
            virtualX * ToOutputScale,
            virtualY * ToOutputScale,
            virtualW * ToOutputScale,
            virtualH * ToOutputScale);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            if (flipHorizontal)
            {
                dc.PushTransform(new ScaleTransform(-1.0, 1.0, OutputSize / 2.0, OutputSize / 2.0));
            }
            dc.DrawImage(cropped, destRect);
            if (flipHorizontal)
            {
                dc.Pop();
            }
        }

        var rtb = new RenderTargetBitmap(OutputSize, OutputSize, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();

        FrameCache[key] = rtb;
        return rtb;
    }

    public static BitmapSource? GetInteractFrame(string frameName, bool flipHorizontal)
    {
        if (string.IsNullOrWhiteSpace(frameName)) return null;
        var key = (frameName, flipHorizontal);
        if (InteractCache.TryGetValue(key, out var cached)) return cached;

        BitmapSource? baseImg = null;
        if (!flipHorizontal || !InteractCache.TryGetValue((frameName, false), out baseImg))
        {
            try
            {
                var uri = new Uri($"pack://application:,,,/Assets/Sprites/pepe/interact/{frameName}.png", UriKind.Absolute);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = uri;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                baseImg = bmp;
            }
            catch
            {
                baseImg = null;
            }
            InteractCache[(frameName, false)] = baseImg;
        }

        if (baseImg is null || !flipHorizontal)
        {
            InteractCache[key] = baseImg;
            return baseImg;
        }

        var flipped = new TransformedBitmap(baseImg, new ScaleTransform(-1.0, 1.0));
        flipped.Freeze();
        InteractCache[key] = flipped;
        return flipped;
    }

    private static BitmapSource? LoadSheet(PepeSheet sheet)
    {
        if (SheetCache.TryGetValue(sheet, out var cached))
        {
            return cached;
        }

        try
        {
            var name = SheetNames[sheet];
            var uri = new Uri($"pack://application:,,,/Assets/Sprites/pepe/motion/{name}.png", UriKind.Absolute);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = uri;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            SheetCache[sheet] = bmp;
            return bmp;
        }
        catch
        {
            SheetCache[sheet] = null;
            return null;
        }
    }
}
