using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class ThrowPhysicsTests
{
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    private static PetEntity CreatePepe(double x = 300, double y = 600) => new()
    {
        Name = "Pepe",
        Species = PetSpecies.Pepe,
        Stage = GrowthStage.Adult,
        IsAlive = true,
        PositionX = x,
        PositionY = y
    };

    [Fact]
    public void FastFlickLaunchesPepeAcrossScreenAndBackFromRightWall()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 11, 40, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        var pepe = CreatePepe(x: 300, y: 500);
        var rt = engine.GetOrCreateRuntime(pepe);

        engine.BeginDrag(pepe);
        for (int i = 1; i <= 4; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.UpdateDrag(pepe, 300 + i * 32, 500 - i * 8, Area); // ~2000 px/s right & slightly up!
        }
        engine.EndDrag(pepe, Area);

        Assert.True(rt.IsThrown, "Fast flick must launch pet in ballistic throw.");
        Assert.True(rt.VelocityX > 1200, $"Expected fast rightward throw velocity, got {rt.VelocityX}");

        bool sawAirFlight = false;
        bool sawWallSplat = false;
        var frames = new List<int>();
        double splatYStart = 0;
        bool rebounded = false;
        bool recovered = false;

        for (int i = 0; i < 300; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe], 1.0 / 60.0, Area);
            if (rt.PepeAction == PepeActivity.FallRecover)
            {
                recovered = true;
                Assert.False(rt.IsWallRebound);
                break;
            }
            if (rt.IsThrown)
            {
                if (sawWallSplat && rt.VelocityX < 0 && pepe.PositionX < Area.Right - 400)
                    rebounded = true;
                sawAirFlight = true;
                var airPose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);
                Assert.True(airPose.Sheet is PepeSheet.Fall or PepeSheet.Climb);
            }
            if (rt.IsWallSplatted)
            {
                if (!sawWallSplat)
                {
                    sawWallSplat = true;
                    splatYStart = pepe.PositionY;
                }
                Assert.Equal(splatYStart, pepe.PositionY);
                var splatPose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);
                Assert.Equal(PepeSheet.Splat, splatPose.Sheet);
                Assert.True(splatPose.FlipHorizontal);
                if (frames.LastOrDefault() != splatPose.Frame) frames.Add(splatPose.Frame);
            }
        }

        Assert.True(sawAirFlight, "Pepe should fly through the air across the screen.");
        Assert.True(sawWallSplat);
        Assert.Equal(new[] { 1, 2, 3, 9 }, frames);
        Assert.True(rebounded);
        Assert.True(recovered);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(1, false)]
    [InlineData(-1, true)]
    [InlineData(1, true)]
    public void WallReboundMovesAwayEvenAtFloorLevel(int side, bool skid)
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var edge = side < 0 ? Area.Left : Area.Right - size;
        var pepe = CreatePepe(edge - side * 5, Area.Bottom - size);
        var rt = engine.GetOrCreateRuntime(pepe);
        rt.IsFloorSkidding = skid;
        rt.IsThrown = rt.IsFalling = !skid;
        rt.VelocityX = side * 1200;
        for (int i = 0; i < 8; i++)
            engine.Step([pepe], 1.0 / 30, Area);

        Assert.True(rt.IsThrown && rt.IsWallRebound);
        Assert.True(rt.VelocityX * side < 0 && rt.VelocityY < 0);
        Assert.True((pepe.PositionX - edge) * side < -15);
        Assert.True(pepe.PositionY < Area.Bottom - size - 6);
        Assert.True(rt.ThrowSpinDegrees * side < 0);
    }

    [Fact]
    public void LeftWallKeepsAllNineDrawingsFacingLeft()
    {
        var pepe = CreatePepe();
        var rt = new PetRuntimeState { IsWallSplatted = true, WallSplatSide = -1, WallSplatDuration = 0.95 };
        var frames = new List<int>();
        for (int tick = 0; tick < 28; tick++)
        {
            rt.WallSplatElapsed = tick / 30.0;
            var pose = PepePoseResolver.Resolve(pepe, rt, rt.WallSplatElapsed);
            Assert.Equal(PepeSheet.Splat, pose.Sheet);
            Assert.False(pose.FlipHorizontal);
            Assert.True(pose.HideShadow);
            if (frames.LastOrDefault() != pose.Frame) frames.Add(pose.Frame);
        }
        Assert.Equal(Enumerable.Range(1, 9), frames);
    }

    [Theory]
    [InlineData(600, 2, 30)]
    [InlineData(600, 2, 120)]
    [InlineData(1500, 3, 30)]
    [InlineData(1500, 3, 60)]
    [InlineData(1500, 3, 120)]
    public void FloorImpactsCompressThenReboundWithDecreasingHeight(int speed, int count, int fps)
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
        var floor = Area.Bottom - DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var pepe = CreatePepe(750, floor - 100);
        var rt = engine.GetOrCreateRuntime(pepe);
        rt.IsThrown = rt.IsFalling = true;
        rt.VelocityY = speed;
        rt.VelocityX = -100;
        var peaks = new List<double>();
        var frames = new HashSet<int>();
        var dt = 1.0 / fps;
        for (int i = 0; i < fps * 4 && rt.IsThrown; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step([pepe], dt, Area);
            if (rt.ThrowBounces == 0) continue;
            var pose = PepePoseResolver.Resolve(pepe, rt, i * dt);
            Assert.Equal(PepeSheet.Fall, pose.Sheet);
            frames.Add(pose.Frame);
            if (rt.ThrowBounces > peaks.Count)
            {
                Assert.Equal(floor, pepe.PositionY);
                Assert.Equal(4, pose.Frame);
                Assert.True(pose.ScaleYOverride < 1 && pose.ScaleXOverride > 1);
                peaks.Add(0);
            }
            peaks[^1] = Math.Max(peaks[^1], floor - pepe.PositionY);
        }
        Assert.Equal(count, peaks.Count);
        Assert.True(peaks[^1] > 0);
        for (int i = 1; i < count; i++) Assert.True(peaks[i] < peaks[i - 1]);
        Assert.True(frames.SetEquals([3, 4, 5]));
        Assert.Equal(PepeActivity.FallRecover, rt.PepeAction);
        Assert.Equal(0, rt.BounceLaunchSpeed);
    }

    [Fact]
    public void LowDownwardThrowBouncesAndSkidsAcrossFloor()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 11, 40, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var pepe = CreatePepe(x: 200, y: floorY - 120);
        var rt = engine.GetOrCreateRuntime(pepe);

        engine.BeginDrag(pepe);
        for (int i = 1; i <= 3; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.UpdateDrag(pepe, 200 + i * 16, floorY - 120 + i * 12, Area); // ~1000 px/s right & down
        }
        engine.EndDrag(pepe, Area);

        Assert.True(rt.IsThrown);
        bool sawBounce = false;
        bool sawSkid = false;
        bool sawRecover = false;

        for (int i = 0; i < 240; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe], 1.0 / 60.0, Area);
            if (rt.ThrowBounces > 0) sawBounce = true;
            if (rt.IsFloorSkidding) sawSkid = true;
            if (rt.PepeAction == PepeActivity.FallRecover)
            {
                sawRecover = true;
                break;
            }
        }

        Assert.True(sawBounce, "Hard downward throw should bounce on impact.");
        Assert.True(sawSkid, "After bouncing with horizontal momentum, Pepe should skid face-down across the floor.");
        Assert.True(sawRecover, "After skidding to a halt, Pepe should play FallRecover.");
    }

    [Fact]
    public void HoldingStillBeforeReleaseDoesNotTriggerThrow()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 11, 40, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(4));
        var pepe = CreatePepe(x: 400, y: 500);
        var rt = engine.GetOrCreateRuntime(pepe);

        engine.BeginDrag(pepe);
        clock.Advance(TimeSpan.FromMilliseconds(16));
        engine.UpdateDrag(pepe, 460, 500, Area);
        clock.Advance(TimeSpan.FromMilliseconds(150)); // User paused gently before letting go
        engine.EndDrag(pepe, Area);

        Assert.False(rt.IsThrown);
        Assert.True(rt.IsFalling);
        Assert.Equal(0, rt.VelocityX);
    }

    [Fact]
    public void FastThrowSlamsIntoOpenWindowSideEdge()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 11, 40, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(12));
        var tallWin = new WindowPlatformRect(1100, 180, 500, 760) { Id = 22, SampleMs = 1000 };
        var pepe = CreatePepe(x: 400, y: 460);
        var rt = engine.GetOrCreateRuntime(pepe);

        engine.BeginDrag(pepe);
        for (int i = 1; i <= 4; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.UpdateDrag(pepe, 400 + i * 26, 460 - i * 4, Area);
        }
        engine.EndDrag(pepe, Area, openWindows: [tallWin]);

        bool splattedOnWindow = false;
        for (int i = 0; i < 120; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe], 1.0 / 60.0, Area, openWindows: [tallWin]);
            if (rt.IsWallSplatted && pepe.PositionX < 1100)
            {
                splattedOnWindow = true;
                continue;
            }
            if (splattedOnWindow && rt.IsThrown && rt.VelocityX < 0 && pepe.PositionX < 900)
                return;
        }

        Assert.Fail("Pepe should compress against the window edge and fly back to the left.");
    }
}
