using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using Xunit;

namespace DesktopPet.Tests;

public class SeasonMotionTests
{
    [Fact]
    public void HoverFadeUsesElapsedTime()
    {
        static double Fade(int fps)
        {
            double value = 1;
            for (int i = 0; i < fps / 10; i++)
                value = SeasonMotion.Fade(value, 0, 1.0 / fps);
            return value;
        }
        Assert.Equal(Fade(30), Fade(120), 8);
        Assert.InRange(Fade(60), 0, 0.05);
    }

    [Theory]
    [InlineData(SeasonThemeMode.Spring)]
    [InlineData(SeasonThemeMode.Summer)]
    [InlineData(SeasonThemeMode.Autumn)]
    [InlineData(SeasonThemeMode.Winter)]
    public void BranchesStayAnchoredAndMoveContinuously(SeasonThemeMode season)
    {
        var previous = SeasonMotion.Breeze(season, 0, false);
        for (int i = 1; i <= 3600; i++)
        {
            var angle = SeasonMotion.Breeze(season, i / 60d, false);
            Assert.InRange(angle, -1.75, 1.75);
            Assert.InRange(Math.Abs(angle - previous), 0, 0.08);
            previous = angle;
        }
    }
}
