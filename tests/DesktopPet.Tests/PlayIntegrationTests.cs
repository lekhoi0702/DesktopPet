using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class PlayIntegrationTests
{
    private readonly WorkAreaRect area = new(0,0,1920,1080);
    private readonly FakeClock clock = new(DateTimeOffset.UtcNow);
    private static PetEntity Pet(double x) => new() { PositionX=x, PositionY=1080 - DesktopWorldEngine.GetPetSize(GrowthStage.Baby), Stage=GrowthStage.Baby };

    [Fact]
    public void LadderChangesGripOnEachOfFourSteps()
    {
        var engine=new DesktopWorldEngine(clock,new PetCareService(clock));
        var p=Pet(760);
        Assert.True(engine.StartRide(Ride.Slide,[p],area));
        List<int> frames=[];
        for(int i=0;i<300;i++)
        {
            engine.Step([p],1d/60,area);
            var r=engine.GetOrCreateRuntime(p);
            if(r.Pose==RidePose.Seated)break;
            if(r.LadderFrame>0 && (frames.Count==0 || frames[^1]!=r.LadderFrame))frames.Add(r.LadderFrame);
        }
        Assert.Equal(new[]{1,2,1,2,1,2,1,2},frames);
    }

    [Fact]
    public void SeparateGamesNeverClaimSameRider()
    {
        var engine=new DesktopWorldEngine(clock,new PetCareService(clock));
        PetEntity[] pets=[Pet(600),Pet(980),Pet(1180)];
        Assert.True(engine.StartRide(Ride.Swing,pets,area));
        Assert.True(engine.StartRide(Ride.Seesaw,pets,area));
        Assert.False(engine.StartRide(Ride.Slide,pets,area));
        Assert.False(engine.Occupant(Ride.Seesaw)!.Contains(engine.Occupant(Ride.Swing)!.First));
        engine.BeginDrag(pets[0],pets,area);
        Assert.Null(engine.Occupant(Ride.Swing));
        Assert.NotNull(engine.Occupant(Ride.Seesaw));
    }

    [Fact]
    public void RepeatedMeetingAtNightTriggersSharedNap()
    {
        var engine=new DesktopWorldEngine(clock,new PetCareService(clock));
        var a=Pet(180);var b=Pet(240);
        engine.Step([a,b],.016,area);
        Assert.Equal(b.Id,a.FriendId);
        clock.Advance(TimeSpan.FromSeconds(31));
        engine.Sky=new Ambience(true,false,false,false);
        engine.Step([a,b],.016,area);
        Assert.Equal(2,a.Meetings);
        Assert.Equal(PetAnimationState.Sleep,engine.GetOrCreateRuntime(b).AnimationState);
    }

    [Fact]
    public void RainWeatherIsDisabledAndNeverOpensUmbrella()
    {
        var engine=new DesktopWorldEngine(clock,new PetCareService(clock));
        var p=Pet(200);
        engine.Sky=new Ambience(false,true,false,false);
        engine.Step([p],.016,area);
        Assert.False(engine.GetOrCreateRuntime(p).UnderUmbrella);
    }
}
