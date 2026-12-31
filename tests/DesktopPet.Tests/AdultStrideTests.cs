using DesktopPet.Core.Services;
using Xunit;

namespace DesktopPet.Tests;

public class AdultStrideTests
{
    [Fact]
    public void FeetAlternateAndReturnToContact()
    {
        var a = AdultStride.Sample(Math.PI / 2, 160);
        var b = AdultStride.Sample(3 * Math.PI / 2, 160);
        Assert.True(a.LeftLift > 0 && a.RightLift == 0);
        Assert.True(b.RightLift > 0 && b.LeftLift == 0);
        Assert.Equal(a.LeftLift, b.RightLift, 6);
        Assert.Equal(0, AdultStride.Sample(0, 160).LeftLift);
        Assert.Equal(0, AdultStride.Sample(0, 160).RightLift);
    }

    [Theory]
    [InlineData(64)]
    [InlineData(160)]
    public void SameDistanceAtSameSpeedKeepsCadence(double speed)
    {
        double Simulate(int fps)
        {
            double phase = 0;
            for (int i = 0; i < fps; i++)
                phase = AdultStride.Advance(phase, speed / fps, speed);
            return phase;
        }
        Assert.Equal(Simulate(30), Simulate(120), 6);
        Assert.True(AdultStride.Advance(0, 1.6, 160) > AdultStride.Advance(0, 0.64, 64));
    }

    [Fact]
    public void StationaryFeetDoNotSlide()
    {
        Assert.Equal(1.2, AdultStride.Advance(1.2, 0, 0));
        Assert.Equal(default, AdultStride.Sample(1.2, 0));
    }
}
