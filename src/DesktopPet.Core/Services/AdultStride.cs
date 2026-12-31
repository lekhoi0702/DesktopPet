namespace DesktopPet.Core.Services;

public readonly record struct AdultStride(double Reach, double LeftLift, double RightLift,
    double Rise, double Lean)
{
    // One full cycle is two steps. Lengthen the stride when chasing.
    private static double Run(double speed) => Math.Clamp((speed - 60) / 105, 0, 1);
    private static double CycleLength(double speed) => 48 + 24 * Run(speed);

    public static double Advance(double phase, double distance, double speed) =>
        (phase + Math.Tau * distance / CycleLength(speed)) % Math.Tau;

    public static AdultStride Sample(double phase, double speed)
    {
        if (speed <= 0) return default;
        var weight = Math.Clamp(speed / 40, 0, 1);
        var run = Run(speed);
        var swing = Math.Sin(phase);
        var lift = weight * (4 + 2.5 * run) * swing * swing;
        // A nearly linear support phase keeps the planted paw still on the desktop.
        var reach = weight * CycleLength(speed) / Math.Tau * Math.Asin(0.76 * Math.Cos(phase));
        return new(reach, swing > 0 ? lift : 0, swing < 0 ? lift : 0,
            weight * ((3 + 1.5 * run) * swing * swing - 2),
            weight * (1.2 + 2.4 * run + 1.6 * swing));
    }
}


