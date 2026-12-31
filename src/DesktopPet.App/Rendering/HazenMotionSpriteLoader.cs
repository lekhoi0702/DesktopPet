using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;

namespace DesktopPet.App.Rendering;

/// <summary>
/// Loads and caches all 90 Hazen V3 256×256 frames (10 groups × 9 frames) plus the 12-frame
/// 256×256 walk cycle (walk/00.png..11.png) and 27 legacy pose fallback PNGs, with frozen
/// BitmapSources, exact flush-wall contact alignment for Wall/Splat frames, and full-frame horizontal flip.
/// </summary>
public static class HazenMotionSpriteLoader
{
    private const int OutputSize = 256;

    private static readonly Dictionary<(HazenSheet Sheet, int Frame, bool Flip), BitmapSource?> SheetFrameCache = [];
    private static readonly Dictionary<(HazenSheet Sheet, int Frame), BitmapSource?> BaseSheetFrameCache = [];
    private static readonly Dictionary<HazenPose, BitmapSource?> BaseCache = [];
    private static readonly Dictionary<HazenPose, BitmapSource?> FlippedCache = [];
    private static readonly Dictionary<int, BitmapSource?> BaseWalkCache = [];
    private static readonly Dictionary<int, BitmapSource?> FlippedWalkCache = [];
    private static readonly Dictionary<(string Name, bool Flip), BitmapSource?> InteractCache = [];

    private static readonly IReadOnlyDictionary<HazenSheet, string> SheetNames = new Dictionary<HazenSheet, string>
    {
        [HazenSheet.Walk] = "walk",
        [HazenSheet.Wall] = "wall",
        [HazenSheet.Climb] = "climb",
        [HazenSheet.Jump] = "jump",
        [HazenSheet.Fall] = "fall",
        [HazenSheet.Rest] = "rest",
        [HazenSheet.Mood] = "mood",
        [HazenSheet.Touch] = "touch",
        [HazenSheet.Play] = "play",
        [HazenSheet.Splat] = "splat"
    };

    // Shift left-facing wall-grip hands/feet & splat faces flush to the left border (x ≈ 3..4 px)
    // so flipping horizontally aligns tightly against both left and right walls/windows with zero gap.
    private static readonly double[] WallContactShiftX =
    [
        -17.0, -9.0, -17.0, -15.0, 0.0, 0.0, -14.0, -18.0, -4.0
    ];

    private static readonly double[] SplatContactShiftX =
    [
        -12.0, -43.0, -47.0, -44.0, -52.0, -51.0, -51.0, -16.0, 0.0
    ];

    private static readonly IReadOnlyDictionary<HazenPose, string> PoseFileNames = new Dictionary<HazenPose, string>
    {
        [HazenPose.Front] = "front",
        [HazenPose.ThreeQuarter] = "three_quarter",
        [HazenPose.Side] = "side",
        [HazenPose.Back] = "back",
        [HazenPose.Smirk] = "smirk",
        [HazenPose.Cry] = "cry",
        [HazenPose.Pout] = "pout",
        [HazenPose.Drool] = "drool",
        [HazenPose.Laugh] = "laugh",
        [HazenPose.Angry] = "angry",
        [HazenPose.Shock] = "shock",
        [HazenPose.ExhaustedSit] = "exhausted_sit",
        [HazenPose.WalkA] = "walk_a",
        [HazenPose.WalkB] = "walk_b",
        [HazenPose.Run] = "run",
        [HazenPose.Dragged] = "dragged",
        [HazenPose.FallAir] = "fall_air",
        [HazenPose.SplatWall] = "splat_wall",
        [HazenPose.FallFlat] = "fall_flat",
        [HazenPose.SitLedge] = "sit_ledge",
        [HazenPose.Sleep] = "sleep",
        [HazenPose.Eat] = "eat",
        [HazenPose.ClimbA] = "climb_a",
        [HazenPose.ClimbB] = "climb_b",
        [HazenPose.JumpUp] = "jump_up",
        [HazenPose.Wave] = "wave",
        [HazenPose.PetBliss] = "pet_bliss"
    };

    public static bool IsActiveFor(PetEntity pet) => HazenPoseResolver.UsesDetailedSheet(pet);

    public static BitmapSource? GetFrame(HazenPoseSpec pose)
    {
        if (pose.WalkFrame is int walkFrame)
        {
            var walkImg = GetWalkFrame(walkFrame, pose.FlipHorizontal);
            if (walkImg is not null)
            {
                return walkImg;
            }
        }

        var v3Frame = GetSheetFrame(pose.Sheet, pose.Frame, pose.FlipHorizontal);
        if (v3Frame is not null)
        {
            return v3Frame;
        }

        return GetFrame(pose.Pose, pose.FlipHorizontal);
    }

    public static BitmapSource? GetSheetFrame(HazenSheet sheet, int frame1To9, bool flipHorizontal)
    {
        int clamped = Math.Clamp(frame1To9, 1, 9);
        var key = (sheet, clamped, flipHorizontal);
        if (SheetFrameCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var baseImg = LoadSheetBase(sheet, clamped);
        if (baseImg is null)
        {
            SheetFrameCache[key] = null;
            return null;
        }

        double offsetX = sheet switch
        {
            HazenSheet.Wall => WallContactShiftX[clamped - 1],
            HazenSheet.Splat => SplatContactShiftX[clamped - 1],
            _ => 0.0
        };

        BitmapSource result;
        if (Math.Abs(offsetX) < 0.01)
        {
            if (!flipHorizontal)
            {
                result = baseImg;
            }
            else
            {
                var flipped = new TransformedBitmap(baseImg, new ScaleTransform(-1.0, 1.0));
                flipped.Freeze();
                result = flipped;
            }
        }
        else
        {
            var visual = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
            using (var dc = visual.RenderOpen())
            {
                if (flipHorizontal)
                {
                    dc.PushTransform(new ScaleTransform(-1.0, 1.0, OutputSize / 2.0, OutputSize / 2.0));
                }
                dc.DrawImage(baseImg, new Rect(offsetX, 0.0, OutputSize, OutputSize));
                if (flipHorizontal)
                {
                    dc.Pop();
                }
            }

            var rtb = new RenderTargetBitmap(OutputSize, OutputSize, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);
            rtb.Freeze();
            result = rtb;
        }

        SheetFrameCache[key] = result;
        return result;
    }

    public static BitmapSource? GetWalkFrame(int frameIndex0To11, bool flipHorizontal)
    {
        int clamped = ((frameIndex0To11 % HazenPoseResolver.WalkFrameCount) + HazenPoseResolver.WalkFrameCount)
                      % HazenPoseResolver.WalkFrameCount;
        if (!flipHorizontal)
        {
            return LoadWalkBase(clamped);
        }

        if (FlippedWalkCache.TryGetValue(clamped, out var cachedFlip))
        {
            return cachedFlip;
        }

        var baseImg = LoadWalkBase(clamped);
        if (baseImg is null)
        {
            FlippedWalkCache[clamped] = null;
            return null;
        }

        // Flip the entire 256×256 frame horizontally so anchor (128, 250) and margins remain exact.
        var flipped = new TransformedBitmap(baseImg, new ScaleTransform(-1.0, 1.0));
        flipped.Freeze();
        FlippedWalkCache[clamped] = flipped;
        return flipped;
    }

    public static BitmapSource? GetFrame(HazenPose pose, bool flipHorizontal)
    {
        if (!flipHorizontal)
        {
            return LoadBase(pose);
        }

        if (FlippedCache.TryGetValue(pose, out var cachedFlip))
        {
            return cachedFlip;
        }

        var baseImg = LoadBase(pose);
        if (baseImg is null)
        {
            FlippedCache[pose] = null;
            return null;
        }

        var flipped = new TransformedBitmap(baseImg, new ScaleTransform(-1.0, 1.0));
        flipped.Freeze();
        FlippedCache[pose] = flipped;
        return flipped;
    }

    public static BitmapSource? GetInteractFrame(string frameName, bool flipHorizontal)
    {
        if (string.IsNullOrWhiteSpace(frameName)) return null;
        var key = (frameName, flipHorizontal);
        if (InteractCache.TryGetValue(key, out var cached)) return cached;

        var baseImg = InteractCache.TryGetValue((frameName, false), out var cachedBase)
            ? cachedBase
            : LoadPackPng($"pack://application:,,,/Assets/Sprites/hazen/interact/{frameName}.png");
        InteractCache[(frameName, false)] = baseImg;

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

    private static BitmapSource? LoadSheetBase(HazenSheet sheet, int frame1To9)
    {
        var key = (sheet, frame1To9);
        if (BaseSheetFrameCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var group = SheetNames[sheet];
        var bmp = LoadPackPng($"pack://application:,,,/Assets/Sprites/hazen/frames/{group}/{frame1To9:00}.png");
        BaseSheetFrameCache[key] = bmp;
        return bmp;
    }

    private static BitmapSource? LoadWalkBase(int frameIndex0To11)
    {
        if (BaseWalkCache.TryGetValue(frameIndex0To11, out var cached))
        {
            return cached;
        }

        var bmp = LoadPackPng($"pack://application:,,,/Assets/Sprites/hazen/walk/{frameIndex0To11:00}.png");
        BaseWalkCache[frameIndex0To11] = bmp;
        return bmp;
    }

    private static BitmapSource? LoadBase(HazenPose pose)
    {
        if (BaseCache.TryGetValue(pose, out var cached))
        {
            return cached;
        }

        var fileName = PoseFileNames[pose];
        var bmp = LoadPackPng($"pack://application:,,,/Assets/Sprites/hazen/poses/{fileName}.png");
        BaseCache[pose] = bmp;
        return bmp;
    }

    private static BitmapSource? LoadPackPng(string packUri)
    {
        try
        {
            var uri = new Uri(packUri, UriKind.Absolute);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = uri;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
