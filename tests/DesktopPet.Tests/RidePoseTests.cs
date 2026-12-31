using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class RidePoseTests
{
    [Theory]
    [InlineData(GrowthStage.Baby)]
    [InlineData(GrowthStage.Teen)]
    [InlineData(GrowthStage.Adult)]
    public void SlideHasSeparateSeatedDescentAndLandingFrames(GrowthStage stage)
    {
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        var engine = new DesktopWorldEngine(clock,new PetCareService(clock));
        var area = new WorkAreaRect(0,0,1280,720);
        var p = new PetEntity { Stage=stage,PositionX=500,PositionY=570 };
        var state = engine.GetOrCreateRuntime(p);
        Assert.True(engine.StartRide(Ride.Slide,[p],area));
        var poses = new List<RidePose>();
        double x=0, y=0;
        for(int i=0;i<900 && engine.CurrentRide!=null;i++)
        {
            engine.Step([p],1d/60,area);
            if(poses.Count==0 || poses[^1]!=state.Pose) poses.Add(state.Pose);
            if (state.Pose == RidePose.Sliding)
            {
                Assert.True(p.PositionX >= x && p.PositionY >= y-0.001);
                (x,y)=(p.PositionX,p.PositionY);
            }
        }
        Assert.Equal(new[]{RidePose.None,RidePose.Seated,RidePose.Sliding,RidePose.Landing,RidePose.None},poses);
        Assert.Null(engine.CurrentRide);
    }
}
