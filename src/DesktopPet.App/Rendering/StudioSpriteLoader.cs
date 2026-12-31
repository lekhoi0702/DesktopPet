using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;

namespace DesktopPet.App.Rendering;

/// <summary>
/// Loads embedded studio-illustrated 2D cartoon transparent PNG sprites (CR-014)
/// with frozen high-DPI BitmapSource caching, horizontal flip support, atomic outfit
/// validation/fallback, and graceful fallback to VectorDrawingFactory.
/// </summary>
public static class StudioSpriteLoader
{
    private static readonly Dictionary<string, BitmapSource?> BaseCache = [];
    private static readonly Dictionary<string, BitmapSource?> FlippedCache = [];
    private static readonly HashSet<(string OutfitId, GrowthStage Stage, PetSpecies Species)> FullPoseOutfits = [];
    private static readonly HashSet<(string OutfitId, GrowthStage Stage, PetSpecies Species)> SharedIdleOutfits = [];
    private static readonly HashSet<(string OutfitId, GrowthStage Stage, PetSpecies Species)> DisabledOutfits = [];
    private static readonly HashSet<string> LoggedOutfitErrors = [];

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static bool EnsureOutfitAvailable(string? outfitId, PetSpecies species, GrowthStage stage)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (!OutfitCatalog.IsSupported(normalized, species, stage))
        {
            return false;
        }

        var key = (normalized, stage, species);
        if (FullPoseOutfits.Contains(key) || SharedIdleOutfits.Contains(key))
        {
            return true;
        }

        if (DisabledOutfits.Contains(key))
        {
            return false;
        }

        var requiredPaths = OutfitSpritePathResolver.GetRequiredPosePaths(normalized, species, stage);
        bool allStagePosesLoaded = requiredPaths.Count > 0;
        if (allStagePosesLoaded)
        {
            foreach (var path in requiredPaths)
            {
                if (LoadBase(path) is null)
                {
                    allStagePosesLoaded = false;
                    break;
                }
            }
        }

        if (allStagePosesLoaded)
        {
            FullPoseOutfits.Add(key);
            return true;
        }

        var sharedPath = OutfitSpritePathResolver.ResolveSharedIdlePath(normalized, species);
        if (sharedPath is not null && LoadBase(sharedPath) is not null)
        {
            SharedIdleOutfits.Add(key);
            return true;
        }

        DisabledOutfits.Add(key);
        var logKey = $"{normalized}|{stage}|{species}";
        if (LoggedOutfitErrors.Add(logKey))
        {
            Trace.WriteLine($"[Wardrobe] Disabled outfit '{normalized}' for {species}/{stage}: neither stage pose sheet nor shared sprite '{sharedPath}' could be loaded.");
        }
        return false;
    }

    public static bool HasFullStagePoses(string? outfitId, PetSpecies species, GrowthStage stage)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (!EnsureOutfitAvailable(normalized, species, stage))
        {
            return false;
        }

        return FullPoseOutfits.Contains((normalized, stage, species));
    }

    private static ImageSource? LoadOutfitPoseOrShared(
        string? outfitId,
        PetSpecies species,
        GrowthStage stage,
        string? stagePosePath,
        bool facingRight)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (!EnsureOutfitAvailable(normalized, species, stage))
        {
            return null;
        }

        var key = (normalized, stage, species);
        if (FullPoseOutfits.Contains(key) && stagePosePath is not null &&
            Load(stagePosePath, flipHorizontal: facingRight) is { } fullPose)
        {
            return fullPose;
        }

        var sharedPath = OutfitSpritePathResolver.ResolveSharedIdlePath(normalized, species);
        return sharedPath is null ? null : Load(sharedPath, flipHorizontal: facingRight);
    }

    private static string? ResolveActiveOutfitId(string? outfitId, PetSpecies species, GrowthStage stage)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (EnsureOutfitAvailable(normalized, species, stage))
        {
            return normalized;
        }

        if (!OutfitCatalog.IsDefault(normalized) &&
            EnsureOutfitAvailable(OutfitCatalog.DefaultOutfitId, species, stage))
        {
            return OutfitCatalog.DefaultOutfitId;
        }

        return null;
    }

    public static bool UsesOutfitSprite(string? outfitId, PetSpecies species, GrowthStage stage) =>
        ResolveActiveOutfitId(outfitId, species, stage) is not null;

    public static bool IsOutfitAvailableForRuntime(string? outfitId, PetSpecies species, GrowthStage stage) =>
        EnsureOutfitAvailable(outfitId, species, stage);

    public static ImageSource GetPetSprite(
        PetSpecies species,
        GrowthStage stage,
        bool isAlive,
        PetAnimationState state,
        bool facingRight,
        double hopOffsetY,
        int animationFrameIndex,
        string? outfitId = null)
    {
        if (!isAlive || state == PetAnimationState.Dead)
        {
            return Load("props/tombstone.png", flipHorizontal: false)
                ?? VectorDrawingFactory.GetPetImage(species, stage, PetAnimationState.Dead, 0, false);
        }

        if (ResolveActiveOutfitId(outfitId, species, stage) is { } activeOutfitId)
        {
            var outfitPath = OutfitSpritePathResolver.ResolveStatePath(
                activeOutfitId, species, stage, isAlive, state, hopOffsetY, animationFrameIndex);
            if (LoadOutfitPoseOrShared(activeOutfitId, species, stage, outfitPath, facingRight) is { } outfitSprite)
            {
                return outfitSprite;
            }
        }

        if (AgeIllustration.HasDrawing(stage))
        {
            var agePath = LifecycleSpritePathResolver.ResolveStatePath(
                species, stage, isAlive, state, hopOffsetY, animationFrameIndex);
            var ageSprite = Load(agePath, flipHorizontal: facingRight);
            if (ageSprite is not null)
            {
                return ageSprite;
            }
        }

        var folder = LifecycleSpritePathResolver.GetSpeciesFolder(species);
        var pose = ResolvePoseName(state, hopOffsetY, animationFrameIndex);
        if (PetCareService.UsesAdultSprites(stage))
        {
            var adult = LoadAdultPart(species, pose, facingRight);
            if (adult != null) return adult;
        }

        // Studio sprite sheets are drawn facing 3/4 left by default; flip horizontally when facing right.
        var sprite = Load($"{folder}/{pose}.png", flipHorizontal: facingRight);
        if (sprite is not null)
        {
            return sprite;
        }

        return VectorDrawingFactory.GetPetImage(species, stage, state, animationFrameIndex, !facingRight);
    }

    // Decode one pose per idle dispatch, ahead of the first walk/ride/flight transition.
    private static readonly Queue<string> WarmQueue = new();
    private static readonly HashSet<(PetSpecies, GrowthStage, string)> Scheduled = [];

    internal static void PrepareStage(PetSpecies species, GrowthStage stage, string? outfitId = null)
    {
        var activeOutfit = ResolveActiveOutfitId(outfitId, species, stage) ?? OutfitCatalog.DefaultOutfitId;

        if (!Scheduled.Add((species, stage, activeOutfit))) return;
        bool start = WarmQueue.Count == 0;
        IEnumerable<string> paths;
        if (EnsureOutfitAvailable(activeOutfit, species, stage))
        {
            if (HasFullStagePoses(activeOutfit, species, stage))
            {
                paths = OutfitSpritePathResolver.GetRequiredPosePaths(activeOutfit, species, stage);
            }
            else if (OutfitSpritePathResolver.ResolveSharedIdlePath(activeOutfit, species) is { } shared)
            {
                paths = [shared];
            }
            else
            {
                paths = [];
            }
        }
        else
        {
            paths = LifecycleSpritePathResolver.GetWarmupPaths(species, stage);
        }

        foreach (var path in paths)
        {
            WarmQueue.Enqueue(path);
        }
        if (start && WarmQueue.Count > 0) ScheduleNext();
    }

    private static void ScheduleNext()
    {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeAsync(() =>
        {
            if (WarmQueue.Count == 0) return;
            var path = WarmQueue.Dequeue();
            Load(path, flipHorizontal: true);
            if (WarmQueue.Count > 0) ScheduleNext();
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    internal static ImageSource? OutfitWalkStep(
        string? outfitId,
        PetSpecies species,
        GrowthStage stage,
        bool secondStep,
        bool facingRight)
    {
        if (ResolveActiveOutfitId(outfitId, species, stage) is not { } activeOutfitId)
        {
            return null;
        }

        var path = OutfitSpritePathResolver.ResolveWalkPath(activeOutfitId, species, stage, secondStep);
        return LoadOutfitPoseOrShared(activeOutfitId, species, stage, path, facingRight);
    }

    internal static ImageSource? AgeWalkStep(PetSpecies species, GrowthStage stage, bool secondStep, bool facingRight)
    {
        var path = LifecycleSpritePathResolver.ResolveAgeWalkPath(species, stage, secondStep);
        return path is null ? null : Load(path, flipHorizontal: facingRight);
    }

    internal static ImageSource? PlayPose(
        PetSpecies species,
        GrowthStage stage,
        int pose,
        bool facingRight,
        string? outfitId = null)
    {
        if (ResolveActiveOutfitId(outfitId, species, stage) is { } activeOutfitId)
        {
            var outfitPath = OutfitSpritePathResolver.ResolveRidePosePath(activeOutfitId, species, stage, pose);
            if (LoadOutfitPoseOrShared(activeOutfitId, species, stage, outfitPath, facingRight) is { } dressed)
            {
                return dressed;
            }
        }

        var path = LifecycleSpritePathResolver.ResolveRidePosePath(species, stage, pose);
        if (path is not null && Load(path, flipHorizontal: facingRight) is { } sprite)
        {
            return sprite;
        }

        // Graceful fallback only if a stage asset is absent
        var group = PetCareService.UsesAdultSprites(stage) ? "adult" : "young";
        return Load($"play/{group}{LifecycleSpritePathResolver.GetSpeciesFolder(species)}{pose}.png", facingRight);
    }

    internal static ImageSource? PlayArt(string name) => Load($"play/{name}.png", false);

    internal static ImageSource? YoungStep(PetSpecies species, int frame, bool facingRight) =>
        Load($"play/{LifecycleSpritePathResolver.GetSpeciesFolder(species)}{frame}.png", facingRight);

    internal static ImageSource? LoadAdultPart(PetSpecies species, string part, bool facingRight) =>
        Load($"adult/{LifecycleSpritePathResolver.GetSpeciesFolder(species)}/{part}.png", facingRight);

    internal static ImageSource? GetFlyingSprite(
        PetSpecies species,
        GrowthStage stage,
        int flapFrame,
        bool facingRight,
        string? outfitId = null)
    {
        if (ResolveActiveOutfitId(outfitId, species, stage) is { } activeOutfitId)
        {
            var outfitPath = OutfitSpritePathResolver.ResolveFlyingPath(activeOutfitId, species, stage, flapFrame);
            if (LoadOutfitPoseOrShared(activeOutfitId, species, stage, outfitPath, facingRight) is { } dressed)
            {
                return dressed;
            }
        }

        var path = LifecycleSpritePathResolver.ResolveFlyingPath(species, stage, flapFrame);
        return path is null ? null : Load(path, flipHorizontal: facingRight);
    }

    public static ImageSource GetOutfitPreviewSprite(
        string? outfitId,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState previewState,
        bool facingRight,
        int frameIndex,
        bool isFlyingPreview = false)
    {
        if (isFlyingPreview &&
            DesktopWorldEngine.CanFly(species) &&
            stage is not (GrowthStage.Egg or GrowthStage.Newborn))
        {
            var fly = GetFlyingSprite(species, stage, frameIndex, facingRight, outfitId);
            if (fly is not null)
            {
                return fly;
            }
        }

        if (previewState == PetAnimationState.Walk)
        {
            bool secondStep = (frameIndex & 1) == 1;
            if (OutfitWalkStep(outfitId, species, stage, secondStep, facingRight) is { } outfitStep)
            {
                return outfitStep;
            }

            if (OutfitCatalog.IsDefault(outfitId) && AgeIllustration.HasDrawing(stage) &&
                AgeWalkStep(species, stage, secondStep, facingRight) is { } ageStep)
            {
                return ageStep;
            }
        }

        return GetPetSprite(species, stage, isAlive: true, previewState, facingRight, 0.0, frameIndex, outfitId);
    }

    public static ImageSource GetPetMenuPreview(PetSpecies species)
    {
        var defaultShared = OutfitSpritePathResolver.ResolveSharedIdlePath(OutfitCatalog.DefaultOutfitId, species);
        if (defaultShared is not null && Load(defaultShared, flipHorizontal: false) is { } defaultSprite)
        {
            return defaultSprite;
        }

        var folder = GetSpeciesFolder(species);
        return Load($"{folder}/idle.png", flipHorizontal: false)
            ?? VectorDrawingFactory.GetPetImage(species, GrowthStage.Baby, PetAnimationState.Idle, 0, false);
    }

    public static ImageSource GetHouseSprite(bool isOccupied)
    {
        var path = isOccupied ? "props/house_occupied.png" : "props/house_empty.png";
        return Load(path, flipHorizontal: false)
            ?? VectorDrawingFactory.GetHouseImage(isOccupied, 0);
    }

    public static ImageSource GetFoodTraySprite(bool hasFood)
    {
        var path = hasFood ? "props/tray_filled.png" : "props/tray_empty.png";
        return Load(path, flipHorizontal: false)
            ?? VectorDrawingFactory.GetFoodTrayImage(hasFood ? FoodType.Kibble : null, hasFood ? 1 : 0, 0);
    }

    public static ImageSource GetBallSprite()
    {
        return Load("props/ball.png", flipHorizontal: false)
            ?? VectorDrawingFactory.GetBallImage();
    }

    public static ImageSource? GetInteractPropSprite(InteractPropKind kind) => kind switch
    {
        InteractPropKind.Ball => Load("interact_props/ball.png", flipHorizontal: false),
        InteractPropKind.CookieWhole => Load("interact_props/cookie_whole.png", flipHorizontal: false),
        InteractPropKind.CookieHalfBig => Load("interact_props/cookie_half_big.png", flipHorizontal: false),
        InteractPropKind.CookieHalfSmall => Load("interact_props/cookie_half_small.png", flipHorizontal: false),
        InteractPropKind.Hanky => Load("interact_props/hanky.png", flipHorizontal: false),
        _ => null
    };

    public static ImageSource GetBallLauncherSprite(bool isFiring, bool facingRight)
    {
        var path = isFiring ? "props/ball_launcher_fire.png" : "props/ball_launcher_idle.png";
        return Load(path, flipHorizontal: facingRight)
            ?? VectorDrawingFactory.GetBallImage();
    }

    public static ImageSource GetBathTubSprite(bool isActive)
    {
        var path = isActive ? "props/bath_active.png" : "props/bath_idle.png";
        return Load(path, flipHorizontal: false)
            ?? VectorDrawingFactory.GetFoodTrayImage(null, 0, 0);
    }

    public static ImageSource GetSleepBedSprite(bool isCozy)
    {
        var path = isCozy ? "props/bed_cozy.png" : "props/bed_empty.png";
        return Load(path, flipHorizontal: false)
            ?? VectorDrawingFactory.GetHouseImage(isCozy, 0);
    }

    public static ImageSource? GetSeasonCornerSprite(SeasonThemeMode season, bool isRight, string layer = "")
    {
        var key = DesktopPet.Core.Services.SeasonResolver.GetSeasonKey(season);
        var side = isRight ? "right" : "left";
        return Load($"seasons/bough_{key}_{side}{layer}.png", flipHorizontal: false);
    }

    internal static ImageSource? GetSeasonParticle(SeasonThemeMode season, int variant)
    {
        var key = DesktopPet.Core.Services.SeasonResolver.GetSeasonKey(season);
        return Load($"seasons/{key}_fall_{variant}.png", false);
    }

    public static ImageSource? GetSeasonGroundSprite(SeasonThemeMode season)
    {
        var key = DesktopPet.Core.Services.SeasonResolver.GetSeasonKey(season);
        return Load($"seasons/{key}_meadow.png", flipHorizontal: false);
    }

    public static Icon CreateTrayIcon()
    {
        try
        {
            var defaultCat = OutfitSpritePathResolver.ResolveSharedIdlePath(OutfitCatalog.DefaultOutfitId, PetSpecies.Cat);
            var source = (defaultCat is not null ? Load(defaultCat, flipHorizontal: false) : null)
                ?? Load("cat/idle.png", flipHorizontal: false);
            if (source is null)
            {
                return VectorDrawingFactory.CreateTrayIcon();
            }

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
        catch
        {
            return VectorDrawingFactory.CreateTrayIcon();
        }
    }

    private static string ResolvePoseName(PetAnimationState state, double hopOffsetY, int animationFrameIndex)
    {
        return state switch
        {
            PetAnimationState.Dragged => "dragged",
            PetAnimationState.Hurt => "hurt",
            PetAnimationState.Sick => "hurt",
            PetAnimationState.Sleep => "sleep",
            PetAnimationState.Happy => "happy",
            PetAnimationState.Eat => "happy",
            // Sync airborne bounding pose directly to the 60 FPS parabolic hop arc!
            PetAnimationState.Walk => hopOffsetY < -1.8 || (hopOffsetY >= -0.05 && animationFrameIndex % 2 == 1)
                ? "walk"
                : "idle",
            _ => "idle"
        };
    }

    private static string GetSpeciesFolder(PetSpecies species) =>
        LifecycleSpritePathResolver.GetSpeciesFolder(species);

    private static BitmapSource? Load(string relativePath, bool flipHorizontal)
    {
        if (!flipHorizontal)
        {
            return LoadBase(relativePath);
        }

        if (FlippedCache.TryGetValue(relativePath, out var cachedFlip))
        {
            return cachedFlip;
        }

        var baseImg = LoadBase(relativePath);
        if (baseImg is null)
        {
            FlippedCache[relativePath] = null;
            return null;
        }

        var flipped = new TransformedBitmap(baseImg, new ScaleTransform(-1.0, 1.0));
        flipped.Freeze();
        FlippedCache[relativePath] = flipped;
        return flipped;
    }

    private static BitmapSource? LoadBase(string relativePath)
    {
        if (BaseCache.TryGetValue(relativePath, out var cached))
        {
            return cached;
        }

        try
        {
            var uri = new Uri($"pack://application:,,,/Assets/Sprites/{relativePath}", UriKind.Absolute);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = uri;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            BaseCache[relativePath] = bmp;
            return bmp;
        }
        catch
        {
            BaseCache[relativePath] = null;
            return null;
        }
    }
}














