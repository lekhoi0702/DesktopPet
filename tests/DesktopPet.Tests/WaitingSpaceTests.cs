using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class WaitingSpaceTests
{
    [Theory]
    [InlineData(Ride.Swing)]
    [InlineData(Ride.Slide)]
    [InlineData(Ride.Seesaw)]
    public void RepeatedDropsLeaveSeparateFootprints(Ride toy)
    {
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock));
        var area = new WorkAreaRect(0, 0, 1920, 1080);
        var adultSize = DesktopWorldEngine.GetPetSize(GrowthStage.Adult);
        var half = adultSize / 2.0;
        var minClearance = 100 * PlaySession.Scale(area) + half;
        var center = PlaySession.Center(toy, area);
        var pets = Enumerable.Range(0, 7).Select(_ => new PetEntity
            { Stage = GrowthStage.Adult, PositionX = center - half, PositionY = area.Bottom - adultSize }).ToArray();
        Assert.True(engine.StartRide(toy, pets, area));
        for (int i = 2; i < pets.Length; i++)
        {
            engine.BeginDrag(pets[i]);
            Assert.True(engine.DropOnToy(pets[i], pets, area));
            Assert.True(Math.Abs(pets[i].PositionX + half - center) > minClearance);
            for (int j = 2; j < i; j++)
                Assert.True(Math.Abs(pets[i].PositionX - pets[j].PositionX) >= adultSize);
        }
    }
}
