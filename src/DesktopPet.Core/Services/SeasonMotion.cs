using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public static class SeasonMotion
{
    public static double Fade(double current, double target, double dt)
    {
        double rate = target < current ? 36 : 11;
        double next = target + (current - target) * Math.Exp(-rate * dt);
        return Math.Abs(next - target) < 0.004 ? target : next;
    }

    public static double Breeze(SeasonThemeMode season, double seconds, bool right)
    {
        var strength = season switch
        {
            SeasonThemeMode.Winter => 0.55,
            SeasonThemeMode.Autumn => 1.55,
            SeasonThemeMode.Summer => 1.15,
            _ => 0.95
        };
        // The wind reaches the far side a little later.
        var t = seconds - (right ? 0.83 : 0);
        return strength * (0.61 * Math.Sin(t * 1.17) +
            0.26 * Math.Sin(t * 1.91 + 0.7) + 0.13 * Math.Sin(t * 3.21 + (right ? 1.2 : 0)));
    }
}

public readonly record struct SeasonTransitionStep(
    SeasonThemeMode? DisplayedSeason,
    double Opacity,
    bool DisplayedSeasonChanged);

public sealed class SeasonTransition
{
    public const double FadeOutDurationSeconds = 0.65;
    public const double FadeInDurationSeconds = 0.85;

    private bool _initialized;
    private double _linearAlpha;

    public SeasonThemeMode? DisplayedSeason { get; private set; }
    public SeasonThemeMode? TargetSeason { get; private set; }
    public double Opacity => SmoothStep(_linearAlpha);

    public bool IsTransitioning =>
        DisplayedSeason != TargetSeason ||
        (DisplayedSeason.HasValue && _linearAlpha < 1.0);

    public SeasonTransitionStep Step(SeasonThemeMode? targetSeason, double dtSeconds)
    {
        var dt = Math.Clamp(dtSeconds, 0.0, 0.1);
        TargetSeason = targetSeason;

        if (!_initialized)
        {
            _initialized = true;
            DisplayedSeason = targetSeason;
            _linearAlpha = targetSeason.HasValue ? 1.0 : 0.0;
            return new SeasonTransitionStep(DisplayedSeason, Opacity, DisplayedSeasonChanged: targetSeason.HasValue);
        }

        if (DisplayedSeason == targetSeason)
        {
            _linearAlpha = DisplayedSeason.HasValue
                ? Math.Min(1.0, _linearAlpha + dt / FadeInDurationSeconds)
                : 0.0;
            return new SeasonTransitionStep(DisplayedSeason, Opacity, DisplayedSeasonChanged: false);
        }

        if (!DisplayedSeason.HasValue)
        {
            DisplayedSeason = targetSeason;
            _linearAlpha = Math.Min(1.0, dt / FadeInDurationSeconds);
            return new SeasonTransitionStep(DisplayedSeason, Opacity, DisplayedSeasonChanged: true);
        }

        _linearAlpha = Math.Max(0.0, _linearAlpha - dt / FadeOutDurationSeconds);
        if (_linearAlpha <= 0.0)
        {
            DisplayedSeason = targetSeason;
            _linearAlpha = 0.0;
            return new SeasonTransitionStep(DisplayedSeason, 0.0, DisplayedSeasonChanged: true);
        }

        return new SeasonTransitionStep(DisplayedSeason, Opacity, DisplayedSeasonChanged: false);
    }

    private static double SmoothStep(double t)
    {
        var x = Math.Clamp(t, 0.0, 1.0);
        return x * x * (3.0 - 2.0 * x);
    }
}

public static class ItemHoverPolicy
{
    public const double HoverMarginPx = 18.0;

    public static bool IsInteractive(
        bool autoHideEnabled,
        bool altKeyDown,
        bool isItemDragging,
        bool isContextMenuOpen) =>
        !autoHideEnabled || altKeyDown || isItemDragging || isContextMenuOpen;

    public static bool ShouldHide(
        bool autoHideEnabled,
        bool altKeyDown,
        bool isItemDragging,
        bool isContextMenuOpen,
        bool anyPetDragging,
        double? cursorX,
        double? cursorY,
        double left,
        double top,
        double width,
        double height)
    {
        if (IsInteractive(autoHideEnabled, altKeyDown, isItemDragging, isContextMenuOpen) || anyPetDragging)
            return false;
        if (!cursorX.HasValue || !cursorY.HasValue)
            return false;
        var cx = cursorX.Value;
        var cy = cursorY.Value;
        return cx >= left - HoverMarginPx && cx <= left + width + HoverMarginPx &&
               cy >= top - HoverMarginPx && cy <= top + height + HoverMarginPx;
    }
}
