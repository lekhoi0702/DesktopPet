using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PepeMotionTests
{
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    private static string FindPepeMotionDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "DesktopPet.App", "Assets", "Sprites", "pepe", "motion");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Pepe motion sprite sheets from " + AppContext.BaseDirectory);
    }

    private static PetEntity CreatePepe(double x = 500, double? y = null, string outfitId = OutfitCatalog.DefaultOutfitId)
    {
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        return new PetEntity
        {
            Name = "Pepe",
            Species = PetSpecies.Pepe,
            Stage = GrowthStage.Adult,
            OutfitId = outfitId,
            IsAlive = true,
            PositionX = x,
            PositionY = y ?? (Area.Bottom - size)
        };
    }

    [Fact]
    public void AllTenPepeMotionSheetsExistAsValid1254Pngs()
    {
        var dir = FindPepeMotionDir();
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        string[] sheets = ["walk", "wall", "climb", "jump", "fall", "rest", "mood", "touch", "play", "splat"];

        foreach (var name in sheets)
        {
            var path = Path.Combine(dir, name + ".png");
            Assert.True(File.Exists(path), $"Missing Pepe motion sheet: {name}.png");
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 100_000, $"Pepe sheet too small: {name}.png");
            Assert.Equal(pngMagic, bytes[..8]);
            int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            Assert.Equal(1254, width);
            Assert.Equal(1254, height);
        }
    }

    [Fact]
    public void DetailedSheetAppliesOnlyToDefaultLivingNonEggPepe()
    {
        Assert.True(PepePoseResolver.UsesDetailedSheet(CreatePepe()));
        Assert.True(PepePoseResolver.UsesDetailedSheet(new PetEntity { Species = PetSpecies.Pepe, Stage = GrowthStage.Baby, IsAlive = true }));
        Assert.False(PepePoseResolver.UsesDetailedSheet(CreatePepe(outfitId: OutfitCatalog.PepeHeartShortsOutfitId)));
        Assert.False(PepePoseResolver.UsesDetailedSheet(new PetEntity { Species = PetSpecies.Pepe, Stage = GrowthStage.Egg, IsAlive = true }));
        Assert.False(PepePoseResolver.UsesDetailedSheet(new PetEntity { Species = PetSpecies.Pepe, Stage = GrowthStage.Adult, IsAlive = false }));
        Assert.False(PepePoseResolver.UsesDetailedSheet(new PetEntity { Species = PetSpecies.Frog, Stage = GrowthStage.Adult, IsAlive = true }));
    }

    [Fact]
    public void ResolverCoversAllNineSheetsAndCorePoses()
    {
        var pepe = CreatePepe();
        var seenSheets = new HashSet<PepeSheet>();
        var seenPoses = new HashSet<(PepeSheet, int)>();

        void Record(PetRuntimeState rt, double elapsed = 0, bool hover = false, bool laser = false)
        {
            var pose = PepePoseResolver.Resolve(pepe, rt, elapsed, hover, laser);
            Assert.InRange(pose.Frame, 1, 9);
            seenSheets.Add(pose.Sheet);
            seenPoses.Add((pose.Sheet, pose.Frame));
        }

        // Idle + hover + walk start + 6 walk frames + brake
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Idle }, elapsed: 0);
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Idle }, elapsed: 17);
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Idle }, hover: true);
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Walk, PepeWalkElapsed = 0.05 });
        for (int i = 0; i < 6; i++)
            Record(new PetRuntimeState { AnimationState = PetAnimationState.Walk, PepeWalkElapsed = 0.5, PepeWalkPhase = i });
        Record(new PetRuntimeState { PepeAction = PepeActivity.Braking, PepeActionDuration = 0.28, PepeActionElapsed = 0.1 });

        // Wall climb full cycle + slip + mantle
        for (double t = 0; t <= 1.85; t += 0.05)
            Record(new PetRuntimeState { ClimbSide = -1, Gesture = WindowGesture.Climb, ClimbProgress = t });
        Record(new PetRuntimeState { PepeAction = PepeActivity.WallSlip, PepeActionDuration = 0.44, PepeActionElapsed = 0.2, PepeLastClimbSide = 1 });
        for (double m = 0.05; m <= 1.0; m += 0.25)
            Record(new PetRuntimeState { ClimbSide = -1, Gesture = WindowGesture.None, PepeMantleProgress = m });

        // Jump arc + celebrate + fall + ladder + perched gestures
        for (double jt = 0; jt <= 1.0; jt += 0.15)
            Record(new PetRuntimeState { IsJumpClimbing = true, JumpDurationSeconds = 1.0, JumpElapsedSeconds = jt });
        Record(new PetRuntimeState { PepeAction = PepeActivity.LandingCelebrate, PepeActionDuration = 1.0, PepeActionElapsed = 0.1 });
        Record(new PetRuntimeState { PepeAction = PepeActivity.LandingCelebrate, PepeActionDuration = 1.0, PepeActionElapsed = 0.7 });
        Record(new PetRuntimeState { IsFalling = true, VelocityY = 200 });
        Record(new PetRuntimeState { OnRide = true, LadderFrame = 1 });
        Record(new PetRuntimeState { OnRide = true, LadderFrame = 2 });
        Record(new PetRuntimeState { IsPerchedOnWindow = true, Gesture = WindowGesture.Balance });
        Record(new PetRuntimeState { IsPerchedOnWindow = true, Gesture = WindowGesture.Peek });
        Record(new PetRuntimeState { IsPerchedOnWindow = true, Gesture = WindowGesture.Sit, PerchAge = 0.5 });

        // Trip (fall 1..9) + sleep (rest 6..8) + wake (rest 9) + sit rest (rest 2..5)
        for (double t = 0; t <= 1.0; t += 0.05)
        {
            Record(new PetRuntimeState { PepeAction = PepeActivity.Trip, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.SitRest, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.MirrorSuy, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.BallPlay, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.PetHappy, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.GreetWave, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.SulkMood, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.CryMood, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.LaughMood, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.TongueHunt, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.SnackBreak, PepeActionDuration = 1.0, PepeActionElapsed = t });
            Record(new PetRuntimeState { PepeAction = PepeActivity.WakeStretch, PepeActionDuration = 1.0, PepeActionElapsed = t });
        }

        // Sleep progression & drag progression
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Sleep, PepeSleepElapsed = 0.2 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Sleep, PepeSleepElapsed = 1.0 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Sleep, PepeSleepElapsed = 3.0 });
        Record(new PetRuntimeState { IsDragging = true, PepeDragElapsed = 0.2 });
        Record(new PetRuntimeState { IsDragging = true, PepeDragElapsed = 0.4, DragSmoothVelocityX = 50 });
        Record(new PetRuntimeState { IsDragging = true, PepeDragElapsed = 3.0 });

        Assert.Equal(9, seenSheets.Count);
        Assert.Equal(81, seenPoses.Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void PepeWalksToTallWindowEdgeCrawlHopsUpMantlesAndPerches(int side)
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(42));
        var tallWindow = new WindowPlatformRect(600, 320, 620, 760) { Id = 10, SampleMs = 1000 };
        var startX = side < 0 ? 400.0 : 1380.0;
        var pepe = CreatePepe(x: startX);
        var rt = engine.GetOrCreateRuntime(pepe);

        Assert.True(engine.TriggerPepeClimbNearestWindow(pepe, [tallWindow], [pepe], Area));

        bool sawWallClimb = false;
        bool sawWallHopPose = false;
        bool sawMantlePose = false;
        bool perched = false;

        for (int i = 0; i < 900; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area, openWindows: [tallWindow]);
            if (rt.IsClimbingEdge)
            {
                sawWallClimb = true;
                var pose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);
                if (pose.Sheet == PepeSheet.Wall && pose.Frame == 5) sawWallHopPose = true;
                if (pose.Sheet == PepeSheet.Climb && pose.Frame is 4 or 5 or 6) sawMantlePose = true;
            }
            if (rt.IsPerchedOnWindow)
            {
                perched = true;
                break;
            }
        }

        Assert.True(sawWallClimb, "Pepe should latch onto the vertical window edge.");
        Assert.True(sawWallHopPose, "Pepe should execute the upward wall-hop pose (wall 5).");
        Assert.True(sawMantlePose, "Pepe should mantle over the top corner (climb 4..6).");
        Assert.True(perched, "Pepe should finish perched on top of the tall window.");
        Assert.Equal(tallWindow.Id, rt.Support?.Id);
    }

    [Fact]
    public void PepeWallSlipFallsHitsFloorAndPlaysFallRecovery()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(5));
        var tallWindow = new WindowPlatformRect(600, 260, 620, 820) { Id = 11, SampleMs = 1000 };
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var pepe = CreatePepe(x: 600 - size, y: 500);
        var rt = engine.GetOrCreateRuntime(pepe);

        // Drop right next to left edge to grab immediately
        engine.BeginDrag(pepe);
        engine.UpdateDrag(pepe, 600 - size + 6, 500, Area);
        engine.EndDrag(pepe, Area, allPets: [pepe], openWindows: [tallWindow]);
        Assert.True(rt.IsClimbingEdge);

        // Trigger hand slip mid-climb
        Assert.True(engine.TriggerPepeInteractiveAction(pepe, PepeActivity.WallSlip, Area, [tallWindow]));
        Assert.Equal(PepeActivity.WallSlip, rt.PepeAction);
        Assert.Equal(PepeSheet.Wall, PepePoseResolver.Resolve(pepe, rt, 0).Sheet);
        Assert.Equal(9, PepePoseResolver.Resolve(pepe, rt, 0).Frame);

        bool sawFreeFall = false;
        bool sawFallRecover = false;
        double? landingY = null;
        for (int i = 0; i < 360; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area, openWindows: [tallWindow]);
            if (rt.IsFalling)
            {
                sawFreeFall = true;
                var fallPose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);
                Assert.True(fallPose.Sheet is PepeSheet.Climb or PepeSheet.Jump);
            }
            if (rt.PepeAction == PepeActivity.FallRecover && landingY is null)
            {
                sawFallRecover = true;
                landingY = pepe.PositionY;
                break;
            }
        }

        Assert.True(sawFreeFall, "WallSlip must release Pepe into free fall.");
        Assert.True(sawFallRecover, "Hard landing after WallSlip must play FallRecover (fall 4..9).");
        Assert.NotNull(landingY);
        Assert.Equal(Area.Bottom - size, landingY!.Value, precision: 1);
    }

    [Fact]
    public void PepeTripAdvancesThroughAllNineFallFramesAndRecovers()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(3));
        var pepe = CreatePepe(x: 600);
        var rt = engine.GetOrCreateRuntime(pepe);
        rt.FacingRight = true;

        Assert.True(engine.TriggerPepeInteractiveAction(pepe, PepeActivity.Trip, Area));
        var startX = pepe.PositionX;
        var seenFallFrames = new HashSet<int>();

        for (int i = 0; i < 240; i++)
        {
            if (rt.PepeAction == PepeActivity.Trip)
            {
                var pose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);
                Assert.Equal(PepeSheet.Fall, pose.Sheet);
                seenFallFrames.Add(pose.Frame);
            }
            engine.Step([pepe], 1.0 / 60.0, Area);
        }

        Assert.Equal(9, seenFallFrames.Count);
        Assert.True(pepe.PositionX > startX, "Tripping while facing right should lunge slightly forward.");
        Assert.Equal(PepeActivity.None, rt.PepeAction);
    }

    [Fact]
    public void PepeQuirkTriggersMirrorSuyWhilePreservingTearsEffect()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        var pepe = CreatePepe();
        var rt = engine.GetOrCreateRuntime(pepe);

        engine.TriggerSpeciesQuirk(pepe, rt);

        Assert.Equal("tears", rt.ActiveQuirkEffect);
        Assert.Equal(PepeActivity.MirrorSuy, rt.PepeAction);
        var pose = PepePoseResolver.Resolve(pepe, rt, 0);
        Assert.Equal(PepeSheet.Play, pose.Sheet);
        Assert.Equal(7, pose.Frame);
    }

    [Fact]
    public void PepeFrogLeapArcsAcrossDesktopAndCelebratesLanding()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(11));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var pepe = CreatePepe(x: 400, y: floorY);
        var rt = engine.GetOrCreateRuntime(pepe);

        Assert.True(engine.TriggerPepeInteractiveAction(pepe, PepeActivity.FrogLeap, Area));
        double minY = floorY;
        bool sawCelebrate = false;

        for (int i = 0; i < 120; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area);
            minY = Math.Min(minY, pepe.PositionY);
            if (rt.PepeAction == PepeActivity.LandingCelebrate) sawCelebrate = true;
        }

        Assert.True(minY < floorY - 80.0, "FrogLeap should soar well above the ground.");
        Assert.True(Math.Abs(pepe.PositionX - 400.0) > 120.0, "FrogLeap should cover meaningful horizontal distance.");
        Assert.True(sawCelebrate, "FrogLeap should finish with LandingCelebrate.");
    }

    [Fact]
    public void PepeClimbsMonitorBorderAndSpringsOffEvenWithoutFloatingWindows()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(21));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var pepe = CreatePepe(x: 180, y: floorY);
        var rt = engine.GetOrCreateRuntime(pepe);

        Assert.True(engine.TriggerPepeInteractiveAction(pepe, PepeActivity.ScreenWallClimb, Area));

        bool sawWallFrames = false;
        double minY = floorY;
        bool sawExitLeapOrFall = false;

        for (int i = 0; i < 500; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area);
            minY = Math.Min(minY, pepe.PositionY);
            if (rt.PepeAction == PepeActivity.ScreenWallClimb && rt.PepeScreenWallReachedEdge)
            {
                var pose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);
                if (pose.Sheet == PepeSheet.Wall) sawWallFrames = true;
            }
            if (sawWallFrames && (rt.PepeAction is PepeActivity.FrogLeap or PepeActivity.WallSlip || rt.IsFalling))
            {
                sawExitLeapOrFall = true;
                break;
            }
        }

        Assert.True(sawWallFrames, "Pepe should crawl-hop up the screen border with wall frames.");
        Assert.True(minY < floorY - 140.0, "Pepe should climb meaningfully up the screen border.");
        Assert.True(sawExitLeapOrFall, "Pepe should spring off the screen border or slip down.");
    }

    [Fact]
    public void PepeCursorMischiefZapsTongueWhenCursorApproaches()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(17));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var pepe = CreatePepe(x: 600);
        var rt = engine.GetOrCreateRuntime(pepe);
        rt.PepeCursorCooldown = 0;
        engine.WindowCursor = (600 + size / 2.0 + 70.0, pepe.PositionY + size / 2.0);

        engine.Step([pepe], 1.0 / 60.0, Area);

        Assert.Equal(PepeActivity.TongueHunt, rt.PepeAction);
        Assert.True(rt.FacingRight);
        Assert.False(string.IsNullOrWhiteSpace(rt.SpeechText));
    }

    [Fact]
    public void PepeWindowPerchAlignsExactBaselineAndSitsWithDanglingLegs()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
        var win = new WindowPlatformRect(300, 420, 720, 400) { Id = 42, SampleMs = 1000 };
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var pepe = CreatePepe(x: 520, y: 315);
        var rt = engine.GetOrCreateRuntime(pepe);

        engine.BeginDrag(pepe);
        engine.UpdateDrag(pepe, 520, 315, Area);
        engine.EndDrag(pepe, Area, allPets: [pepe], openWindows: [win]);

        Assert.True(rt.IsPerchedOnWindow);
        Assert.Equal(WindowGesture.Sit, rt.Gesture);
        // Pepe's grounded foot baseline (413/420) aligns precisely with win.Top.
        Assert.Equal(win.Top, pepe.PositionY + size * PepePoseResolver.FootBaselineRatio, precision: 2);

        // Sit pose uses climb 7 with the calibrated seat offset so palms & seat rest directly on win.Top.
        var pose = PepePoseResolver.Resolve(pepe, rt, elapsedSec: 0.0);
        Assert.Equal(PepeSheet.Climb, pose.Sheet);
        Assert.Equal(7, pose.Frame);
        Assert.Equal(PepePoseResolver.WindowSitOffsetYRatio, pose.OffsetYRatio, precision: 3);

        // Other species keep their original +6px overlap untouched.
        var cat = new PetEntity { Species = PetSpecies.Cat, Stage = GrowthStage.Adult, IsAlive = true };
        Assert.Equal(6.0, DesktopWorldEngine.GetWindowPerchOverlap(cat));
    }

    [Fact]
    public void PepeMantleOffsetsMatchHandAndSeatContactsMonotonically()
    {
        var pepe = CreatePepe();
        double[] progressSteps = [0.10, 0.35, 0.65, 0.90];
        var poses = progressSteps.Select(m => PepePoseResolver.Resolve(
            pepe,
            new PetRuntimeState { ClimbSide = -1, Gesture = WindowGesture.None, PepeMantleProgress = m },
            elapsedSec: 0.0)).ToArray();

        Assert.Equal([4, 5, 6, 7], poses.Select(p => p.Frame).ToArray());
        Assert.True(poses[0].OffsetYRatio > poses[1].OffsetYRatio);
        Assert.True(poses[1].OffsetYRatio > poses[2].OffsetYRatio);
        Assert.True(poses[2].OffsetYRatio > poses[3].OffsetYRatio);
        Assert.Equal(PepePoseResolver.WindowSitOffsetYRatio, poses[3].OffsetYRatio, precision: 3);
    }

    [Fact]
    public void PepeGroundWalkingStaysFlatOnGrassWithoutVerticalBobbing()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(19));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var pepe = CreatePepe(x: 640, y: floorY);
        var rt = engine.GetOrCreateRuntime(pepe);

        // Suppress special stunts so Pepe continuously walks on the grass
        rt.PepeActionCooldown = 999;
        rt.NextQuirkInSeconds = 999;
        rt.AiNextActionInSeconds = 0;

        bool sawWalk = false;
        for (int i = 0; i < 600; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area);
            if (rt.AnimationState == PetAnimationState.Walk && rt.PepeAction == PepeActivity.None)
            {
                sawWalk = true;
                Assert.Equal(floorY, pepe.PositionY, precision: 2);
                Assert.Equal(0.0, rt.VelocityY, precision: 2);
                Assert.Equal(0.0, rt.HopOffsetY, precision: 2);
            }
        }

        Assert.True(sawWalk, "Pepe should walk along the ground during autonomous roaming.");
    }

    [Fact]
    public void PepeFallingFromWindowOrWallSplatAlwaysPlaysFullFallRecover()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(23));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var win = new WindowPlatformRect(300, 360, 620, 420) { Id = 55, SampleMs = 1000 };
        var pepe = CreatePepe(x: 500, y: 245);
        var rt = engine.GetOrCreateRuntime(pepe);

        // 1. Perch on window and let perch timer expire -> Pepe drops to floor and must faceplant!
        engine.BeginDrag(pepe);
        engine.UpdateDrag(pepe, 500, 245, Area);
        engine.EndDrag(pepe, Area, allPets: [pepe], openWindows: [win]);
        Assert.True(rt.IsPerchedOnWindow);

        rt.PerchRemainingSeconds = 0.01;
        engine.Step([pepe], 0.02, Area, openWindows: [win]);
        Assert.True(rt.IsFalling);

        bool sawFallRecover = false;
        double recoverStartX = 0;
        for (int i = 0; i < 240; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area, openWindows: [win]);
            if (rt.PepeAction == PepeActivity.FallRecover)
            {
                if (!sawFallRecover)
                {
                    sawFallRecover = true;
                    recoverStartX = pepe.PositionX;
                }
                Assert.Equal(floorY, pepe.PositionY, precision: 1);
                Assert.Equal(recoverStartX, pepe.PositionX, precision: 1);
            }
            else if (sawFallRecover)
            {
                break;
            }
        }
        Assert.True(sawFallRecover, "Pepe dropping from a window onto the ground must play FallRecover.");

        // 2. Peeling off a wall splat near the floor must ALSO trigger FallRecover on impact!
        pepe.PositionX = Area.Right - size;
        pepe.PositionY = floorY - 20.0;
        rt.IsWallSplatted = true;
        rt.WallSplatSide = 1;
        rt.WallSplatDuration = 0.5;
        rt.WallSplatElapsed = 0.49;

        bool sawSplatRecover = false;
        for (int i = 0; i < 120; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area);
            if (rt.PepeAction == PepeActivity.FallRecover)
            {
                sawSplatRecover = true;
                break;
            }
        }
        Assert.True(sawSplatRecover, "Peeling off a wall splat close to the floor must still trigger FallRecover.");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void PepeWindowClimbAndMantleNeverOvershootsOutsideTitleBar(int side)
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(31));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var tallWindow = new WindowPlatformRect(600, 320, 620, 760) { Id = 77, SampleMs = 1000 };
        var startX = side < 0 ? 400.0 : 1380.0;
        var pepe = CreatePepe(x: startX);
        var rt = engine.GetOrCreateRuntime(pepe);

        Assert.True(engine.TriggerPepeClimbNearestWindow(pepe, [tallWindow], [pepe], Area));

        bool sawMantle = false;
        for (int i = 0; i < 900; i++)
        {
            engine.Step([pepe], 1.0 / 60.0, Area, openWindows: [tallWindow]);
            if (rt.IsClimbingEdge)
            {
                if (rt.PepeMantleProgress <= 0.001)
                {
                    // Vertical climb must never rise above w.Top - size * 0.05 before starting mantle.
                    Assert.True(pepe.PositionY >= tallWindow.Top - size * 0.05 - 0.5,
                        $"Pepe climbed above window top ({pepe.PositionY} < {tallWindow.Top - size * 0.05}).");
                }
                else
                {
                    sawMantle = true;
                    // Hands (approx 24..76% of sprite width) must stay strictly inside [Left, Right] throughout mantle.
                    var handsLeft = pepe.PositionX + size * 0.24;
                    var handsRight = pepe.PositionX + size * 0.76;
                    Assert.True(handsLeft >= tallWindow.Left - 0.5,
                        $"Mantle overshot left bar edge: handsLeft={handsLeft:F1} < {tallWindow.Left}");
                    Assert.True(handsRight <= tallWindow.Right + 0.5,
                        $"Mantle overshot right bar edge: handsRight={handsRight:F1} > {tallWindow.Right}");

                    if (rt.PepeMantleProgress >= 0.80)
                    {
                        Assert.InRange(pepe.PositionX, tallWindow.Left + 7.5, tallWindow.Right - size - 7.5);
                    }
                }
            }
            if (rt.IsPerchedOnWindow)
            {
                Assert.InRange(pepe.PositionX, tallWindow.Left + 7.5, tallWindow.Right - size - 7.5);
                break;
            }
        }

        Assert.True(sawMantle);
        Assert.True(rt.IsPerchedOnWindow);
    }
}
