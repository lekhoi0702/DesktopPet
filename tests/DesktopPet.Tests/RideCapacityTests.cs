using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class RideCapacityTests
{
    [Theory]
    [InlineData(Ride.Swing)]
    [InlineData(Ride.Slide)]
    [InlineData(Ride.Seesaw)]
    public void FullToyRejectsStackAndMovesDroppedPetClear(Ride toy)
    {
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        var engine = new DesktopWorldEngine(clock,new PetCareService(clock));
        var area = new WorkAreaRect(0,0,1920,1080);
        double adultSize = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        double half = adultSize / 2.0;
        double minClearance = 100 * PlaySession.Scale(area) + half;
        double x=PlaySession.Center(toy,area);
        var pets=Enumerable.Range(0,3).Select(i=> new PetEntity{Stage=GrowthStage.Adult,PositionX=x-half,PositionY=area.Bottom-adultSize}).ToArray();
        Assert.True(engine.StartRide(toy,pets,area));
        var original=engine.CurrentRide!;
        Assert.False(engine.StartRide(toy,pets,area,pets[2]));
        Assert.False(engine.TryStackPetOnHost(pets[2],original.First,pets));
        engine.BeginDrag(pets[2]);
        Assert.True(engine.DropOnToy(pets[2],pets,area));
        Assert.Same(original,engine.CurrentRide);
        Assert.False(original.Contains(pets[2]));
        Assert.False(engine.GetOrCreateRuntime(pets[2]).IsDragging);
        Assert.True(Math.Abs(pets[2].PositionX+half-x)>minClearance);
        for(int i=0;i<160;i++)
        {
            engine.Step(pets,1d/60,area);
            Assert.False(engine.GetOrCreateRuntime(pets[2]).OnRide);
            Assert.True(Math.Abs(pets[2].PositionX+half-x)>minClearance);
        }
    }
}
