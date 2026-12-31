using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public class PlayStabilityTests
{
    private readonly FakeClock clock = new(DateTimeOffset.UtcNow);
    private static readonly WorkAreaRect Area = new(0,0,1366,768);
    private static readonly double BabySize = DesktopWorldEngine.GetPetSize(GrowthStage.Baby);
    private static PetEntity Pet() => new() { Stage=GrowthStage.Baby,PositionX=650,PositionY=Area.Bottom - BabySize };

    [Fact]
    public void RepeatedClicksAndIrregularFramesAlwaysReleaseRiders()
    {
        var engine = new DesktopWorldEngine(clock,new PetCareService(clock));
        for(int trial=0;trial<90;trial++)
        {
            PetEntity[] pets=[Pet(),Pet()];
            engine.SyncPets(pets,Area);
            Assert.True(engine.StartRide((Ride)(trial%3),pets,Area));
            int frame=0;
            while(engine.CurrentRide != null && ++frame<1600)
            {
                Assert.False(engine.StartRide(Ride.Swing,pets,Area));
                engine.Step(pets,frame%43==0 ? .1 : 1d/(30+trial),Area);
                foreach(var p in pets)
                {
                    Assert.InRange(p.PositionX,0,Area.Width-BabySize);
                    Assert.InRange(p.PositionY,0,Area.Height-BabySize);
                }
            }
            Assert.Null(engine.CurrentRide);
            Assert.All(pets,p=>Assert.False(engine.GetOrCreateRuntime(p).OnRide));
        }
    }

    [Theory]
    [InlineData("delete")]
    [InlineData("hide")]
    [InlineData("laser")]
    [InlineData("sick")]
    public void InterruptionMidRideReleasesOtherPet(string action)
    {
        var engine=new DesktopWorldEngine(clock,new PetCareService(clock));
        var pets=new List<PetEntity>{Pet(),Pet()};
        Assert.True(engine.StartRide(Ride.Seesaw,pets,Area));
        for(int i=0;i<180;i++)engine.Step(pets,1d/60,Area);
        Assert.NotNull(engine.CurrentRide);
        switch(action)
        {
            case "delete": pets.RemoveAt(1); engine.SyncPets(pets,Area); break;
            case "hide": engine.UpdateLeisure(pets,Area,.016,false); break;
            case "laser": engine.SetLaserActive(true); break;
            case "sick": pets[1].IsSick=true; break;
        }
        engine.Step(pets,.016,Area);
        Assert.Null(engine.CurrentRide);
        Assert.False(engine.GetOrCreateRuntime(pets[0]).OnRide);
    }

    [Fact]
    public void DropSelectsTheDraggedPet()
    {
        var engine = new DesktopWorldEngine(clock,new PetCareService(clock));
        PetEntity[] pets=[Pet(),Pet()];
        engine.BeginDrag(pets[1]);
        Assert.True(engine.DropOnToy(pets[1],pets,Area));
        Assert.Equal(Ride.Slide,engine.CurrentRide!.Kind);
        Assert.Same(pets[1],engine.CurrentRide.First);
    }

    [Fact]
    public void OldSaveRetainsPetAndPersistsNewSettings()
    {
        string path=Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".json");
        try
        {
            var id=Guid.NewGuid();
            File.WriteAllText(path,$$$"""{"pets":[{"id":"{{{id}}}","name":"Mochi","exp":520,"stage":"adult"}],"settings":{}}""");
            var repo=new JsonStateRepository(path);
            var s=repo.Load().State;
            Assert.False(s.Settings.PlaygroundVisible);
            Assert.True(s.Settings.WeatherEnabled);
            Assert.Equal(520,s.Pets.Single().Exp);
            s.Settings.PlaygroundVisible=true;
            s.Settings.WeatherEnabled=false;
            repo.Save(s);
            var loaded=repo.Load().State;
            Assert.Equal(id,loaded.Pets.Single().Id);
            Assert.True(loaded.Settings.PlaygroundVisible);
            Assert.False(loaded.Settings.WeatherEnabled);
        }
        finally { File.Delete(path);File.Delete(path+".bak"); }
    }
}

