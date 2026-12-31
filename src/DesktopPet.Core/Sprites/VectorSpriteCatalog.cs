using System.Collections.Concurrent;
using DesktopPet.Core.Models;

namespace DesktopPet.Core.Sprites;

public sealed record VectorFill(
    uint PrimaryArgb,
    uint? GradientEndArgb = null,
    double GradientAngleDegrees = 90.0,
    bool IsRadial = false);

public sealed record VectorStroke(
    uint ColorArgb,
    double Thickness = 2.6);

public abstract record VectorShape(
    VectorFill? Fill,
    VectorStroke? Stroke,
    double Opacity = 1.0,
    double RotationDegrees = 0.0,
    double PivotX = 50.0,
    double PivotY = 50.0);

public sealed record VectorEllipseShape(
    double CenterX,
    double CenterY,
    double RadiusX,
    double RadiusY,
    VectorFill? Fill,
    VectorStroke? Stroke = null,
    double Opacity = 1.0,
    double RotationDegrees = 0.0,
    double PivotX = 50.0,
    double PivotY = 50.0)
    : VectorShape(Fill, Stroke, Opacity, RotationDegrees, PivotX, PivotY);

public sealed record VectorRoundedRectShape(
    double X,
    double Y,
    double Width,
    double Height,
    double CornerRadius,
    VectorFill? Fill,
    VectorStroke? Stroke = null,
    double Opacity = 1.0,
    double RotationDegrees = 0.0,
    double PivotX = 50.0,
    double PivotY = 50.0)
    : VectorShape(Fill, Stroke, Opacity, RotationDegrees, PivotX, PivotY);

public sealed record VectorPathShape(
    string PathData,
    VectorFill? Fill,
    VectorStroke? Stroke = null,
    double Opacity = 1.0,
    double RotationDegrees = 0.0,
    double PivotX = 50.0,
    double PivotY = 50.0)
    : VectorShape(Fill, Stroke, Opacity, RotationDegrees, PivotX, PivotY);

public sealed record VectorSprite(
    double ViewBoxWidth,
    double ViewBoxHeight,
    IReadOnlyList<VectorShape> Shapes,
    double OffsetX = 0.0,
    double OffsetY = 0.0,
    double ScaleX = 1.0,
    double ScaleY = 1.0,
    double TiltDegrees = 0.0);

public static class VectorSpriteCatalog
{
    private const double ViewBox = 116.0;
    private const int SmoothFrameCount = 6;

    private sealed record MochiPalette(
        uint Outline,
        uint BodyTop,
        uint BodyBottom,
        uint RimShadow,
        uint BellyCream,
        uint Accent1,
        uint Accent2,
        uint BlushCore,
        uint BlushHatch,
        uint EyeDark,
        uint EyeWarmGlow,
        uint NoseColor,
        uint CharmPrimary,
        uint CharmGold);

    private static readonly Dictionary<PetSpecies, MochiPalette> Palettes = new()
    {
        // 1. Marshmallow White Mochi Cat (Reference image #1)
        [PetSpecies.Cat] = new MochiPalette(
            Outline: 0xFF69474A,
            BodyTop: 0xFFFFFFFF,
            BodyBottom: 0xFFFFF5F2,
            RimShadow: 0xFFF2D8D2,
            BellyCream: 0xFFFFFFFF,
            Accent1: 0xFFFFCED8,
            Accent2: 0xFFF4A5B6,
            BlushCore: 0xFFFF9EB3,
            BlushHatch: 0xFFE67C94,
            EyeDark: 0xFF472F33,
            EyeWarmGlow: 0xFF7D5258,
            NoseColor: 0xFFF28E9E,
            CharmPrimary: 0xFFFF8C9A,
            CharmGold: 0xFFFFDC7A),

        // 2. Honey Milk-Tea Mochi Shiba Dog
        [PetSpecies.Dog] = new MochiPalette(
            Outline: 0xFF694A3D,
            BodyTop: 0xFFFFF3DF,
            BodyBottom: 0xFFFAD7A8,
            RimShadow: 0xFFE6B785,
            BellyCream: 0xFFFFFBF4,
            Accent1: 0xFFE5B17E,
            Accent2: 0xFFCE925C,
            BlushCore: 0xFFFF9CA8,
            BlushHatch: 0xFFE67D8C,
            EyeDark: 0xFF473026,
            EyeWarmGlow: 0xFF7B5242,
            NoseColor: 0xFF664639,
            CharmPrimary: 0xFF7EC8F2,
            CharmGold: 0xFFFFDC7A),

        // 3. Pastel Milk-Aqua Mochi Slime
        [PetSpecies.Slime] = new MochiPalette(
            Outline: 0xFF456678,
            BodyTop: 0xFFECFCFF,
            BodyBottom: 0xFFB0EBFA,
            RimShadow: 0xFF7ECFE8,
            BellyCream: 0xFFF5FDFF,
            Accent1: 0xFF9DF0DF,
            Accent2: 0xFF6AD9C4,
            BlushCore: 0xFFFFA3B8,
            BlushHatch: 0xFFE68098,
            EyeDark: 0xFF2E4959,
            EyeWarmGlow: 0xFF4D7B94,
            NoseColor: 0xFF6BB5CC,
            CharmPrimary: 0xFFFFDC7A,
            CharmGold: 0xFFFF8599),

        // 4. Butter-Cream Pastel Mochi Bird (Chíp)
        [PetSpecies.Bird] = new MochiPalette(
            Outline: 0xFF694A48,
            BodyTop: 0xFFFFFDF0,
            BodyBottom: 0xFFFFE7A0,
            RimShadow: 0xFFEFBF76,
            BellyCream: 0xFFFFFFFF,
            Accent1: 0xFFFFDF8A,
            Accent2: 0xFFEBB660,
            BlushCore: 0xFFFF9EA8,
            BlushHatch: 0xFFE67B88,
            EyeDark: 0xFF472F33,
            EyeWarmGlow: 0xFF7B5056,
            NoseColor: 0xFFFFA45B,
            CharmPrimary: 0xFF8BE0F5,
            CharmGold: 0xFFFF8C9A),

        // 5. Creamy Marshmallow Bunny (Concept Sketch #1)
        [PetSpecies.Bunny] = new MochiPalette(
            Outline: 0xFF6B4B50,
            BodyTop: 0xFFFFFFFF,
            BodyBottom: 0xFFFFF7F4,
            RimShadow: 0xFFF0D9D5,
            BellyCream: 0xFFFFFFFF,
            Accent1: 0xFFFFD3DC,
            Accent2: 0xFFF6A9BA,
            BlushCore: 0xFFFF9EB3,
            BlushHatch: 0xFFE67C94,
            EyeDark: 0xFF472F33,
            EyeWarmGlow: 0xFF7D5258,
            NoseColor: 0xFFF392A3,
            CharmPrimary: 0xFF9DE0C5,
            CharmGold: 0xFFFFDC7A),

        // 6. Apricot-Peach Fluffy Fox (Concept Sketch #2)
        [PetSpecies.Fox] = new MochiPalette(
            Outline: 0xFF6A453B,
            BodyTop: 0xFFFFCCA0,
            BodyBottom: 0xFFF5A170,
            RimShadow: 0xFFDF8252,
            BellyCream: 0xFFFFFAF4,
            Accent1: 0xFF945E4C,
            Accent2: 0xFFFFE5D4,
            BlushCore: 0xFFFF9898,
            BlushHatch: 0xFFE37575,
            EyeDark: 0xFF472C26,
            EyeWarmGlow: 0xFF7A4B40,
            NoseColor: 0xFF5A3932,
            CharmPrimary: 0xFF74C69D,
            CharmGold: 0xFFFFDC7A),

        // 7. Pastel Mint-Sage Baby Dragon (Concept Sketch #3)
        [PetSpecies.Dragon] = new MochiPalette(
            Outline: 0xFF496455,
            BodyTop: 0xFFD2F2D9,
            BodyBottom: 0xFFA2DBA9,
            RimShadow: 0xFF7BBF8C,
            BellyCream: 0xFFF4FBE8,
            Accent1: 0xFFEBD9B7,
            Accent2: 0xFF83C694,
            BlushCore: 0xFFFFA5B4,
            BlushHatch: 0xFFE58295,
            EyeDark: 0xFF2D4538,
            EyeWarmGlow: 0xFF4F7862,
            NoseColor: 0xFF496455,
            CharmPrimary: 0xFFFFDC7A,
            CharmGold: 0xFFFF8C9A),

        // 8. Marshmallow & Cocoa-Charcoal Panda (Concept Sketch #4)
        [PetSpecies.Panda] = new MochiPalette(
            Outline: 0xFF544345,
            BodyTop: 0xFFFFFFFF,
            BodyBottom: 0xFFF8F4F3,
            RimShadow: 0xFFE3D9D8,
            BellyCream: 0xFFFFFFFF,
            Accent1: 0xFF5A484B,
            Accent2: 0xFF84C98A,
            BlushCore: 0xFFFFA3B5,
            BlushHatch: 0xFFE68096,
            EyeDark: 0xFF332628,
            EyeWarmGlow: 0xFF634D50,
            NoseColor: 0xFF4A3A3D,
            CharmPrimary: 0xFFFF8C9A,
            CharmGold: 0xFFFFDC7A),

        // 9. Warm Milk-Tea Zen Capybara with Yuzu (Concept Sketch #5)
        [PetSpecies.Capybara] = new MochiPalette(
            Outline: 0xFF664838,
            BodyTop: 0xFFECC6A0,
            BodyBottom: 0xFFD8A575,
            RimShadow: 0xFFBD8758,
            BellyCream: 0xFFF6DFC4,
            Accent1: 0xFFFFA23A,
            Accent2: 0xFF74B86E,
            BlushCore: 0xFFFF9B96,
            BlushHatch: 0xFFE07772,
            EyeDark: 0xFF543A2C,
            EyeWarmGlow: 0xFF7D5844,
            NoseColor: 0xFF7B5440,
            CharmPrimary: 0xFFFFA23A,
            CharmGold: 0xFFFFDC7A),

        // 10. Pastel Baby-Blue Mochi Penguin (Concept Sketch #6)
        [PetSpecies.Penguin] = new MochiPalette(
            Outline: 0xFF4B6478,
            BodyTop: 0xFFB8DDF7,
            BodyBottom: 0xFF8AC2EC,
            RimShadow: 0xFF6CA5D6,
            BellyCream: 0xFFFFFFFF,
            Accent1: 0xFFFFC25C,
            Accent2: 0xFFF09D38,
            BlushCore: 0xFFFFA6B8,
            BlushHatch: 0xFFE68298,
            EyeDark: 0xFF2F4252,
            EyeWarmGlow: 0xFF52728C,
            NoseColor: 0xFFFFB84D,
            CharmPrimary: 0xFFFF8C9A,
            CharmGold: 0xFFFFDC7A),

        // 11. Warm Cocoa Mochi Otter with Aqua Scallop Shell
        [PetSpecies.Otter] = new MochiPalette(
            Outline: 0xFF593E30,
            BodyTop: 0xFFC59B7E,
            BodyBottom: 0xFFA6785A,
            RimShadow: 0xFF8C6046,
            BellyCream: 0xFFF7E9DA,
            Accent1: 0xFF8FD9EE,
            Accent2: 0xFF5FAEC9,
            BlushCore: 0xFFFF9EA6,
            BlushHatch: 0xFFE27B85,
            EyeDark: 0xFF3E261B,
            EyeWarmGlow: 0xFF6D4938,
            NoseColor: 0xFF5C3E2F,
            CharmPrimary: 0xFF8FD9EE,
            CharmGold: 0xFFF8CE5C),

        // 12. Russet-Orange Fluffy Red Panda
        [PetSpecies.RedPanda] = new MochiPalette(
            Outline: 0xFF5C3424,
            BodyTop: 0xFFEA8B4E,
            BodyBottom: 0xFFD26732,
            RimShadow: 0xFFA94B22,
            BellyCream: 0xFFFFF5E8,
            Accent1: 0xFF6B3926,
            Accent2: 0xFFFFF5E8,
            BlushCore: 0xFFFF9A9A,
            BlushHatch: 0xFFE27878,
            EyeDark: 0xFF3D2218,
            EyeWarmGlow: 0xFF6E402E,
            NoseColor: 0xFF4F2D20,
            CharmPrimary: 0xFFD9534F,
            CharmGold: 0xFFFFDC7A),

        // 13. Pastel Mint-Green Leaf Frog
        [PetSpecies.Frog] = new MochiPalette(
            Outline: 0xFF476342,
            BodyTop: 0xFFB8E6A4,
            BodyBottom: 0xFF8FD17A,
            RimShadow: 0xFF70B35C,
            BellyCream: 0xFFF1FCE6,
            Accent1: 0xFF69B55A,
            Accent2: 0xFFFBD65D,
            BlushCore: 0xFFFFA3A8,
            BlushHatch: 0xFFE58086,
            EyeDark: 0xFF2D4228,
            EyeWarmGlow: 0xFF507549,
            NoseColor: 0xFF4C6E45,
            CharmPrimary: 0xFFFBD65D,
            CharmGold: 0xFFFFDC7A),

        // 14. Soft Baby-Pink Gill-Frill Axolotl
        [PetSpecies.Axolotl] = new MochiPalette(
            Outline: 0xFF704654,
            BodyTop: 0xFFFFE3ED,
            BodyBottom: 0xFFFFC4D8,
            RimShadow: 0xFFF29EBA,
            BellyCream: 0xFFFFF2F7,
            Accent1: 0xFFF282A6,
            Accent2: 0xFF9AE4E8,
            BlushCore: 0xFFFF92B2,
            BlushHatch: 0xFFE46F93,
            EyeDark: 0xFF4A2B36,
            EyeWarmGlow: 0xFF7A4C5D,
            NoseColor: 0xFFD97294,
            CharmPrimary: 0xFF9AE4E8,
            CharmGold: 0xFFFFE07D),

        // 15. Cozy Cream-and-Caramel Owlet
        [PetSpecies.Owl] = new MochiPalette(
            Outline: 0xFF5E4332,
            BodyTop: 0xFFE6C8A5,
            BodyBottom: 0xFFC99F76,
            RimShadow: 0xFFAD825B,
            BellyCream: 0xFFFCF3E6,
            Accent1: 0xFF9B6F4C,
            Accent2: 0xFFF2AD4B,
            BlushCore: 0xFFFFA39E,
            BlushHatch: 0xFFE2817B,
            EyeDark: 0xFF3E291C,
            EyeWarmGlow: 0xFF704E37,
            NoseColor: 0xFFF2AD4B,
            CharmPrimary: 0xFF8C3B4A,
            CharmGold: 0xFFD9A441),

        // 16. Sad Meme Frog (Pepe — Ếch Suy)
        [PetSpecies.Pepe] = new MochiPalette(
            Outline: 0xFF1F3B1B,
            BodyTop: 0xFF5BB33B,
            BodyBottom: 0xFF3F8F27,
            RimShadow: 0xFF2D6E1B,
            BellyCream: 0xFF7ACC56,
            Accent1: 0xFFE87338,
            Accent2: 0xFF7ED4FA,
            BlushCore: 0xFF7ED4FA,
            BlushHatch: 0xFF4AA8D8,
            EyeDark: 0xFF1A241A,
            EyeWarmGlow: 0xFF3C523A,
            NoseColor: 0xFFE87338,
            CharmPrimary: 0xFF1D4ED8,
            CharmGold: 0xFFC93B4B),

        // 17. Green Century Egg Meme Mascot (Hazen — Trứng Bắc Thảo xanh)
        [PetSpecies.Hazen] = new MochiPalette(
            Outline: 0xFF0F0F0C,
            BodyTop: 0xFF8CA587,
            BodyBottom: 0xFF81997C,
            RimShadow: 0xFF687B61,
            BellyCream: 0xFF93AC8E,
            Accent1: 0xFF0F0F0C,
            Accent2: 0xFFF6DCCA,
            BlushCore: 0xFFF28B82,
            BlushHatch: 0xFFE06D64,
            EyeDark: 0xFF0F0F0C,
            EyeWarmGlow: 0xFF2A2A24,
            NoseColor: 0xFF0F0F0C,
            CharmPrimary: 0xFF687B61,
            CharmGold: 0xFFF6DCCA)
    };

    // Lazy thread-safe caches so startup stays instant even with 10 species x 6 smooth frames!
    private static readonly ConcurrentDictionary<(PetSpecies, GrowthStage, PetAnimationState, PetFacingAngle, bool), IReadOnlyList<VectorSprite>> PetCache = new();
    private static readonly ConcurrentDictionary<FoodType, VectorSprite> FoodCache = new();
    private static readonly ConcurrentDictionary<string, VectorSprite> EmotionCache = new();
    private static readonly ConcurrentDictionary<(bool, int), VectorSprite> HouseCache = new();
    private static readonly ConcurrentDictionary<(FoodType?, int), VectorSprite> FoodTrayCache = new();
    private static readonly Lazy<VectorSprite> MedicineSprite = new(BuildMedicineSprite);
    private static readonly Lazy<VectorSprite> BallSprite = new(BuildBallSprite);

    public static IReadOnlyList<VectorSprite> GetPetFrames(
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state) =>
        GetPetFrames(species, stage, state, PetFacingAngle.Front, isBlinking: false);

    public static IReadOnlyList<VectorSprite> GetPetFrames(
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        PetFacingAngle angle,
        bool isBlinking = false)
    {
        var blinkKey = isBlinking && state is PetAnimationState.Idle or PetAnimationState.Walk;
        return PetCache.GetOrAdd(
            (species, stage, state, angle, blinkKey),
            static key => BuildPetFrames(key.Item1, key.Item2, key.Item3, key.Item4, key.Item5));
    }

    public static VectorSprite GetFoodSprite(FoodType foodType) =>
        FoodCache.GetOrAdd(foodType, static ft => ft switch
        {
            FoodType.Kibble => BuildKibbleSprite(),
            FoodType.RiceBall => BuildRiceBallSprite(),
            FoodType.FishTreat => BuildFishTreatSprite(),
            _ => BuildSweetCakeSprite()
        });

    public static VectorSprite GetMedicineSprite() => MedicineSprite.Value;

    public static VectorSprite GetBallSprite() => BallSprite.Value;

    public static VectorSprite GetHouseSprite(bool isOccupied, int frameIndex = 0)
    {
        var f = Math.Abs(frameIndex) % 2;
        return HouseCache.GetOrAdd((isOccupied, f), static k => BuildHouseSprite(k.Item1, k.Item2));
    }

    public static VectorSprite GetFoodTraySprite(FoodType? foodType, int servingsRemaining, int frameIndex = 0)
    {
        if (foodType is null || servingsRemaining <= 0)
        {
            return FoodTrayCache.GetOrAdd((null, 0), static _ => BuildFoodTraySprite(null, 0, 0));
        }

        var f = Math.Abs(frameIndex) % 2;
        return FoodTrayCache.GetOrAdd((foodType, f), static k => BuildFoodTraySprite(k.Item1, 3, k.Item2));
    }

    public static VectorSprite GetEmotionSprite(string emotionKey)
    {
        var norm = string.IsNullOrWhiteSpace(emotionKey) ? "sparkle" : emotionKey.Trim().ToLowerInvariant();
        return EmotionCache.GetOrAdd(norm, static k => k switch
        {
            "heart" => BuildHeartEmotion(),
            "hungry" => BuildHungryEmotion(),
            "sick" => BuildSickEmotion(),
            _ => BuildSparkleEmotion()
        });
    }

    private static IReadOnlyList<VectorSprite> BuildPetFrames(
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        PetFacingAngle angle,
        bool isBlinking)
    {
        var basePalette = Palettes.TryGetValue(species, out var p) ? p : Palettes[PetSpecies.Cat];
        var palette = state == PetAnimationState.Sick ? MakeSickPalette(basePalette) : basePalette;

        if (state == PetAnimationState.Dead)
        {
            return [BuildDeadTombstone(palette, 0), BuildDeadTombstone(palette, 1)];
        }

        if (stage == GrowthStage.Egg)
        {
            return [BuildEgg(species, palette, state, angle, 0), BuildEgg(species, palette, state, angle, 1)];
        }

        int frameCount = state switch
        {
            PetAnimationState.Walk => SmoothFrameCount,
            PetAnimationState.Idle => 4,
            PetAnimationState.Happy => 4,
            _ => 2
        };

        var frames = new List<VectorSprite>(frameCount);
        for (int f = 0; f < frameCount; f++)
        {
            frames.Add(BuildMochiCreature(species, stage, state, angle, palette, f, frameCount, isBlinking));
        }
        return frames;
    }

    // ==================== SOFT MARSHMALLOW EGG ====================

    private static VectorSprite BuildEgg(PetSpecies species, MochiPalette p, PetAnimationState state, PetFacingAngle angle, int frame)
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(p.Outline, 2.7);
        double shift = angle switch { PetFacingAngle.ThreeQuarterFront => 4.0, PetFacingAngle.Side => 7.0, PetFacingAngle.Back => -5.0, _ => 0.0 };

        s.Add(new VectorEllipseShape(58, 95, 28, 6.5, new VectorFill(0x2269474A, 0x0069474A, IsRadial: true)));
        s.Add(new VectorPathShape(
            "M 58,22 C 78,22 90,48 90,71 C 90,88 77,95 58,95 C 39,95 26,88 26,71 C 26,48 38,22 58,22 Z",
            new VectorFill(p.BodyTop, p.BodyBottom, 115),
            outline));
        s.Add(new VectorPathShape(
            "M 32,82 C 40,92 75,93 84,79 C 87,71 88,63 87,55 C 83,74 71,84 54,86 C 43,87 36,85 32,82 Z",
            new VectorFill(p.RimShadow),
            Opacity: 0.7));
        s.Add(new VectorEllipseShape(45 + shift, 55, 7.5, 5.8, new VectorFill(p.Accent1), Opacity: 0.8));
        s.Add(new VectorEllipseShape(69 + shift * 0.6, 70, 8.0, 6.2, new VectorFill(p.Accent2), Opacity: 0.7));
        s.Add(new VectorPathShape("M 42,41 Q 46,32 55,30", null, new VectorStroke(0xFFFFFFFF, 4.0), Opacity: 0.85));

        if (state == PetAnimationState.Hurt) AddHurtDecorations(s, frame);

        double tilt = state == PetAnimationState.Hurt ? (frame == 0 ? -10 : 10) : (frame == 0 ? -2.5 : 2.5);
        double offY = state == PetAnimationState.Hurt ? (frame == 0 ? 7.0 : 3.0) : (frame == 0 ? 0.0 : 1.0);
        double sx = state == PetAnimationState.Hurt ? (frame == 0 ? 1.18 : 1.06) : 1.0;
        double sy = state == PetAnimationState.Hurt ? (frame == 0 ? 0.80 : 0.92) : 1.0;
        return new VectorSprite(ViewBox, ViewBox, s, OffsetY: offY, ScaleX: sx, ScaleY: sy, TiltDegrees: tilt);
    }

    // ==================== STUDIO MOCHI-LOAF CREATURE BUILDER (10 SPECIES) ====================

    private static VectorSprite BuildMochiCreature(
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        PetFacingAngle angle,
        MochiPalette p,
        int frame,
        int frameCount,
        bool isBlinking)
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(p.Outline, 2.55);
        double phaseRad = (frame / (double)Math.Max(1, frameCount)) * Math.PI * 2.0;
        double wave = Math.Sin(phaseRad);       // -1..+1 smooth cycle
        double hopArc = Math.Abs(Math.Sin(phaseRad)); // 0..1..0 smooth bounce

        // Soft studio contact shadow underneath loaf (shrinks slightly at hop peak!)
        if (state != PetAnimationState.Dragged)
        {
            double shadowScale = state == PetAnimationState.Walk ? (1.0 - hopArc * 0.14) : 1.0;
            double shadowRx = (stage == GrowthStage.Baby ? 38 : stage == GrowthStage.Teen ? 41 : 44) * shadowScale;
            s.Add(new VectorEllipseShape(58, 95, shadowRx, 7.2 * shadowScale, new VectorFill(0x2269474A, 0x0069474A, IsRadial: true)));
        }

        if (angle == PetFacingAngle.Back)
        {
            BuildBackView(s, species, stage, state, p, outline, wave, hopArc);
        }
        else
        {
            BuildFrontOrAngledView(s, species, stage, state, angle, p, outline, wave, hopArc, frame, isBlinking);
        }

        AddStateDecorations(s, state, p, frame, wave);

        // Smooth squash-and-stretch + organic hop/breath curves!
        var (offY, sx, sy, tilt) = state switch
        {
            PetAnimationState.Walk => (
                -hopArc * 4.5 + 0.5,
                1.0 + (0.5 - hopArc) * 0.06,
                1.0 + (hopArc - 0.5) * 0.07,
                wave * 3.2),
            PetAnimationState.Happy => (
                -hopArc * 7.0,
                1.0 - hopArc * 0.05 + 0.03,
                1.0 + hopArc * 0.06 - 0.02,
                wave * 3.5),
            PetAnimationState.Dragged => (
                -2.0,
                0.93,
                1.08,
                wave * 5.0),
            PetAnimationState.Eat => (
                wave * 0.9,
                1.0 + wave * 0.035,
                1.0 - wave * 0.035,
                0.0),
            PetAnimationState.Sleep => (
                3.2 + wave * 0.8,
                1.06 + wave * 0.02,
                0.91 - wave * 0.02,
                0.0),
            PetAnimationState.Sick => (
                2.0,
                1.02,
                0.97,
                wave * 2.0),
            PetAnimationState.Hurt => frame == 0
                ? (8.0, 1.22, 0.76, -8.5)
                : (3.8, 1.09, 0.90, 7.5),
            _ => ( // Idle: silky sinusoidal marshmallow breathing!
                wave * 0.9,
                1.0 + wave * 0.024,
                1.0 - wave * 0.024,
                0.0)
        };

        return new VectorSprite(ViewBox, ViewBox, s, OffsetY: offY, ScaleX: sx, ScaleY: sy, TiltDegrees: tilt);
    }

    private static void BuildFrontOrAngledView(
        List<VectorShape> s,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        PetFacingAngle angle,
        MochiPalette p,
        VectorStroke outline,
        double wave,
        double hopArc,
        int frame,
        bool isBlinking)
    {
        var bodyFill = new VectorFill(p.BodyTop, p.BodyBottom, 108);
        var shadowFill = new VectorFill(p.RimShadow);

        // Distinguish Front vs ThreeQuarterFront vs Side subtly while keeping 100% cohesive loaf silhouette!
        bool isAngled = angle == PetFacingAngle.ThreeQuarterFront || angle == PetFacingAngle.Side;
        double faceShift = angle == PetFacingAngle.Side ? 5.5 : angle == PetFacingAngle.ThreeQuarterFront ? 3.5 : 0.0;
        double pawStride = state == PetAnimationState.Walk ? wave * 4.2 : 0.0;

        // 1. Species-specific BEHIND-BODY elements (Tail, Wings, Hind Paw)
        AddTrailingTailAndBackParts(s, species, stage, state, isAngled, p, outline, wave, hopArc);

        // 2. Stretching cute hind paw peeking behind loaf rump (signature detail from concept sketch!)
        if (species is not (PetSpecies.Slime or PetSpecies.Penguin or PetSpecies.Bird))
        {
            double backPawX = isAngled ? 93 : 92;
            double backPawLift = state == PetAnimationState.Walk ? -Math.Max(0, -wave) * 3.0 : 0;
            uint backPawCol = species == PetSpecies.Panda ? p.Accent1 : p.BodyBottom;
            s.Add(new VectorPathShape(
                Inv($"M {backPawX - 9},{85 + backPawLift} C {backPawX - 8},{92 + backPawLift} {backPawX + 9},{92 + backPawLift} {backPawX + 8},{84 + backPawLift} C {backPawX + 6},{78 + backPawLift} {backPawX - 7},{79 + backPawLift} {backPawX - 9},{85 + backPawLift} Z"),
                new VectorFill(backPawCol, species == PetSpecies.Panda ? p.Accent1 : p.RimShadow, 90),
                outline));
        }

        // 3. Species-specific TOP EARS / HORNS / TUFT behind or merged into head
        AddSpeciesHeadTopFeatures(s, species, stage, state, isAngled, faceShift, p, outline, wave, behindBody: true);

        // 4. SIGNATURE RECLINING MOCHI-LOAF BODY SILHOUETTE (exact concept sketch contour!)
        string loafPath = species switch
        {
            PetSpecies.Hazen =>
                "M 20,64 C 20,37 36,24 58,24 C 80,24 96,37 96,64 C 96,84 82,93 58,93 C 34,93 20,84 20,64 Z",
            PetSpecies.Slime => stage == GrowthStage.Baby
                ? "M 22,74 C 21,50 36,38 58,38 C 80,38 95,50 94,74 C 95,88 80,93 58,93 C 36,93 21,88 22,74 Z"
                : "M 15,75 C 14,47 32,33 57,33 C 82,33 100,48 99,75 C 100,89 83,94 57,94 C 31,94 14,89 15,75 Z",
            PetSpecies.Penguin =>
                "M 17,76 C 17,50 31,34 55,34 C 77,34 96,47 100,72 C 101,85 88,92 58,92 C 30,92 17,87 17,76 Z",
            _ => stage == GrowthStage.Baby
                ? "M 19,69 C 19,47 32,36 53,36 C 72,36 82,45 90,56 C 97,65 96,81 86,88 C 76,93 62,93 48,93 C 29,93 19,84 19,69 Z"
                : "M 15,68 C 15,44 30,33 52,33 C 71,33 83,43 92,55 C 100,66 99,82 88,89 C 77,94 61,94 46,94 C 27,94 15,85 15,68 Z"
        };

        s.Add(new VectorPathShape(loafPath, bodyFill, outline));

        // 5. Lush organic underside & haunch cel-shading + species coat markings!
        string innerShadow = species == PetSpecies.Slime
            ? "M 22,80 C 31,91 81,92 92,79 C 96,73 97,66 96,60 C 92,76 78,84 57,85 C 39,86 28,84 22,80 Z"
            : "M 22,80 C 30,91 65,93 84,88 C 95,84 98,74 94,61 C 92,73 83,81 66,84 C 48,87 31,86 22,80 Z";
        s.Add(new VectorPathShape(innerShadow, shadowFill, Opacity: 0.74));

        // Species coat details (Fox white cheeks, Panda dark saddle, Penguin white mask, Dragon belly scales, Dog cream muzzle!)
        AddSpeciesBodyMarkings(s, species, stage, faceShift, p, outline, wave);

        // Soft marshmallow glossy top-head highlight
        s.Add(new VectorEllipseShape(45 + faceShift * 0.4, 44, 14, 6.0, new VectorFill(0xFFFFFFFF, 0x00FFFFFF, IsRadial: true), Opacity: 0.85));

        // 6. Front head features (ears/wings/yuzu/accessories that layer OVER body!)
        AddSpeciesHeadTopFeatures(s, species, stage, state, isAngled, faceShift, p, outline, wave, behindBody: false);

        // 7. Cute tucked front paws / flippers / bird feet!
        AddFrontLimbs(s, species, stage, state, faceShift, pawStride, wave, p, outline);

        // 8. Stage evolution charms (subtle & adorable!)
        AddStageCharm(s, species, stage, state, faceShift, p, outline, wave);

        // 9. Signature Studio Kawaii Face (positioned low & wide on the front head!)
        double faceCx = (species is PetSpecies.Slime ? 56 : 47) + faceShift;
        double faceCy = species == PetSpecies.Slime ? 68 : 65;
        AddStudioFace(s, species, faceCx, faceCy, p, state, frame, isAngled, isBlinking);
    }

    private static void AddTrailingTailAndBackParts(
        List<VectorShape> s,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        bool isAngled,
        MochiPalette p,
        VectorStroke outline,
        double wave,
        double hopArc)
    {
        double wag = wave * 4.0;
        var bodyFill = new VectorFill(p.BodyTop, p.BodyBottom, 105);

        switch (species)
        {
            case PetSpecies.Cat:
                s.Add(new VectorPathShape(
                    Inv($"M 89,70 C 102,{65 + wag} 107,{51 + wag} 101,{44 + wag} C 96,{40 + wag} 91,{45 + wag} 93,{52 + wag} C 95,{58 + wag} 90,62 85,64 Z"),
                    bodyFill, outline));
                break;

            case PetSpecies.Dog:
                s.Add(new VectorEllipseShape(97, 62 + wag * 0.8, 9.5, 8.8, new VectorFill(p.BellyCream, p.BodyBottom, 90), outline));
                break;

            case PetSpecies.Bunny:
                // Fluffy cotton-ball bunny tail!
                s.Add(new VectorEllipseShape(97, 67 + wag * 0.5, 9.0, 8.5, new VectorFill(0xFFFFFFFF, p.RimShadow, 100), outline));
                s.Add(new VectorEllipseShape(95, 65 + wag * 0.5, 4.0, 3.5, new VectorFill(0xFFFFFFFF)));
                break;

            case PetSpecies.Fox:
                // Lush big curved fox tail with snowy white jagged tip (exact sketch #2!)
                s.Add(new VectorPathShape(
                    Inv($"M 86,74 C 105,{73 + wag} 112,{53 + wag} 104,{38 + wag} C 98,{33 + wag} 86,{42 + wag} 86,{56 + wag} Z"),
                    new VectorFill(p.BodyTop, p.BodyBottom, 95), outline));
                s.Add(new VectorPathShape(
                    Inv($"M 104,{38 + wag} C 109,{46 + wag} 108,{56 + wag} 101,{58 + wag} L 98,{53 + wag} L 94,{57 + wag} C 91,{50 + wag} 96,{41 + wag} 104,{38 + wag} Z"),
                    new VectorFill(p.BellyCream), new VectorStroke(p.Outline, 1.8)));
                break;

            case PetSpecies.Dragon:
                // Cute spade-tipped dragon tail + mini scalloped dragon wings!
                s.Add(new VectorPathShape(
                    Inv($"M 88,73 Q 103,{74 + wag} 106,{59 + wag} L 111,{54 + wag} L 103,{54 + wag} L 101,{61 + wag} Q 96,{67 + wag} 86,68 Z"),
                    new VectorFill(p.BodyBottom, p.RimShadow, 90), outline));
                double wingRot = (state == PetAnimationState.Walk || state == PetAnimationState.Happy || state == PetAnimationState.Dragged) ? wave * 16 : wave * 4;
                s.Add(new VectorPathShape(
                    "M 76,52 C 86,38 100,36 105,46 C 98,48 95,52 98,56 C 90,55 86,58 84,61 Z",
                    new VectorFill(p.BodyTop, p.Accent2, 95), outline,
                    RotationDegrees: wingRot, PivotX: 78, PivotY: 54));
                break;

            case PetSpecies.Panda:
                s.Add(new VectorEllipseShape(96, 68 + wag * 0.4, 7.2, 6.8, new VectorFill(p.Accent1), outline));
                break;

            case PetSpecies.Bird:
                s.Add(new VectorPathShape(
                    Inv($"M 88,72 L 104,{64 + wag} L 101,{75 + wag} L 87,79 Z"),
                    new VectorFill(p.Accent1, p.Accent2, 90), outline));
                break;

            case PetSpecies.Penguin:
                // Cute little golden webbed back foot peeking out!
                s.Add(new VectorEllipseShape(98, 86 + (state == PetAnimationState.Walk ? -hopArc * 2 : 0), 8.2, 4.8, new VectorFill(p.Accent1, p.Accent2, 90), outline));
                break;
        }
    }

    private static void AddSpeciesHeadTopFeatures(
        List<VectorShape> s,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        bool isAngled,
        double faceShift,
        MochiPalette p,
        VectorStroke outline,
        double wave,
        bool behindBody)
    {
        var bodyFill = new VectorFill(p.BodyTop, p.BodyBottom, 105);
        double earBounce = state == PetAnimationState.Walk ? wave * 4.5 : wave * 1.2;

        if (behindBody)
        {
            switch (species)
            {
                case PetSpecies.Cat:
                    AddCatEars(s, 27 + faceShift * 0.4, 64 + faceShift * 0.35, 34, p, bodyFill, outline, earBounce);
                    break;

                case PetSpecies.Bunny:
                    // Tall upright rounded bunny ears with pastel pink inner ovals (exact sketch #1!)
                    double bxL = 36 + faceShift * 0.35;
                    double bxR = 58 + faceShift * 0.35;
                    s.Add(new VectorEllipseShape(bxL, 24, 8.8, 19.5, bodyFill, outline, RotationDegrees: -12 + earBounce, PivotX: bxL + 2, PivotY: 39));
                    s.Add(new VectorEllipseShape(bxL, 25, 4.8, 13.0, new VectorFill(p.Accent1, p.Accent2, 90), new VectorStroke(p.Outline, 1.4), RotationDegrees: -12 + earBounce, PivotX: bxL + 2, PivotY: 39));
                    s.Add(new VectorEllipseShape(bxR, 24, 8.8, 19.5, bodyFill, outline, RotationDegrees: 14 - earBounce, PivotX: bxR - 2, PivotY: 39));
                    s.Add(new VectorEllipseShape(bxR, 25, 4.8, 13.0, new VectorFill(p.Accent1, p.Accent2, 90), new VectorStroke(p.Outline, 1.4), RotationDegrees: 14 - earBounce, PivotX: bxR - 2, PivotY: 39));
                    break;

                case PetSpecies.Fox:
                    // Large pointed fox ears with cocoa ear tips!
                    double fxL = 25 + faceShift * 0.35;
                    double fxR = 67 + faceShift * 0.35;
                    s.Add(new VectorPathShape(Inv($"M {fxL - 3},49 C {fxL - 8},30 {fxL - 1},18 {fxL + 8},21 C {fxL + 15},25 {fxL + 20},33 {fxL + 22},40 Z"), bodyFill, outline));
                    s.Add(new VectorPathShape(Inv($"M {fxL + 1},43 C {fxL - 1},32 {fxL + 2},26 {fxL + 7},27 C {fxL + 11},29 {fxL + 15},35 {fxL + 16},40 Z"), new VectorFill(p.Accent2), new VectorStroke(p.Outline, 1.4)));
                    s.Add(new VectorPathShape(Inv($"M {fxR + 4},49 C {fxR + 9},30 {fxR + 2},18 {fxR - 7},21 C {fxR - 14},25 {fxR - 19},33 {fxR - 21},40 Z"), bodyFill, outline));
                    s.Add(new VectorPathShape(Inv($"M {fxR},43 C {fxR + 2},32 {fxR - 1},26 {fxR - 6},27 C {fxR - 10},29 {fxR - 14},35 {fxR - 15},40 Z"), new VectorFill(p.Accent2), new VectorStroke(p.Outline, 1.4)));
                    break;

                case PetSpecies.Dragon:
                    // Cute cream horns + pastel head/back ridges (exact sketch #3!)
                    double dxL = 33 + faceShift * 0.3;
                    double dxR = 62 + faceShift * 0.3;
                    s.Add(new VectorPathShape(Inv($"M {dxL},40 Q {dxL - 6},26 {dxL + 2},24 Q {dxL + 7},30 {dxL + 7},39 Z"), new VectorFill(p.Accent1, 0xFFD4BC94, 90), outline));
                    s.Add(new VectorPathShape(Inv($"M {dxR},40 Q {dxR + 6},26 {dxR - 2},24 Q {dxR - 7},30 {dxR - 7},39 Z"), new VectorFill(p.Accent1, 0xFFD4BC94, 90), outline));
                    s.Add(new VectorEllipseShape(47 + faceShift * 0.3, 33, 4.0, 5.2, new VectorFill(p.Accent2), new VectorStroke(p.Outline, 2.0)));
                    s.Add(new VectorEllipseShape(75, 43, 4.5, 5.5, new VectorFill(p.Accent2), new VectorStroke(p.Outline, 2.0), RotationDegrees: 24, PivotX: 75, PivotY: 43));
                    break;

                case PetSpecies.Panda:
                    // Iconic round dark cocoa-charcoal panda ears!
                    s.Add(new VectorEllipseShape(27 + faceShift * 0.35, 38, 10.5, 9.5, new VectorFill(p.Accent1), outline));
                    s.Add(new VectorEllipseShape(67 + faceShift * 0.35, 38, 10.5, 9.5, new VectorFill(p.Accent1), outline));
                    break;

                case PetSpecies.Capybara:
                    // Cute small rounded capybara ears
                    s.Add(new VectorEllipseShape(27 + faceShift * 0.3, 42, 6.2, 5.5, bodyFill, outline));
                    s.Add(new VectorEllipseShape(68 + faceShift * 0.3, 41, 6.2, 5.5, bodyFill, outline));
                    break;

                case PetSpecies.Bird:
                    // Fluffy double feather tuft on top of head!
                    double tx = 48 + faceShift * 0.4;
                    s.Add(new VectorPathShape(Inv($"M {tx - 5},36 Q {tx - 8},21 {tx + 2},26 Q {tx + 8},19 {tx + 10},35 Z"), bodyFill, outline));
                    break;

                case PetSpecies.Pepe:
                    // Iconic rounded twin Pepe eye ridges on top of head
                    s.Add(new VectorEllipseShape(36 + faceShift * 0.35, 34, 11.5, 9.5, bodyFill, outline));
                    s.Add(new VectorEllipseShape(58 + faceShift * 0.35, 34, 11.5, 9.5, bodyFill, outline));
                    break;

                case PetSpecies.Hazen:
                    // Iconic flopped black rounded Hazen ears drooping outward
                    s.Add(new VectorPathShape(
                        Inv($"M {34 + faceShift * 0.25},31 C {26 + faceShift * 0.25},19 {18 + faceShift * 0.25},28 {14 + faceShift * 0.25},28"),
                        null, new VectorStroke(p.Accent1, 7.2), RotationDegrees: earBounce, PivotX: 34, PivotY: 31));
                    s.Add(new VectorPathShape(
                        Inv($"M {82 + faceShift * 0.25},31 C {90 + faceShift * 0.25},19 {98 + faceShift * 0.25},28 {102 + faceShift * 0.25},28"),
                        null, new VectorStroke(p.Accent1, 7.2), RotationDegrees: -earBounce, PivotX: 82, PivotY: 31));
                    break;

                case PetSpecies.Slime:
                    if (stage == GrowthStage.Teen)
                    {
                        s.Add(new VectorPathShape(Inv($"M {57 + faceShift * 0.3},36 Q {56 + faceShift * 0.3},23 {63 + faceShift * 0.3},19"), null, new VectorStroke(p.Outline, 2.8), RotationDegrees: earBounce, PivotX: 57 + faceShift * 0.3, PivotY: 36));
                        s.Add(new VectorEllipseShape(68 + faceShift * 0.3, 20, 8.0, 4.4, new VectorFill(0xFF74C69D), new VectorStroke(p.Outline, 2.1), RotationDegrees: -24 + earBounce, PivotX: 68 + faceShift * 0.3, PivotY: 20));
                    }
                    else if (stage == GrowthStage.Adult)
                    {
                        double cx = 57 + faceShift * 0.3;
                        s.Add(new VectorPathShape(Inv($"M {cx - 17},36 L {cx - 14},18 L {cx - 5},26 L {cx},14 L {cx + 5},26 L {cx + 14},18 L {cx + 17},36 Z"), new VectorFill(0xFFFFF0A8, p.CharmPrimary, 90), new VectorStroke(p.Outline, 2.4)));
                        s.Add(new VectorEllipseShape(cx, 28, 4.0, 4.0, new VectorFill(p.CharmGold), new VectorStroke(p.Outline, 1.6)));
                    }
                    break;
            }
        }
        else
        {
            // Foreground head features (Dog floppy ears, Capybara yuzu orange!)
            if (species == PetSpecies.Dog)
            {
                var earFill = new VectorFill(p.Accent1, p.Accent2, 90);
                double lx = 20 + faceShift * 0.25;
                double rx = 74 + faceShift * 0.25;
                s.Add(new VectorEllipseShape(lx, 54, 8.5, 14.5, earFill, outline, RotationDegrees: 24 + earBounce, PivotX: lx + 3, PivotY: 43));
                s.Add(new VectorEllipseShape(rx, 54, 8.5, 14.5, earFill, outline, RotationDegrees: -24 - earBounce, PivotX: rx - 3, PivotY: 43));
            }
            else if (species == PetSpecies.Capybara)
            {
                // Iconic glossy orange Yuzu fruit balanced on Capybara's head (exact sketch #5!)
                double yx = 49 + faceShift * 0.35;
                double yy = 28 + (state == PetAnimationState.Walk ? -Math.Abs(wave) * 1.6 : 0);
                s.Add(new VectorEllipseShape(yx, yy, 11.5, 9.8, new VectorFill(0xFFFFBC5C, p.Accent1, 100), outline));
                s.Add(new VectorEllipseShape(yx - 3.5, yy - 3.0, 3.0, 2.0, new VectorFill(0xFFFFFFFF), Opacity: 0.72));
                s.Add(new VectorEllipseShape(yx + 4.5, yy - 10.5, 5.5, 3.0, new VectorFill(p.Accent2), new VectorStroke(p.Outline, 1.7), RotationDegrees: -22, PivotX: yx + 4.5, PivotY: yy - 10.5));
                if (stage == GrowthStage.Adult)
                {
                    // Tiny second stacked mini-yuzu on Adult Capybara!
                    s.Add(new VectorEllipseShape(yx - 1.0, yy - 14.5, 6.2, 5.2, new VectorFill(0xFFFFCE73, p.Accent1, 100), new VectorStroke(p.Outline, 2.0)));
                }
            }
        }
    }

    private static void AddCatEars(List<VectorShape> s, double lx, double rx, double earY, MochiPalette p, VectorFill bodyFill, VectorStroke outline, double bounce)
    {
        var inner = new VectorFill(p.Accent1, p.Accent2, 90);
        s.Add(new VectorPathShape(Inv($"M {lx - 5},{earY + 18} C {lx - 8},{earY + 2} {lx - 2},{earY - 9} {lx + 7},{earY - 6} C {lx + 14},{earY - 2} {lx + 19},{earY + 5} {lx + 21},{earY + 11} Z"), bodyFill, outline, RotationDegrees: bounce, PivotX: lx + 8, PivotY: earY + 14));
        s.Add(new VectorPathShape(Inv($"M {lx - 1},{earY + 13} C {lx - 2},{earY + 3} {lx + 1},{earY - 2} {lx + 7},{earY} C {lx + 11},{earY + 2} {lx + 14},{earY + 7} {lx + 15},{earY + 10} Q {lx + 7},{earY + 8} {lx - 1},{earY + 13} Z"), inner, new VectorStroke(p.Outline, 1.5), RotationDegrees: bounce, PivotX: lx + 8, PivotY: earY + 14));

        s.Add(new VectorPathShape(Inv($"M {rx + 5},{earY + 18} C {rx + 8},{earY + 2} {rx + 2},{earY - 9} {rx - 7},{earY - 6} C {rx - 14},{earY - 2} {rx - 19},{earY + 5} {rx - 21},{earY + 11} Z"), bodyFill, outline, RotationDegrees: -bounce, PivotX: rx - 8, PivotY: earY + 14));
        s.Add(new VectorPathShape(Inv($"M {rx + 1},{earY + 13} C {rx + 2},{earY + 3} {rx - 1},{earY - 2} {rx - 7},{earY} C {rx - 11},{earY + 2} {rx - 14},{earY + 7} {rx - 15},{earY + 10} Q {rx - 7},{earY + 8} {rx + 1},{earY + 13} Z"), inner, new VectorStroke(p.Outline, 1.5), RotationDegrees: -bounce, PivotX: rx - 8, PivotY: earY + 14));
    }

    private static void AddSpeciesBodyMarkings(List<VectorShape> s, PetSpecies species, GrowthStage stage, double faceShift, MochiPalette p, VectorStroke outline, double wave)
    {
        switch (species)
        {
            case PetSpecies.Dog:
                s.Add(new VectorEllipseShape(47 + faceShift, 73, 24, 14, new VectorFill(p.BellyCream), Opacity: 0.92));
                s.Add(new VectorEllipseShape(37 + faceShift, 52, 3.8, 2.2, new VectorFill(p.BellyCream)));
                s.Add(new VectorEllipseShape(57 + faceShift, 52, 3.8, 2.2, new VectorFill(p.BellyCream)));
                break;

            case PetSpecies.Fox:
                // Soft creamy white fox cheek-belly mask + tiny eyebrows (exact sketch #2!)
                s.Add(new VectorPathShape(Inv($"M {18 + faceShift * 0.4},68 C {24 + faceShift * 0.4},60 {35 + faceShift * 0.5},67 {47 + faceShift},67 C {59 + faceShift},67 {69 + faceShift * 0.7},60 {75 + faceShift * 0.6},68 C {74 + faceShift * 0.6},86 {60 + faceShift},90 {47 + faceShift},90 C {31 + faceShift * 0.5},90 {19 + faceShift * 0.4},84 {18 + faceShift * 0.4},68 Z"), new VectorFill(p.BellyCream), Opacity: 0.92));
                s.Add(new VectorEllipseShape(38 + faceShift, 52, 3.5, 2.1, new VectorFill(p.BellyCream)));
                s.Add(new VectorEllipseShape(57 + faceShift, 52, 3.5, 2.1, new VectorFill(p.BellyCream)));
                break;

            case PetSpecies.Panda:
                // Dark saddle stripe across back (exact sketch #4!)
                s.Add(new VectorPathShape("M 66,46 C 78,49 85,63 82,88 L 69,91 C 72,72 67,56 59,49 Z", new VectorFill(p.Accent1)));
                // Cute bamboo branch held near front left!
                s.Add(new VectorPathShape("M 10,80 L 30,90", null, new VectorStroke(0xFF4F8A5B, 2.8)));
                s.Add(new VectorEllipseShape(14, 79, 6.2, 2.8, new VectorFill(p.Accent2), new VectorStroke(0xFF4F8A5B, 1.4), RotationDegrees: -32, PivotX: 14, PivotY: 79));
                s.Add(new VectorEllipseShape(11, 86, 5.8, 2.6, new VectorFill(p.Accent2), new VectorStroke(0xFF4F8A5B, 1.4), RotationDegrees: 24, PivotX: 11, PivotY: 86));
                break;

            case PetSpecies.Penguin:
                // Heart-shaped snow-white face mask & plump white belly (exact sketch #6!)
                s.Add(new VectorPathShape(
                    Inv($"M {23 + faceShift * 0.4},72 C {22 + faceShift * 0.4},54 {33 + faceShift * 0.5},46 {43 + faceShift * 0.7},52 C {47 + faceShift},55 {47 + faceShift},55 {51 + faceShift},52 C {61 + faceShift * 0.8},46 {72 + faceShift * 0.7},54 {72 + faceShift * 0.6},72 C {72 + faceShift * 0.6},86 {62 + faceShift * 0.7},90 {47 + faceShift * 0.6},90 C {32 + faceShift * 0.5},90 {23 + faceShift * 0.4},85 {23 + faceShift * 0.4},72 Z"),
                    new VectorFill(p.BellyCream)));
                break;

            case PetSpecies.Dragon:
                s.Add(new VectorEllipseShape(48 + faceShift, 77, 21, 10, new VectorFill(p.BellyCream), Opacity: 0.75));
                break;

            case PetSpecies.Slime:
                s.Add(new VectorPathShape("M 31,52 Q 37,43 49,42", null, new VectorStroke(0xFFFFFFFF, 4.6), Opacity: 0.88));
                s.Add(new VectorEllipseShape(29, 59, 2.6, 2.6, new VectorFill(0xFFFFFFFF), Opacity: 0.88));
                break;
        }
    }

    private static void AddFrontLimbs(
        List<VectorShape> s,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        double faceShift,
        double stride,
        double wave,
        MochiPalette p,
        VectorStroke outline)
    {
        if (species == PetSpecies.Slime) return;

        if (species == PetSpecies.Bird)
        {
            double wingFlap = (state == PetAnimationState.Walk || state == PetAnimationState.Happy || state == PetAnimationState.Dragged) ? wave * 18 : wave * 4;
            var wingFill = new VectorFill(p.Accent1, p.Accent2, 95);
            s.Add(new VectorEllipseShape(19 + faceShift * 0.2, 67, 8.8, 12.0, wingFill, outline, RotationDegrees: 24 - wingFlap, PivotX: 25, PivotY: 62));
            s.Add(new VectorEllipseShape(84 + faceShift * 0.2, 67, 8.8, 12.0, wingFill, outline, RotationDegrees: -24 + wingFlap, PivotX: 78, PivotY: 62));
            var footStroke = new VectorStroke(0xFFE07A38, 2.5);
            AddBirdFoot(s, 39 + faceShift * 0.4 + stride * 0.7, 92, footStroke);
            AddBirdFoot(s, 58 + faceShift * 0.4 - stride * 0.7, 93, footStroke);
            return;
        }

        if (species == PetSpecies.Penguin)
        {
            double flap = state == PetAnimationState.Walk ? wave * 16 : wave * 3;
            var flipFill = new VectorFill(p.BodyTop, p.BodyBottom, 90);
            s.Add(new VectorEllipseShape(20 + faceShift * 0.2, 81, 12.0, 5.8, flipFill, outline, RotationDegrees: -12 + flap, PivotX: 27, PivotY: 79));
            s.Add(new VectorEllipseShape(75 + faceShift * 0.3, 83, 13.5, 6.2, flipFill, outline, RotationDegrees: 14 - flap, PivotX: 68, PivotY: 80));
            return;
        }

        // Plump tucked loaf paws with delicate toe ticks (exact concept sketch look!)
        bool darkPaws = species == PetSpecies.Panda;
        var pawFill = darkPaws
            ? new VectorFill(p.Accent1)
            : new VectorFill(p.BodyTop, p.RimShadow, 100);
        var pawStroke = darkPaws ? new VectorStroke(0xFF3A2C2E, 2.4) : outline;

        AddMochiPaw(s, 31 + faceShift * 0.45 + stride, 89, pawFill, pawStroke, darkPaws);
        AddMochiPaw(s, 58 + faceShift * 0.55 - stride, 91, pawFill, pawStroke, darkPaws);
    }

    private static void AddMochiPaw(List<VectorShape> s, double cx, double cy, VectorFill fill, VectorStroke outline, bool darkPaws)
    {
        s.Add(new VectorEllipseShape(cx, cy, 9.8, 5.6, fill, outline));
        var toeStroke = new VectorStroke(darkPaws ? 0xFF7D696C : outline.ColorArgb, 1.5);
        s.Add(new VectorPathShape(Inv($"M {cx - 2.8},{cy + 1.2} L {cx - 3.5},{cy + 4.8}"), null, toeStroke));
        s.Add(new VectorPathShape(Inv($"M {cx + 1.4},{cy + 1.4} L {cx + 0.9},{cy + 5.0}"), null, toeStroke));
    }

    private static void AddStageCharm(
        List<VectorShape> s,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        double faceShift,
        MochiPalette p,
        VectorStroke outline,
        double wave)
    {
        if (stage == GrowthStage.Baby || species == PetSpecies.Slime) return;

        double bx = 47 + faceShift;
        if (stage == GrowthStage.Teen)
        {
            // Delicate cute neck ribbon or ear bow
            s.Add(new VectorPathShape(Inv($"M {bx - 15},82 Q {bx},86 {bx + 15},82"), null, new VectorStroke(p.CharmPrimary, 3.6)));
            s.Add(new VectorEllipseShape(bx - 4, 85, 4.4, 2.8, new VectorFill(p.CharmPrimary), new VectorStroke(p.Outline, 1.5), RotationDegrees: -18, PivotX: bx - 4, PivotY: 85));
            s.Add(new VectorEllipseShape(bx + 4, 85, 4.4, 2.8, new VectorFill(p.CharmPrimary), new VectorStroke(p.Outline, 1.5), RotationDegrees: 18, PivotX: bx + 4, PivotY: 85));
        }
        else if (stage == GrowthStage.Adult)
        {
            // Plush collar + golden bell + soft ambient studio heart & gold sparkle!
            s.Add(new VectorPathShape(Inv($"M {bx - 17},81 Q {bx},86 {bx + 17},81"), null, new VectorStroke(p.CharmPrimary, 4.0)));
            s.Add(new VectorEllipseShape(bx, 85, 4.5, 4.5, new VectorFill(p.CharmGold), new VectorStroke(p.Outline, 1.8)));
            s.Add(new VectorEllipseShape(bx - 1.2, 83.8, 1.3, 1.3, new VectorFill(0xFFFFFFFF)));

            if (state is PetAnimationState.Idle or PetAnimationState.Walk)
            {
                AddSoftSparkle(s, 11, 44 + wave * 2.0, 5.5, 0xFFFFDC7A);
                AddSoftHeart(s, 88, 28 - wave * 2.0, 0xFFFF96A8);
            }
        }
    }

    // ==================== STUDIO KAWAII FACE (ALL 10 SPECIES) ====================

    private static void AddStudioFace(
        List<VectorShape> s,
        PetSpecies species,
        double cx,
        double cy,
        MochiPalette p,
        PetAnimationState state,
        int frame,
        bool angled,
        bool isBlinking)
    {
        double leftEyeX = cx - (angled ? 14.5 : 14.0);
        double rightEyeX = cx + (angled ? 12.2 : 14.0);
        double eyeY = cy - 1.5;
        var stroke = new VectorStroke(p.Outline, 2.3);

        // Panda iconic dark oval eye patches!
        if (species == PetSpecies.Panda)
        {
            s.Add(new VectorEllipseShape(leftEyeX, eyeY + 1, 8.8, 7.6, new VectorFill(p.Accent1), RotationDegrees: -18, PivotX: leftEyeX, PivotY: eyeY + 1));
            s.Add(new VectorEllipseShape(rightEyeX, eyeY + 1, 8.4, 7.6, new VectorFill(p.Accent1), RotationDegrees: 18, PivotX: rightEyeX, PivotY: eyeY + 1));
        }

        // Soft airbrushed radial blush cheeks + delicate // hatch lines (signature studio touch!)
        if (state != PetAnimationState.Sick)
        {
            uint blushTransparent = p.BlushCore & 0x00FFFFFFu;
            var blushFill = new VectorFill(p.BlushCore, blushTransparent, IsRadial: true);
            double lbx = leftEyeX - 5.5;
            double rbx = rightEyeX + 5.2;
            double by = cy + 6.5;

            s.Add(new VectorEllipseShape(lbx, by, 8.8, 5.6, blushFill, Opacity: 0.84));
            s.Add(new VectorEllipseShape(rbx, by, angled ? 7.4 : 8.8, 5.6, blushFill, Opacity: 0.84));

            var hatch = new VectorStroke(p.BlushHatch, 1.3);
            s.Add(new VectorPathShape(Inv($"M {lbx - 2.4},{by + 1.5} L {lbx - 0.4},{by - 1.5}"), null, hatch, Opacity: 0.72));
            s.Add(new VectorPathShape(Inv($"M {lbx + 0.6},{by + 1.5} L {lbx + 2.6},{by - 1.5}"), null, hatch, Opacity: 0.72));
            s.Add(new VectorPathShape(Inv($"M {rbx - 2.2},{by + 1.5} L {rbx - 0.2},{by - 1.5}"), null, hatch, Opacity: 0.72));
            s.Add(new VectorPathShape(Inv($"M {rbx + 0.6},{by + 1.5} L {rbx + 2.6},{by - 1.5}"), null, hatch, Opacity: 0.72));
        }

        // Eyes by state (including natural periodic blinks & Capybara chill zen eyes!)
        if (state == PetAnimationState.Happy)
        {
            s.Add(new VectorPathShape(Inv($"M {leftEyeX - 4.8},{eyeY + 2} Q {leftEyeX},{eyeY - 4.8} {leftEyeX + 4.8},{eyeY + 2}"), null, stroke));
            s.Add(new VectorPathShape(Inv($"M {rightEyeX - 4.8},{eyeY + 2} Q {rightEyeX},{eyeY - 4.8} {rightEyeX + 4.8},{eyeY + 2}"), null, stroke));
        }
        else if (state == PetAnimationState.Sleep || isBlinking)
        {
            s.Add(new VectorPathShape(Inv($"M {leftEyeX - 4.8},{eyeY} Q {leftEyeX},{eyeY + 4.6} {leftEyeX + 4.8},{eyeY}"), null, stroke));
            s.Add(new VectorPathShape(Inv($"M {rightEyeX - 4.8},{eyeY} Q {rightEyeX},{eyeY + 4.6} {rightEyeX + 4.8},{eyeY}"), null, stroke));
        }
        else if (state is PetAnimationState.Sick or PetAnimationState.Hurt)
        {
            var winceStroke = species == PetSpecies.Panda ? new VectorStroke(0xFFFFFFFF, 2.3) : stroke;
            s.Add(new VectorPathShape(Inv($"M {leftEyeX - 4.2},{eyeY - 3} L {leftEyeX + 3.2},{eyeY + 1} L {leftEyeX - 4.2},{eyeY + 4.2}"), null, winceStroke));
            s.Add(new VectorPathShape(Inv($"M {rightEyeX + 4.2},{eyeY - 3} L {rightEyeX - 3.2},{eyeY + 1} L {rightEyeX + 4.2},{eyeY + 4.2}"), null, winceStroke));
            if (state == PetAnimationState.Hurt)
            {
                s.Add(new VectorEllipseShape(leftEyeX - 5.5, eyeY + 4.8, 2.6, 3.1, new VectorFill(0xFF90E0EF, 0xFF00B4D8, 90), new VectorStroke(0xFF456678, 1.2)));
                s.Add(new VectorEllipseShape(rightEyeX + 5.5, eyeY + 4.8, 2.6, 3.1, new VectorFill(0xFF90E0EF, 0xFF00B4D8, 90), new VectorStroke(0xFF456678, 1.2)));
            }
        }
        else if (state == PetAnimationState.Dragged)
        {
            s.Add(new VectorEllipseShape(leftEyeX, eyeY, 5.2, 5.6, new VectorFill(0xFFFFFFFF), new VectorStroke(p.Outline, 2.1)));
            s.Add(new VectorEllipseShape(rightEyeX, eyeY, 5.0, 5.6, new VectorFill(0xFFFFFFFF), new VectorStroke(p.Outline, 2.1)));
            s.Add(new VectorEllipseShape(leftEyeX, eyeY, 2.1, 2.1, new VectorFill(p.EyeDark)));
            s.Add(new VectorEllipseShape(rightEyeX, eyeY, 2.1, 2.1, new VectorFill(p.EyeDark)));
        }
        else if (species == PetSpecies.Capybara)
        {
            // Signature chill half-closed horizontal zen Capybara eyes (exact sketch #5!)
            s.Add(new VectorPathShape(Inv($"M {leftEyeX - 5.2},{eyeY} Q {leftEyeX},{eyeY - 1.5} {leftEyeX + 5.2},{eyeY + 0.5}"), null, new VectorStroke(p.EyeDark, 2.8)));
            s.Add(new VectorPathShape(Inv($"M {rightEyeX - 5.2},{eyeY + 0.5} Q {rightEyeX},{eyeY - 1.5} {rightEyeX + 5.2},{eyeY}"), null, new VectorStroke(p.EyeDark, 2.8)));
        }
        else if (species == PetSpecies.Hazen)
        {
            // Signature widely-spaced tiny deadpan dot eyes + three-lobed black nose
            s.Add(new VectorEllipseShape(leftEyeX - 2.0, eyeY - 4.0, 2.2, 2.2, new VectorFill(p.EyeDark)));
            s.Add(new VectorEllipseShape(rightEyeX + 2.0, eyeY - 4.0, 2.2, 2.2, new VectorFill(p.EyeDark)));
            s.Add(new VectorEllipseShape(cx, cy - 2.0, 3.0, 5.2, new VectorFill(p.NoseColor)));
            s.Add(new VectorEllipseShape(cx - 3.6, cy + 1.4, 3.6, 2.6, new VectorFill(p.NoseColor)));
            s.Add(new VectorEllipseShape(cx + 3.6, cy + 1.4, 3.6, 2.6, new VectorFill(p.NoseColor)));
        }
        else if (species == PetSpecies.Pepe)
        {
            // Heavy droopy sad Pepe eyelids + glistening light-blue teardrops
            s.Add(new VectorEllipseShape(leftEyeX, eyeY + 0.5, 6.2, 3.6, new VectorFill(0xFFFFFFFF), new VectorStroke(p.Outline, 2.0)));
            s.Add(new VectorEllipseShape(rightEyeX, eyeY + 0.5, angled ? 5.6 : 6.2, 3.6, new VectorFill(0xFFFFFFFF), new VectorStroke(p.Outline, 2.0)));
            s.Add(new VectorEllipseShape(leftEyeX, eyeY + 1.0, 2.4, 2.4, new VectorFill(p.EyeDark)));
            s.Add(new VectorEllipseShape(rightEyeX, eyeY + 1.0, 2.4, 2.4, new VectorFill(p.EyeDark)));
            s.Add(new VectorPathShape(Inv($"M {leftEyeX - 6.8},{eyeY - 0.8} Q {leftEyeX},{eyeY - 3.6} {leftEyeX + 6.8},{eyeY - 0.4}"), null, new VectorStroke(p.Outline, 2.6)));
            s.Add(new VectorPathShape(Inv($"M {rightEyeX - 6.8},{eyeY - 0.4} Q {rightEyeX},{eyeY - 3.6} {rightEyeX + 6.8},{eyeY - 0.8}"), null, new VectorStroke(p.Outline, 2.6)));
            s.Add(new VectorEllipseShape(leftEyeX - 3.6, eyeY + 5.6, 1.9, 3.0, new VectorFill(p.Accent2), new VectorStroke(0xFF2B6CB0, 1.0)));
            s.Add(new VectorEllipseShape(rightEyeX + 3.6, eyeY + 5.6, 1.9, 3.0, new VectorFill(p.Accent2), new VectorStroke(0xFF2B6CB0, 1.0)));
        }
        else
        {
            var eyeFill = new VectorFill(p.EyeDark, p.EyeWarmGlow, 90);
            double rRx = angled ? 4.4 : 4.9;
            s.Add(new VectorEllipseShape(leftEyeX, eyeY, 4.9, 5.3, eyeFill));
            s.Add(new VectorEllipseShape(rightEyeX, eyeY, rRx, 5.3, eyeFill));
            s.Add(new VectorEllipseShape(leftEyeX - 1.5, eyeY - 1.8, 1.9, 1.9, new VectorFill(0xFFFFFFFF)));
            s.Add(new VectorEllipseShape(rightEyeX - 1.3, eyeY - 1.8, 1.8, 1.9, new VectorFill(0xFFFFFFFF)));
            s.Add(new VectorEllipseShape(leftEyeX + 1.6, eyeY + 1.8, 0.85, 0.85, new VectorFill(0xFFFFFFFF), Opacity: 0.78));
            s.Add(new VectorEllipseShape(rightEyeX + 1.4, eyeY + 1.8, 0.8, 0.8, new VectorFill(0xFFFFFFFF), Opacity: 0.78));
        }

        // Species-tailored nose / beak / mouth!
        if (species is PetSpecies.Bird or PetSpecies.Penguin)
        {
            var beakFill = new VectorFill(0xFFFFCA73, p.NoseColor, 90);
            var beakStroke = new VectorStroke(p.Outline, 2.0);
            if (state == PetAnimationState.Eat || (state == PetAnimationState.Happy && frame % 2 == 0))
            {
                s.Add(new VectorPathShape(Inv($"M {cx - 5.5},{cy + 1.8} Q {cx},{cy - 2.2} {cx + 5.5},{cy + 1.8} L {cx},{cy + 4.0} Z"), beakFill, beakStroke));
                s.Add(new VectorPathShape(Inv($"M {cx - 4.4},{cy + 3.8} L {cx + 4.4},{cy + 3.8} L {cx},{cy + 9.2} Z"), new VectorFill(0xFFFF758F), beakStroke));
            }
            else
            {
                s.Add(new VectorPathShape(Inv($"M {cx - 5.5},{cy + 2.8} Q {cx},{cy - 1.8} {cx + 5.5},{cy + 2.8} Q {cx},{cy + 7.5} {cx - 5.5},{cy + 2.8} Z"), beakFill, beakStroke));
            }
            return;
        }

        if (species == PetSpecies.Capybara)
        {
            // Cozy Capybara Y-snout (exact sketch #5!)
            var snoutStroke = new VectorStroke(p.Outline, 2.1);
            s.Add(new VectorPathShape(Inv($"M {cx - 5.5},{cy + 3.5} Q {cx},{cy + 6.5} {cx + 5.5},{cy + 3.5}"), null, snoutStroke));
            s.Add(new VectorPathShape(Inv($"M {cx},{cy + 5.0} L {cx},{cy + 10.5}"), null, snoutStroke));
            s.Add(new VectorPathShape(Inv($"M {cx - 5.5},{cy + 11.5} Q {cx},{cy + 9.5} {cx + 5.5},{cy + 11.5}"), null, snoutStroke));
            return;
        }

        if (species == PetSpecies.Hazen)
        {
            // Thick cream-peach lips (#F6DCCA) with wavy mouth line & subtle chin creases
            var lipFill = new VectorFill(p.Accent2);
            var lipStroke = new VectorStroke(p.Outline, 1.8);
            s.Add(new VectorPathShape(
                Inv($"M {cx - 11.5},{cy + 10.5} Q {cx},{cy + 5.5} {cx + 11.5},{cy + 10.5} Q {cx},{cy + 15.5} {cx - 11.5},{cy + 10.5} Z"),
                lipFill, lipStroke));
            s.Add(new VectorPathShape(
                Inv($"M {cx - 8.5},{cy + 10.5} Q {cx - 4.2},{cy + 8.6} {cx},{cy + 10.5} Q {cx + 4.2},{cy + 12.2} {cx + 8.5},{cy + 10.5}"),
                null, new VectorStroke(p.Outline, 1.8)));
            return;
        }

        if (species == PetSpecies.Pepe)
        {
            // Iconic thick downturned orange Pepe lips
            var lipFill = new VectorFill(p.Accent1, 0xFFC95A26, 90);
            var lipStroke = new VectorStroke(p.Outline, 2.0);
            s.Add(new VectorPathShape(
                Inv($"M {cx - 12.5},{cy + 8.5} Q {cx},{cy + 3.2} {cx + 12.5},{cy + 8.5} Q {cx},{cy + 12.2} {cx - 12.5},{cy + 8.5} Z"),
                lipFill,
                lipStroke));
            s.Add(new VectorPathShape(
                Inv($"M {cx - 10.5},{cy + 8.2} Q {cx},{cy + 5.6} {cx + 10.5},{cy + 8.2}"),
                null,
                new VectorStroke(p.Outline, 1.5)));
            return;
        }

        if (species != PetSpecies.Slime && species != PetSpecies.Dragon)
        {
            double nrX = species is PetSpecies.Cat or PetSpecies.Bunny ? 2.2 : 3.2;
            double nrY = species is PetSpecies.Cat or PetSpecies.Bunny ? 1.5 : 2.2;
            s.Add(new VectorEllipseShape(cx, cy + 1.8, nrX, nrY, new VectorFill(p.NoseColor)));
        }

        var mouthStroke = new VectorStroke(p.Outline, 2.0);
        if (state == PetAnimationState.Eat)
        {
            s.Add(new VectorEllipseShape(cx, cy + 6.8, 4.4, frame % 2 == 0 ? 4.8 : 2.2, new VectorFill(0xFFFF8FA3), mouthStroke));
        }
        else if (state is PetAnimationState.Sick or PetAnimationState.Hurt)
        {
            s.Add(new VectorPathShape(Inv($"M {cx - 5.0},{cy + 7.5} Q {cx - 2},{cy + 5.0} {cx},{cy + 7.5} Q {cx + 2},{cy + 10.0} {cx + 5.0},{cy + 7.5}"), null, mouthStroke));
        }
        else if (state == PetAnimationState.Dragged)
        {
            s.Add(new VectorEllipseShape(cx, cy + 6.8, 2.4, 3.1, new VectorFill(0xFFFF8FA3), mouthStroke));
        }
        else if (species == PetSpecies.Slime)
        {
            s.Add(new VectorPathShape(Inv($"M {cx - 4.8},{cy + 4.2} Q {cx},{cy + 8.8} {cx + 4.8},{cy + 4.2}"), null, mouthStroke));
        }
        else if (species == PetSpecies.Dragon)
        {
            // Sweet dragon smile with one adorable tiny white fang!
            s.Add(new VectorPathShape(Inv($"M {cx - 7.5},{cy + 5.2} Q {cx},{cy + 9.5} {cx + 7.5},{cy + 5.2}"), null, mouthStroke));
            s.Add(new VectorPathShape(Inv($"M {cx + 2.0},{cy + 7.2} L {cx + 3.5},{cy + 10.4} L {cx + 5.0},{cy + 6.8} Z"), new VectorFill(0xFFFFFFFF), new VectorStroke(p.Outline, 1.3)));
        }
        else
        {
            s.Add(new VectorPathShape(Inv($"M {cx - 5.6},{cy + 5.0} Q {cx - 2.8},{cy + 8.8} {cx},{cy + 5.2} Q {cx + 2.8},{cy + 8.8} {cx + 5.6},{cy + 5.0}"), null, mouthStroke));
            if (species == PetSpecies.Dog && (state == PetAnimationState.Happy || (state == PetAnimationState.Walk && frame % 2 == 0)))
            {
                s.Add(new VectorEllipseShape(cx, cy + 8.6, 2.6, 3.1, new VectorFill(0xFFFF8FA3), new VectorStroke(p.Outline, 1.4)));
            }
        }
    }

    // ==================== COHESIVE CUTE BACK VIEW (ALL 10 SPECIES) ====================

    private static void BuildBackView(
        List<VectorShape> s,
        PetSpecies species,
        GrowthStage stage,
        PetAnimationState state,
        MochiPalette p,
        VectorStroke outline,
        double wave,
        double hopArc)
    {
        var bodyFill = new VectorFill(p.BodyTop, p.BodyBottom, 108);
        double lpY = 90 - (state == PetAnimationState.Walk && wave > 0 ? wave * 4.0 : 0);
        double rpY = 90 - (state == PetAnimationState.Walk && wave < 0 ? -wave * 4.0 : 0);

        if (species == PetSpecies.Bird)
        {
            var footStroke = new VectorStroke(0xFFE07A38, 2.5);
            AddBirdFoot(s, 45, lpY, footStroke);
            AddBirdFoot(s, 71, rpY, footStroke);
        }
        else if (species == PetSpecies.Penguin)
        {
            s.Add(new VectorEllipseShape(45, lpY, 7.5, 4.5, new VectorFill(p.Accent1), outline));
            s.Add(new VectorEllipseShape(71, rpY, 7.5, 4.5, new VectorFill(p.Accent1), outline));
        }
        else if (species != PetSpecies.Slime)
        {
            bool darkPaws = species == PetSpecies.Panda;
            var pawFill = darkPaws ? new VectorFill(p.Accent1) : new VectorFill(p.BodyTop, p.RimShadow, 100);
            AddMochiPaw(s, 42, lpY, pawFill, outline, darkPaws);
            AddMochiPaw(s, 74, rpY, pawFill, outline, darkPaws);
        }

        // Back-of-head ears/tuft/horns (solid outer color, no pink inner ear!)
        switch (species)
        {
            case PetSpecies.Cat or PetSpecies.Fox:
                s.Add(new VectorPathShape("M 26,52 C 23,36 28,26 37,29 C 43,32 48,38 50,44 Z", bodyFill, outline));
                s.Add(new VectorPathShape("M 90,52 C 93,36 88,26 79,29 C 73,32 68,38 66,44 Z", bodyFill, outline));
                break;
            case PetSpecies.Bunny:
                s.Add(new VectorEllipseShape(46, 25, 8.5, 19, bodyFill, outline, RotationDegrees: -12 + wave * 4, PivotX: 48, PivotY: 40));
                s.Add(new VectorEllipseShape(70, 25, 8.5, 19, bodyFill, outline, RotationDegrees: 12 - wave * 4, PivotX: 68, PivotY: 40));
                break;
            case PetSpecies.Dog:
                var dogEar = new VectorFill(p.Accent1, p.Accent2, 90);
                s.Add(new VectorEllipseShape(24, 56, 8.5, 14, dogEar, outline, RotationDegrees: 22, PivotX: 27, PivotY: 45));
                s.Add(new VectorEllipseShape(92, 56, 8.5, 14, dogEar, outline, RotationDegrees: -22, PivotX: 89, PivotY: 45));
                break;
            case PetSpecies.Panda:
                s.Add(new VectorEllipseShape(34, 38, 10.5, 9.5, new VectorFill(p.Accent1), outline));
                s.Add(new VectorEllipseShape(82, 38, 10.5, 9.5, new VectorFill(p.Accent1), outline));
                break;
            case PetSpecies.Dragon:
                s.Add(new VectorPathShape("M 41,40 Q 35,26 43,24 Q 48,30 48,39 Z", new VectorFill(p.Accent1), outline));
                s.Add(new VectorPathShape("M 75,40 Q 81,26 73,24 Q 68,30 68,39 Z", new VectorFill(p.Accent1), outline));
                s.Add(new VectorPathShape("M 26,64 C 14,52 14,44 26,52 Z", new VectorFill(p.Accent2), outline, RotationDegrees: wave * 12, PivotX: 28, PivotY: 60));
                s.Add(new VectorPathShape("M 90,64 C 102,52 102,44 90,52 Z", new VectorFill(p.Accent2), outline, RotationDegrees: -wave * 12, PivotX: 88, PivotY: 60));
                break;
            case PetSpecies.Capybara:
                s.Add(new VectorEllipseShape(34, 42, 6.2, 5.5, bodyFill, outline));
                s.Add(new VectorEllipseShape(82, 42, 6.2, 5.5, bodyFill, outline));
                break;
            case PetSpecies.Bird:
                s.Add(new VectorPathShape("M 53,36 Q 50,22 59,27 Q 64,20 66,35 Z", bodyFill, outline));
                s.Add(new VectorEllipseShape(23, 66, 8.5, 11.5, new VectorFill(p.Accent1), outline, RotationDegrees: 22 - wave * 12, PivotX: 28, PivotY: 60));
                s.Add(new VectorEllipseShape(93, 66, 8.5, 11.5, new VectorFill(p.Accent1), outline, RotationDegrees: -22 + wave * 12, PivotX: 88, PivotY: 60));
                break;
            case PetSpecies.Slime when stage == GrowthStage.Adult:
                s.Add(new VectorPathShape("M 41,37 L 44,19 L 53,27 L 58,15 L 63,27 L 72,19 L 75,37 Z", new VectorFill(0xFFFFF0A8, p.CharmPrimary, 90), new VectorStroke(p.Outline, 2.4)));
                break;
        }

        // Plump round loaf back body
        s.Add(new VectorPathShape("M 21,69 C 21,45 36,33 58,33 C 80,33 95,45 95,69 C 96,85 82,92 58,92 C 34,92 20,85 21,69 Z", bodyFill, outline));
        s.Add(new VectorPathShape("M 28,81 C 38,91 78,91 88,81 C 78,86 38,86 28,81 Z", new VectorFill(p.RimShadow), Opacity: 0.72));

        if (species == PetSpecies.Panda)
        {
            s.Add(new VectorPathShape("M 24,58 Q 58,64 92,58 L 91,71 Q 58,76 25,71 Z", new VectorFill(p.Accent1)));
        }
        else if (species == PetSpecies.Capybara)
        {
            s.Add(new VectorEllipseShape(58, 28, 11.0, 9.5, new VectorFill(0xFFFFBC5C, p.Accent1, 100), outline));
            s.Add(new VectorEllipseShape(62, 18, 5.2, 2.8, new VectorFill(p.Accent2), new VectorStroke(p.Outline, 1.6), RotationDegrees: -22, PivotX: 62, PivotY: 18));
        }

        // Cute centered wagging tail on rump!
        double wagX = wave * 12.0;
        switch (species)
        {
            case PetSpecies.Cat:
                s.Add(new VectorPathShape(Inv($"M 58,82 C {58 + wagX},76 {58 + wagX * 1.4},63 {58 + wagX},57 C {55 + wagX},54 {51 + wagX},58 {54 + wagX * 0.8},64 C {56 + wagX * 0.4},70 55,75 55,78 Z"), bodyFill, outline));
                break;
            case PetSpecies.Fox:
                s.Add(new VectorEllipseShape(58 + wagX * 0.8, 76, 12.5, 11.0, new VectorFill(p.BodyTop, p.BodyBottom, 90), outline));
                s.Add(new VectorEllipseShape(58 + wagX, 71, 6.2, 5.5, new VectorFill(p.BellyCream)));
                break;
            case PetSpecies.Bunny or PetSpecies.Dog:
                s.Add(new VectorEllipseShape(58 + wagX * 0.5, 79, 9.0, 8.5, new VectorFill(p.BellyCream), outline));
                break;
            case PetSpecies.Panda:
                s.Add(new VectorEllipseShape(58 + wagX * 0.4, 79, 7.5, 7.0, new VectorFill(p.Accent1), outline));
                break;
            case PetSpecies.Dragon:
                s.Add(new VectorPathShape(Inv($"M 58,82 L {58 + wagX},96 L {53 + wagX},90 Z"), new VectorFill(p.Accent2), outline));
                break;
            case PetSpecies.Bird:
                s.Add(new VectorPathShape("M 58,82 L 47,94 L 58,91 L 69,94 Z", new VectorFill(p.Accent1), outline, RotationDegrees: wave * 10, PivotX: 58, PivotY: 82));
                break;
        }
    }

    private static void AddBirdFoot(List<VectorShape> s, double cx, double cy, VectorStroke stroke)
    {
        s.Add(new VectorPathShape(Inv($"M {cx},{cy - 2} L {cx - 4.5},{cy + 2.5}"), null, stroke));
        s.Add(new VectorPathShape(Inv($"M {cx},{cy - 2} L {cx},{cy + 3.5}"), null, stroke));
        s.Add(new VectorPathShape(Inv($"M {cx},{cy - 2} L {cx + 4.5},{cy + 2.5}"), null, stroke));
    }

    private static void AddStateDecorations(List<VectorShape> s, PetAnimationState state, MochiPalette p, int frame, double wave)
    {
        if (state == PetAnimationState.Happy)
        {
            double dy = wave * 3.0;
            AddSoftHeart(s, 94, 26 + dy, 0xFFFF8C9A);
            AddSoftSparkle(s, 15, 40 - dy, 6.8, 0xFFFFDC7A);
            AddSoftSparkle(s, 24, 26 + dy, 4.0, 0xFFFFB3C1);
        }
        else if (state == PetAnimationState.Sick)
        {
            double dy = wave * 3.0;
            s.Add(new VectorPathShape(
                Inv($"M 96,{30 + dy} C 101,{37 + dy} 101,{44 + dy} 96,{44 + dy} C 91,{44 + dy} 91,{37 + dy} 96,{30 + dy} Z"),
                new VectorFill(0xFFA8F0FA, 0xFF48CAE4, 90),
                new VectorStroke(0xFF456678, 1.8)));
        }
        else if (state == PetAnimationState.Sleep)
        {
            double dy = wave * 3.0;
            var zStroke = new VectorStroke(0xFF748FFC, 2.5);
            s.Add(new VectorPathShape(Inv($"M 86,{24 + dy} L 96,{24 + dy} L 86,{34 + dy} L 96,{34 + dy}"), null, zStroke));
        }
        else if (state == PetAnimationState.Dragged)
        {
            var alertFill = new VectorFill(0xFFFF758F);
            var alertStroke = new VectorStroke(p.Outline, 1.8);
            s.Add(new VectorRoundedRectShape(94, 15, 5.5, 13.5, 2.5, alertFill, alertStroke));
            s.Add(new VectorEllipseShape(96.8, 33, 3.0, 3.0, alertFill, alertStroke));
        }
        else if (state == PetAnimationState.Hurt)
        {
            AddHurtDecorations(s, frame);
        }
        else if (state == PetAnimationState.Eat && frame % 2 == 0)
        {
            AddSoftSparkle(s, 15, 36, 5.8, 0xFFFFDC7A);
            AddSoftSparkle(s, 96, 38, 4.8, 0xFFFFB3C1);
        }
    }

    private static void AddHurtDecorations(List<VectorShape> s, int frame)
    {
        var bumpOutline = new VectorStroke(0xFF69474A, 2.0);
        s.Add(new VectorEllipseShape(54, 29, 7.6, 5.8, new VectorFill(0xFFFFA3B8, 0xFFFF6B8B, 90), bumpOutline));
        s.Add(new VectorEllipseShape(52, 27.5, 2.3, 1.5, new VectorFill(0xFFFFFFFF), Opacity: 0.85));

        double shift = frame % 2 == 0 ? 0.0 : 14.0;
        AddSoftSparkle(s, 24 + shift, 18, 6.4, 0xFFFFDC7A);
        AddSoftSparkle(s, 88 - shift, 20, 5.8, 0xFFFFE599);
        AddSoftSparkle(s, 56 + (frame % 2 == 0 ? -5 : 5), 11, 4.8, 0xFFFFB36B);

        var dustFill = new VectorFill(0xFFF8FAFC);
        var dustStroke = new VectorStroke(0xFFB0BEC5, 1.5);
        double puffExpand = frame % 2 == 0 ? 0.0 : 4.0;
        s.Add(new VectorEllipseShape(14 - puffExpand, 92, 7.0, 4.5, dustFill, dustStroke, Opacity: frame % 2 == 0 ? 0.92 : 0.52));
        s.Add(new VectorEllipseShape(102 + puffExpand, 92, 7.0, 4.5, dustFill, dustStroke, Opacity: frame % 2 == 0 ? 0.92 : 0.52));
    }

    // ==================== PET HOUSE, FOOD TRAY, ITEMS & EMOTIONS ====================

    private static VectorSprite BuildHouseSprite(bool isOccupied, int frame)
    {
        const double vw = 120.0;
        const double vh = 110.0;
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF69474A, 2.7);

        s.Add(new VectorEllipseShape(60, 102, 48, 6.5, new VectorFill(0x2269474A, 0x0069474A, IsRadial: true)));
        s.Add(new VectorRoundedRectShape(82, 18, 14, 28, 4, new VectorFill(0xFFFFB3BA, 0xFFE88692, 90), outline));
        s.Add(new VectorRoundedRectShape(79, 15, 20, 6, 3, new VectorFill(0xFFFFD6DB), outline));

        if (isOccupied)
        {
            double dy = frame == 0 ? 0.0 : -4.0;
            double dx = frame == 0 ? 0.0 : 3.0;
            var smokeFill = new VectorFill(0xFFFFFFFF);
            var smokeStroke = new VectorStroke(0xFFD8C8CC, 1.5);
            s.Add(new VectorEllipseShape(91 + dx, 10 + dy, 5.5, 4.2, smokeFill, smokeStroke, Opacity: 0.92));
            s.Add(new VectorEllipseShape(98 - dx * 0.5, 5 + dy, 4.2, 3.4, smokeFill, smokeStroke, Opacity: 0.72));
        }

        s.Add(new VectorRoundedRectShape(20, 48, 80, 52, 10, new VectorFill(0xFFFFFBF6, 0xFFF7E4D8, 90), outline));
        var plankStroke = new VectorStroke(0xFFE8CFC0, 1.4);
        s.Add(new VectorPathShape("M 23,64 L 97,64", null, plankStroke));
        s.Add(new VectorPathShape("M 23,80 L 97,80", null, plankStroke));

        s.Add(new VectorPathShape("M 10,54 L 60,18 L 110,54 L 103,60 L 60,29 L 17,60 Z", new VectorFill(0xFFFFA3B1, 0xFFEA7689, 90), outline));
        s.Add(new VectorPathShape("M 23,51 L 60,25 L 97,51 Z", new VectorFill(0xFFFFFBF6), new VectorStroke(0xFF69474A, 2.2)));
        s.Add(new VectorPathShape("M 26,41 L 56,21", null, new VectorStroke(0xFFFFFFFF, 3.2), Opacity: 0.6));

        s.Add(new VectorRoundedRectShape(48, 36, 24, 13, 6, new VectorFill(0xFFFFE599), new VectorStroke(0xFF69474A, 1.9)));
        AddSoftHeart(s, 60, 42, 0xFFFF8599);

        var doorFill = isOccupied
            ? new VectorFill(0xFFFFF0A8, 0xFFFFC978, 90)
            : new VectorFill(0xFF5D4347, 0xFF3E2B2F, 90);
        s.Add(new VectorPathShape("M 34,100 L 34,71 C 34,58 64,58 64,71 L 64,100 Z", doorFill, outline));

        if (isOccupied)
        {
            double zy = frame == 0 ? 0 : -2.5;
            s.Add(new VectorPathShape(Inv($"M 44,{76 + zy} L 53,{76 + zy} L 44,{84 + zy} L 53,{84 + zy}"), null, new VectorStroke(0xFF8C5332, 2.4)));
        }

        var winFill = isOccupied
            ? new VectorFill(0xFFFFF6B8, 0xFFFFDC7A, 90)
            : new VectorFill(0xFFE0F7FA, 0xFFA8E6F7, 90);
        s.Add(new VectorEllipseShape(82, 74, 10, 10, winFill, outline));
        s.Add(new VectorPathShape("M 82,65 L 82,83", null, new VectorStroke(0xFF69474A, 1.9)));
        s.Add(new VectorPathShape("M 73,74 L 91,74", null, new VectorStroke(0xFF69474A, 1.9)));

        var grassFill = new VectorFill(0xFF9DE0B8);
        var grassStroke = new VectorStroke(0xFF4F8A6B, 1.9);
        s.Add(new VectorEllipseShape(19, 98, 9, 5.5, grassFill, grassStroke));
        s.Add(new VectorEllipseShape(101, 98, 9, 5.5, grassFill, grassStroke));
        s.Add(new VectorEllipseShape(16, 94, 3.4, 3.4, new VectorFill(0xFFFFA3B8)));
        s.Add(new VectorEllipseShape(104, 94, 3.4, 3.4, new VectorFill(0xFFFFDC7A)));

        return new VectorSprite(vw, vh, s);
    }

    private static VectorSprite BuildFoodTraySprite(FoodType? foodType, int servings, int frame)
    {
        const double vw = 110.0;
        const double vh = 76.0;
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF69474A, 2.6);

        s.Add(new VectorEllipseShape(55, 67, 45, 7.0, new VectorFill(0x2269474A, 0x0069474A, IsRadial: true)));
        s.Add(new VectorEllipseShape(55, 61, 46, 11.5, new VectorFill(0xFFFFF5F7, 0xFFF7DCE2, 90), new VectorStroke(0xFF69474A, 2.2)));
        s.Add(new VectorEllipseShape(55, 43, 31, 10.5, new VectorFill(0xFFF3E2E5, 0xFFE3C8CE, 90), outline));

        if (foodType.HasValue && servings > 0)
        {
            switch (foodType.Value)
            {
                case FoodType.Kibble:
                    var kOutline = new VectorStroke(0xFF69474A, 2.0);
                    s.Add(new VectorEllipseShape(42, 41, 8.5, 6.2, new VectorFill(0xFFC88652), kOutline));
                    s.Add(new VectorEllipseShape(67, 41, 8.5, 6.2, new VectorFill(0xFFB57242), kOutline));
                    s.Add(new VectorEllipseShape(55, 36, 10.0, 7.2, new VectorFill(0xFFD99866), kOutline));
                    s.Add(new VectorEllipseShape(47, 39, 7.5, 5.5, new VectorFill(0xFFE5A978), kOutline));
                    s.Add(new VectorEllipseShape(62, 39, 7.5, 5.5, new VectorFill(0xFFC88652), kOutline));
                    break;
                case FoodType.RiceBall:
                    s.Add(new VectorPathShape("M 43,23 C 51,23 58,39 56,46 C 54,49 32,49 30,46 C 28,39 35,23 43,23 Z", new VectorFill(0xFFFFFFFF, 0xFFF2EFEF, 90), new VectorStroke(0xFF5A4549, 2.2)));
                    s.Add(new VectorRoundedRectShape(38, 39, 10, 8, 2, new VectorFill(0xFF45535C)));
                    s.Add(new VectorPathShape("M 66,26 C 73,26 80,40 78,46 C 76,49 56,49 54,46 C 52,40 59,26 66,26 Z", new VectorFill(0xFFFFFFFF, 0xFFF2EFEF, 90), new VectorStroke(0xFF5A4549, 2.2)));
                    s.Add(new VectorRoundedRectShape(61, 40, 10, 7, 2, new VectorFill(0xFF45535C)));
                    break;
                case FoodType.FishTreat:
                    var fOutline = new VectorStroke(0xFF456678, 2.2);
                    s.Add(new VectorPathShape("M 72,38 L 86,28 L 84,39 L 87,46 Z", new VectorFill(0xFF8BE0F5), fOutline));
                    s.Add(new VectorEllipseShape(53, 39, 22, 11, new VectorFill(0xFFCCF5FF, 0xFF68CBE8, 90), fOutline));
                    s.Add(new VectorEllipseShape(40, 37, 2.6, 2.6, new VectorFill(0xFF2E4959)));
                    s.Add(new VectorPathShape("M 48,33 Q 56,31 63,34", null, new VectorStroke(0xFFFFFFFF, 2.4), Opacity: 0.85));
                    break;
                case FoodType.SweetCake:
                    s.Add(new VectorRoundedRectShape(34, 30, 42, 18, 5, new VectorFill(0xFFFFEBD0), new VectorStroke(0xFF69474A, 2.2)));
                    s.Add(new VectorRoundedRectShape(35, 39, 40, 5, 1, new VectorFill(0xFFFFB5C5)));
                    s.Add(new VectorPathShape("M 33,33 Q 44,26 55,33 Q 66,26 77,33 L 77,37 L 33,37 Z", new VectorFill(0xFFFFFFFF), new VectorStroke(0xFF69474A, 1.8)));
                    s.Add(new VectorEllipseShape(55, 24, 7.5, 8.0, new VectorFill(0xFFFF758F, 0xFFE54B6B, 90), new VectorStroke(0xFF69474A, 2.0)));
                    s.Add(new VectorEllipseShape(52, 21.5, 1.8, 2.2, new VectorFill(0xFFFFFFFF), Opacity: 0.85));
                    break;
            }

            double dy = frame == 0 ? 0.0 : -3.5;
            AddSoftSparkle(s, 30, 16 + dy, 4.8, 0xFFFFDC7A);
            AddSoftSparkle(s, 82, 14 - dy, 4.2, 0xFFFFA3B8);
        }

        s.Add(new VectorPathShape("M 24,43 C 24,52 86,52 86,43 L 82,61 C 80,68 30,68 28,61 Z", new VectorFill(0xFFFFB3C1, 0xFFEA7689, 95), outline));
        s.Add(new VectorPathShape("M 32,51 Q 33,57 38,60", null, new VectorStroke(0xFFFFFFFF, 3.0), Opacity: 0.65));
        AddSoftHeart(s, 55, 57, 0xFFFFF5F7);

        return new VectorSprite(vw, vh, s);
    }

    private static VectorSprite BuildDeadTombstone(MochiPalette p, int frame)
    {
        var shapes = new List<VectorShape>();
        var outline = new VectorStroke(0xFF69474A, 2.8);
        double haloY = frame == 0 ? 20 : 16;

        shapes.Add(new VectorEllipseShape(58, 96, 30, 6.5, new VectorFill(0x2269474A, 0x0069474A, IsRadial: true)));
        shapes.Add(new VectorEllipseShape(58, haloY, 16, 4.8, null, new VectorStroke(0xFFFFDC7A, 3.8)));
        shapes.Add(new VectorPathShape(
            "M 32,90 L 32,52 C 32,35 44,29 58,29 C 72,29 84,35 84,52 L 84,90 Z",
            new VectorFill(0xFFF5F3F7, 0xFFDAD4E2, 90),
            outline));
        shapes.Add(new VectorRoundedRectShape(24, 85, 68, 10, 4, new VectorFill(0xFFBDB5C9), outline));
        AddSoftHeart(shapes, 58, 59, 0xFFFF9EB3);

        return new VectorSprite(ViewBox, ViewBox, shapes);
    }

    private static VectorSprite BuildKibbleSprite()
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF69474A, 2.8);
        s.Add(new VectorEllipseShape(40, 44, 10, 8, new VectorFill(0xFFC88652), outline));
        s.Add(new VectorEllipseShape(58, 43, 10, 8, new VectorFill(0xFFB57242), outline));
        s.Add(new VectorEllipseShape(50, 39, 10, 8, new VectorFill(0xFFD99866), outline));
        s.Add(new VectorPathShape("M 18,48 L 82,48 L 74,80 Q 50,86 26,80 Z", new VectorFill(0xFFFF9CA8, 0xFFEA7689, 90), outline));
        s.Add(new VectorEllipseShape(50, 64, 7, 5.5, new VectorFill(0xFFFFF5F7)));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildRiceBallSprite()
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF5A4549, 2.8);
        s.Add(new VectorPathShape("M 50,18 C 62,18 82,58 80,74 C 78,84 22,84 20,74 C 18,58 38,18 50,18 Z", new VectorFill(0xFFFFFFFF, 0xFFF5F2F0, 90), outline));
        s.Add(new VectorRoundedRectShape(34, 58, 32, 24, 5, new VectorFill(0xFF45535C), outline));
        s.Add(new VectorEllipseShape(36, 48, 4.5, 2.8, new VectorFill(0xFFFFA3B8, 0x00FFA3B8, IsRadial: true)));
        s.Add(new VectorEllipseShape(64, 48, 4.5, 2.8, new VectorFill(0xFFFFA3B8, 0x00FFA3B8, IsRadial: true)));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildFishTreatSprite()
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF456678, 2.8);
        s.Add(new VectorPathShape("M 72,50 L 90,32 L 87,50 L 90,68 Z", new VectorFill(0xFF8BE0F5), outline));
        s.Add(new VectorEllipseShape(45, 50, 32, 20, new VectorFill(0xFFCCF5FF, 0xFF68CBE8, 90), outline));
        s.Add(new VectorEllipseShape(28, 46, 4.2, 4.2, new VectorFill(0xFF2E4959)));
        s.Add(new VectorEllipseShape(26.8, 44.8, 1.5, 1.5, new VectorFill(0xFFFFFFFF)));
        s.Add(new VectorPathShape("M 42,38 Q 52,36 60,40", null, new VectorStroke(0xFFFFFFFF, 3.5), Opacity: 0.85));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildSweetCakeSprite()
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF69474A, 2.8);
        s.Add(new VectorRoundedRectShape(20, 42, 60, 40, 8, new VectorFill(0xFFFFEBD0), outline));
        s.Add(new VectorRoundedRectShape(20, 58, 60, 10, 2, new VectorFill(0xFFFFB5C5)));
        s.Add(new VectorPathShape("M 18,46 Q 30,36 40,45 Q 50,36 60,45 Q 70,36 82,46 L 82,52 L 18,52 Z", new VectorFill(0xFFFFFFFF), outline));
        s.Add(new VectorEllipseShape(50, 30, 11, 12, new VectorFill(0xFFFF758F, 0xFFE54B6B, 90), outline));
        s.Add(new VectorEllipseShape(46, 26, 2.5, 3.5, new VectorFill(0xFFFFFFFF), Opacity: 0.85));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildMedicineSprite()
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF5A4549, 2.8);
        s.Add(new VectorRoundedRectShape(36, 14, 28, 13, 4, new VectorFill(0xFFA8E6F7), outline));
        s.Add(new VectorRoundedRectShape(24, 27, 52, 58, 12, new VectorFill(0xFFFFFFFF, 0xFFEDF2F7, 90), outline));
        s.Add(new VectorRoundedRectShape(44, 41, 12, 30, 3, new VectorFill(0xFFFF758F)));
        s.Add(new VectorRoundedRectShape(35, 50, 30, 12, 3, new VectorFill(0xFFFF758F)));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildBallSprite()
    {
        var s = new List<VectorShape>();
        var outline = new VectorStroke(0xFF5A4549, 3.0);
        s.Add(new VectorEllipseShape(50, 50, 40, 40, new VectorFill(0xFFFFF0A8, 0xFFFFC978, 120), outline));
        s.Add(new VectorPathShape("M 22,22 Q 50,50 22,78", null, new VectorStroke(0xFFFF9CA8, 12.0)));
        s.Add(new VectorPathShape("M 78,22 Q 50,50 78,78", null, new VectorStroke(0xFF8BE0F5, 12.0)));
        s.Add(new VectorEllipseShape(50, 50, 40, 40, null, outline));
        s.Add(new VectorEllipseShape(36, 30, 9, 5.5, new VectorFill(0xFFFFFFFF), Opacity: 0.82, RotationDegrees: -30, PivotX: 36, PivotY: 30));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildHeartEmotion()
    {
        var s = new List<VectorShape>();
        s.Add(new VectorPathShape(
            "M 50,82 C 24,64 14,48 14,33 C 14,20 25,13 36,13 C 43,13 48,18 50,23 C 52,18 57,13 64,13 C 75,13 86,20 86,33 C 86,48 76,64 50,82 Z",
            new VectorFill(0xFFFFA3B8, 0xFFFF758F, 90),
            new VectorStroke(0xFF69474A, 3.2)));
        s.Add(new VectorEllipseShape(33, 29, 6, 3.5, new VectorFill(0xFFFFFFFF), Opacity: 0.8, RotationDegrees: -30, PivotX: 33, PivotY: 29));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildHungryEmotion()
    {
        var s = new List<VectorShape>();
        s.Add(new VectorEllipseShape(50, 50, 38, 38, new VectorFill(0xFFFFF6C2, 0xFFFFDC7A, 90), new VectorStroke(0xFF69474A, 3.2)));
        s.Add(new VectorEllipseShape(38, 42, 4.5, 5.5, new VectorFill(0xFF472F33)));
        s.Add(new VectorEllipseShape(62, 42, 4.5, 5.5, new VectorFill(0xFF472F33)));
        s.Add(new VectorPathShape("M 36,66 Q 50,55 64,66", null, new VectorStroke(0xFF472F33, 3.8)));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildSickEmotion()
    {
        var s = new List<VectorShape>();
        s.Add(new VectorEllipseShape(50, 50, 38, 38, new VectorFill(0xFFE0F7E6, 0xFF9DE0B8, 90), new VectorStroke(0xFF456657, 3.2)));
        s.Add(new VectorRoundedRectShape(43, 28, 14, 44, 4, new VectorFill(0xFFFFFFFF)));
        s.Add(new VectorRoundedRectShape(28, 43, 44, 14, 4, new VectorFill(0xFFFFFFFF)));
        return new VectorSprite(100, 100, s);
    }

    private static VectorSprite BuildSparkleEmotion()
    {
        var s = new List<VectorShape>();
        AddSoftSparkle(s, 50, 50, 34, 0xFFFFDC7A);
        return new VectorSprite(100, 100, s);
    }

    private static void AddSoftSparkle(List<VectorShape> s, double cx, double cy, double r, uint fillArgb)
    {
        double inner = r * 0.34;
        var path = Inv($"M {cx},{cy - r} Q {cx},{cy - inner} {cx + r},{cy} Q {cx + inner},{cy} {cx},{cy + r} Q {cx},{cy + inner} {cx - r},{cy} Q {cx - inner},{cy} {cx},{cy - r} Z");
        s.Add(new VectorPathShape(path, new VectorFill(fillArgb)));
    }

    private static void AddSoftHeart(List<VectorShape> s, double cx, double cy, uint fillArgb)
    {
        var path = Inv($"M {cx},{cy + 6.5} C {cx - 8.5},{cy + 1} {cx - 9.5},{cy - 4.8} {cx - 4.8},{cy - 7.5} C {cx - 2},{cy - 9.2} {cx},{cy - 6.5} {cx},{cy - 4.8} C {cx},{cy - 6.5} {cx + 2},{cy - 9.2} {cx + 4.8},{cy - 7.5} C {cx + 9.5},{cy - 4.8} {cx + 8.5},{cy + 1} {cx},{cy + 6.5} Z");
        s.Add(new VectorPathShape(path, new VectorFill(fillArgb)));
    }

    private static MochiPalette MakeSickPalette(MochiPalette p) => p with
    {
        BodyTop = BlendColor(p.BodyTop, 0xFFEBF7E6, 0.55),
        BodyBottom = BlendColor(p.BodyBottom, 0xFFCDE6C8, 0.55),
        RimShadow = BlendColor(p.RimShadow, 0xFFA8CCA2, 0.55)
    };

    private static uint BlendColor(uint a, uint b, double t)
    {
        byte ar = (byte)((a >> 16) & 0xFF), ag = (byte)((a >> 8) & 0xFF), ab = (byte)(a & 0xFF);
        byte br = (byte)((b >> 16) & 0xFF), bg = (byte)((b >> 8) & 0xFF), bb = (byte)(b & 0xFF);
        byte r = (byte)Math.Clamp(ar + (br - ar) * t, 0, 255);
        byte g = (byte)Math.Clamp(ag + (bg - ag) * t, 0, 255);
        byte bl = (byte)Math.Clamp(ab + (bb - ab) * t, 0, 255);
        return 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | bl;
    }

    private static string Inv(FormattableString s) => FormattableString.Invariant(s);
}
