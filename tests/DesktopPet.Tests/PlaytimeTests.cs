using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class PlaytimeTests
{
    private static readonly WorkAreaRect Area = new(0,0,1366,768);
    private readonly FakeClock clock = new(DateTimeOffset.UtcNow);
    private static readonly double BabySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
    private PetEntity Pet() => new() { Stage = GrowthStage.Baby, PositionX = 520, PositionY = Area.Bottom - BabySize, Happiness = 40 };

    [Theory]
    [InlineData(Ride.Swing)]
    [InlineData(Ride.Slide)]
    [InlineData(Ride.Seesaw)]
    public void RideCompletesAndReleasesBothSeats(Ride kind)
    {
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock));
        var a = Pet();
        var b = Pet();
        PetEntity[] pets = [a,b];
        if (kind == Ride.Seesaw) Assert.False(engine.StartRide(kind,[a],Area));
        Assert.True(engine.StartRide(kind,pets,Area));
        Assert.False(engine.StartRide(kind,pets,Area));
        for(int i=0;i<1200 && engine.CurrentRide!=null;i++){
            engine.Step(pets,1d/60,Area);
            Assert.InRange(a.PositionY,0,Area.Bottom - BabySize);
        }
        Assert.Null(engine.CurrentRide);
        Assert.True(a.Happiness > 40);
        if(kind==Ride.Seesaw) Assert.True(b.Happiness > 40);
    }

    [Fact]
    public void DragCancelsPartnerRide()
    {
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock));
        var a = Pet(); var b = Pet();
        Assert.True(engine.StartRide(Ride.Seesaw,[a,b],Area));
        engine.BeginDrag(a);
        engine.Step([a,b],.016,Area);
        Assert.Null(engine.CurrentRide);
        Assert.True(engine.GetOrCreateRuntime(a).IsDragging);
    }

    [Fact]
    public void TimeAndWeatherRespectSwitchAndSeasons()
    {
        var night = new DateTimeOffset(2026,1,1,23,0,0,TimeSpan.Zero);
        Assert.True(Ambience.At(night,SeasonThemeMode.Winter,true).Night);
        Assert.False(Ambience.At(night,SeasonThemeMode.Winter,false).Night);
        Assert.False(Ambience.At(night,SeasonThemeMode.Winter,true).Rain);
        Assert.False(Ambience.At(night,null,true).Rain);

        // Rain weather is permanently disabled across all seasons and time slots.
        foreach (var season in new[] { SeasonThemeMode.Spring, SeasonThemeMode.Summer, SeasonThemeMode.Autumn, SeasonThemeMode.Winter })
        {
            for (int slot = 0; slot < 20; slot++)
            {
                Assert.False(Ambience.At(night.AddMinutes(slot * 15), season, true).Rain);
            }
        }
    }
}
