using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class HazenAndRicochetTests
{
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    private static string FindSpritesRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "DesktopPet.App", "Assets", "Sprites");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Assets/Sprites from " + AppContext.BaseDirectory);
    }

    [Fact]
    public void All27HazenPoseSpritesExistAsValid256Pngs()
    {
        var posesDir = Path.Combine(FindSpritesRoot(), "hazen", "poses");
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        string[] expectedFiles =
        [
            "front", "three_quarter", "side", "back",
            "smirk", "cry", "pout", "drool", "laugh", "angry", "shock", "exhausted_sit",
            "walk_a", "walk_b", "run", "dragged", "fall_air", "splat_wall", "fall_flat", "sit_ledge", "sleep",
            "eat", "climb_a", "climb_b", "jump_up", "wave", "pet_bliss"
        ];

        Assert.Equal(Enum.GetValues<HazenPose>().Length, expectedFiles.Length);

        foreach (var name in expectedFiles)
        {
            var path = Path.Combine(posesDir, name + ".png");
            Assert.True(File.Exists(path), $"Missing Hazen pose sprite: {name}.png");
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 1000, $"Corrupt/empty Hazen pose sprite: {name}.png");
            Assert.Equal(pngMagic, bytes[..8]);
            int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            Assert.Equal(256, width);
            Assert.Equal(256, height);
        }
    }

    [Fact]
    public void HazenSpawnsPersistsTriggersActivitiesAndResolvesEveryState()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 13, 50, 0, TimeSpan.Zero));
        var roster = new PetRosterService(clock);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(5));
        var state = new AppState();

        var adopt = roster.Adopt(state, "Hazen", PetSpecies.Hazen, Area);
        Assert.True(adopt.Succeeded);
        var hazen = adopt.Pet!;
        Assert.Equal(112.0, DesktopWorldEngine.GetPetSize(hazen));
        Assert.Equal(Area.Bottom - 112.0, hazen.PositionY);
        Assert.True(HazenPoseResolver.UsesDetailedSheet(hazen));

        var rt = engine.GetOrCreateRuntime(hazen);
        Assert.Equal(HazenPose.Front, HazenPoseResolver.Resolve(hazen, rt, 0).Pose);

        foreach (var act in Enum.GetValues<HazenActivity>().Where(a => a != HazenActivity.None && a != HazenActivity.FallRecover))
        {
            Assert.True(engine.TriggerHazenManualAction(hazen, act));
            var resolved = HazenPoseResolver.Resolve(hazen, rt, 0.2);
            Assert.NotEqual(HazenPose.Back, resolved.Pose);
        }

        // Verify save & reload preserves Hazen cleanly without touching Pepe
        var tempPath = Path.Combine(Path.GetTempPath(), $"hazen_test_{Guid.NewGuid():N}.json");
        try
        {
            var repo = new JsonStateRepository(tempPath);
            roster.Adopt(state, "Pepe", PetSpecies.Pepe, Area);
            repo.Save(state);
            var loaded = repo.Load().State;
            Assert.Equal(2, loaded.Pets.Count);
            Assert.Contains(loaded.Pets, p => p.Species == PetSpecies.Hazen && p.Name == "Hazen");
            Assert.Contains(loaded.Pets, p => p.Species == PetSpecies.Pepe && p.Name == "Pepe");
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Theory]
    [InlineData(PetSpecies.Pepe, 60)]
    [InlineData(PetSpecies.Hazen, 60)]
    [InlineData(PetSpecies.Pepe, 30)]
    [InlineData(PetSpecies.Hazen, 120)]
    public void ThrowingBetweenTwoWindowsRicochetsContinuouslyBackAndForth(PetSpecies species, int fps)
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 13, 55, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(11));
        var size = DesktopWorldEngine.GetPetSize(species, GrowthStage.Adult);

        // Two tall side-by-side windows (including top == 0 snapped windows with HasSolidWalls = true!)
        // Left window occupies [0..460], right window occupies [880..1500] -> 420px vertical corridor between them!
        var leftWin = new WindowPlatformRect(0, 0, 460, 980) { Id = 101, SampleMs = 1000, OccluderOnly = true, HasSolidWalls = true };
        var rightWin = new WindowPlatformRect(880, 0, 620, 980) { Id = 102, SampleMs = 1000, OccluderOnly = true, HasSolidWalls = true };
        WindowPlatformRect[] windows = [leftWin, rightWin];

        var pet = new PetEntity
        {
            Name = species.ToString(),
            Species = species,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 560,
            PositionY = 260
        };
        var rt = engine.GetOrCreateRuntime(pet);

        // Fast flick to the right inside the corridor between the two windows
        engine.BeginDrag(pet);
        for (int i = 1; i <= 4; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.UpdateDrag(pet, 560 + i * 32, 260 - i * 4, Area);
        }
        engine.EndDrag(pet, Area, openWindows: windows);
        Assert.True(rt.IsThrown);

        var hitSides = new List<int>();
        var hitSpeeds = new List<double>();
        var dt = 1.0 / fps;
        bool wasSplatted = false;

        for (int i = 0; i < fps * 8; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step([pet], dt, Area, openWindows: windows);

            if (rt.IsWallSplatted && !wasSplatted)
            {
                wasSplatted = true;
                hitSides.Add(rt.WallSplatSide);
                hitSpeeds.Add(rt.WallSplatImpactSpeed);
                // Ensure the pet stays strictly inside the corridor between leftWin.Right and rightWin.Left
                Assert.InRange(pet.PositionX, leftWin.Right - 1.0, rightWin.Left - size + 1.0);
            }
            else if (!rt.IsWallSplatted)
            {
                wasSplatted = false;
            }

            if (species == PetSpecies.Pepe && rt.PepeAction == PepeActivity.FallRecover) break;
            if (species == PetSpecies.Hazen && rt.HazenAction == HazenActivity.FallRecover) break;
        }

        // Must bounce back and forth continuously at least 3 times between the two windows!
        Assert.True(hitSides.Count >= 3, $"Expected >= 3 back-and-forth bounces for {species} at {fps} FPS, got {hitSides.Count}");

        // Consecutive bounces must strictly alternate between right wall (+1) and left wall (-1)!
        for (int i = 1; i < hitSides.Count; i++)
        {
            Assert.Equal(-hitSides[i - 1], hitSides[i]);
            // Realistic energy loss: each subsequent wall impact speed must be lower than the previous one
            Assert.True(hitSpeeds[i] < hitSpeeds[i - 1],
                $"Expected realistic energy loss on bounce {i + 1}: {hitSpeeds[i]:0.0} < {hitSpeeds[i - 1]:0.0}");
        }
    }

    [Fact]
    public void PepeKeepsWalkingAnimationAllTheWayToScreenWallBeforeClimbing()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 14, 0, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(3));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, GrowthStage.Adult);
        var floorY = Area.Bottom - size;

        var pepe = new PetEntity
        {
            Name = "Pepe",
            Species = PetSpecies.Pepe,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 900,
            PositionY = floorY
        };

        Assert.True(engine.TriggerPepeInteractiveAction(pepe, PepeActivity.ScreenWallClimb, Area));
        var rt = engine.GetOrCreateRuntime(pepe);

        var walkFramesDuringApproach = new HashSet<int>();
        bool reachedEdge = false;
        bool climbedUp = false;

        for (int i = 0; i < 600; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe], 1.0 / 60.0, Area);
            var pose = PepePoseResolver.Resolve(pepe, rt, i / 60.0);

            if (rt.PepeAction == PepeActivity.ScreenWallClimb && !rt.PepeScreenWallReachedEdge)
            {
                Assert.Equal(PepeSheet.Walk, pose.Sheet);
                walkFramesDuringApproach.Add(pose.Frame);
            }
            else if (rt.PepeAction == PepeActivity.ScreenWallClimb && rt.PepeScreenWallReachedEdge)
            {
                reachedEdge = true;
                if (pepe.PositionY < floorY - 30.0)
                {
                    climbedUp = true;
                    break;
                }
            }
        }

        // Must cycle through the full walking stride (frames 3..8), NEVER stuck frozen on Walk frame 2!
        Assert.True(walkFramesDuringApproach.Count >= 5,
            $"Pepe lost walking animation while approaching screen wall! Seen frames: [{string.Join(", ", walkFramesDuringApproach)}]");
        Assert.Contains(3, walkFramesDuringApproach);
        Assert.Contains(6, walkFramesDuringApproach);
        Assert.True(reachedEdge, "Pepe should reach the screen edge.");
        Assert.True(climbedUp, "Pepe should actually climb up after walking to the screen edge.");
    }

    [Fact]
    public void AllHazenV2WalkAndRootSpritesAreValid256PngsAndColorUnified()
    {
        var hazenRoot = Path.Combine(FindSpritesRoot(), "hazen");
        var walkDir = Path.Combine(hazenRoot, "walk");
        var posesDir = Path.Combine(hazenRoot, "poses");
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        for (int i = 0; i < HazenPoseResolver.WalkFrameCount; i++)
        {
            var path = Path.Combine(walkDir, $"{i:00}.png");
            Assert.True(File.Exists(path), $"Missing Hazen walk frame: {i:00}.png");
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 1000, $"Empty/corrupt Hazen walk frame: {i:00}.png");
            Assert.Equal(pngMagic, bytes[..8]);
            int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            Assert.Equal(256, width);
            Assert.Equal(256, height);
        }

        (string RootName, string PoseName)[] rootMap =
        [
            ("idle", "front"),
            ("happy", "laugh"),
            ("hurt", "fall_flat"),
            ("sleep", "sleep"),
            ("dragged", "dragged"),
            ("walk", "walk_a")
        ];
        foreach (var (rootName, poseName) in rootMap)
        {
            var rootBytes = File.ReadAllBytes(Path.Combine(hazenRoot, rootName + ".png"));
            var poseBytes = File.ReadAllBytes(Path.Combine(posesDir, poseName + ".png"));
            Assert.Equal(poseBytes, rootBytes);
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void HazenWalkCycleLoops12FramesAt084SecondsWithoutYBounceOrRotation(int fps)
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 14, 15, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, GrowthStage.Adult);
        var floorY = Area.Bottom - size;

        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 1200,
            PositionY = floorY
        };
        var rt = engine.GetOrCreateRuntime(hazen);
        rt.FacingRight = false;
        rt.VelocityX = -DesktopWorldEngine.WalkSpeedPxPerSec;
        rt.TargetVelocityX = -DesktopWorldEngine.WalkSpeedPxPerSec;
        rt.AnimationState = PetAnimationState.Walk;
        rt.AiNextActionInSeconds = 10.0;
        rt.HazenActionCooldown = 10.0;

        var dt = 1.0 / fps;
        var seenFrames = new List<int>();
        int? lastFrame = null;
        double wrappedAtSeconds = -1.0;

        // Walk LEFT for 1.2s at normal 64 px/s
        for (int i = 0; i < (int)(fps * 1.2); i++)
        {
            rt.TargetVelocityX = -DesktopWorldEngine.WalkSpeedPxPerSec;
            rt.VelocityX = -DesktopWorldEngine.WalkSpeedPxPerSec;
            rt.AiNextActionInSeconds = 10.0;
            clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step([hazen], dt, Area);

            var spec = HazenPoseResolver.Resolve(hazen, rt, (i + 1) * dt);
            Assert.True(spec.WalkFrame.HasValue, "Normal walking must resolve to a 12-frame walk index.");
            int frame = spec.WalkFrame!.Value;
            Assert.InRange(frame, 0, 11);
            Assert.False(spec.FlipHorizontal, "Left-facing walk sprites must NOT be flipped when walking left.");
            Assert.Equal(0.0, spec.OffsetYRatio);
            Assert.Equal(0.0, spec.ExtraTiltDegrees);
            Assert.Equal(1.0, spec.ScaleXOverride);
            Assert.Equal(1.0, spec.ScaleYOverride);
            Assert.Equal(0.0, rt.HopOffsetY);
            Assert.Equal(floorY, hazen.PositionY, precision: 4);

            if (lastFrame != frame)
            {
                if (lastFrame == 11 && frame == 0 && wrappedAtSeconds < 0)
                {
                    wrappedAtSeconds = (i + 1) * dt;
                }
                seenFrames.Add(frame);
                lastFrame = frame;
            }
        }

        // Must visit every single frame 0..11 sequentially and wrap 11 -> 0 at ~0.84 s
        for (int f = 0; f < 12; f++)
        {
            Assert.Contains(f, seenFrames);
        }
        Assert.InRange(wrappedAtSeconds, HazenPoseResolver.WalkCycleSeconds - 0.06, HazenPoseResolver.WalkCycleSeconds + 0.06);

        // Phase must be preserved across an idle pause, then flip horizontally when walking right
        double phaseBeforePause = rt.HazenWalkPhase;
        rt.TargetVelocityX = 0;
        rt.VelocityX = 0;
        rt.AnimationState = PetAnimationState.Idle;
        clock.Advance(TimeSpan.FromSeconds(dt));
        engine.Step([hazen], dt, Area);
        Assert.Equal(phaseBeforePause, rt.HazenWalkPhase, precision: 6);

        rt.TargetVelocityX = DesktopWorldEngine.WalkSpeedPxPerSec;
        rt.VelocityX = DesktopWorldEngine.WalkSpeedPxPerSec;
        rt.FacingRight = true;
        rt.AnimationState = PetAnimationState.Walk;
        clock.Advance(TimeSpan.FromSeconds(dt));
        engine.Step([hazen], dt, Area);
        var rightSpec = HazenPoseResolver.Resolve(hazen, rt, 1.5);
        Assert.True(rightSpec.WalkFrame.HasValue);
        Assert.True(rightSpec.FlipHorizontal, "Walking right must flip the full 256×256 walk frame horizontally.");
        Assert.Equal(0.0, rightSpec.ExtraTiltDegrees);
        Assert.Equal(0.0, rightSpec.OffsetYRatio);
        Assert.True(rt.HazenWalkPhase != phaseBeforePause);
    }

    [Fact]
    public void HazenWalks12FrameCycleOnWindowLedgeWithExactAnchorAndNoBounce()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 14, 20, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(13));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var win = new WindowPlatformRect(200, 420, 1200, 500) { Id = 201, SampleMs = 1000 };
        WindowPlatformRect[] windows = [win];

        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 320,
            PositionY = DesktopWorldEngine.GetWindowPerchY(
                new PetEntity { Species = PetSpecies.Hazen, Stage = GrowthStage.Adult, IsAlive = true },
                win.Top, Area, floorY)
        };
        var rt = engine.GetOrCreateRuntime(hazen);
        rt.IsPerchedOnWindow = true;
        rt.Support = win;
        rt.PerchWindowLeft = win.Left;
        rt.PerchWindowRight = win.Right;
        rt.PerchWindowTop = win.Top;
        rt.PerchRemainingSeconds = 20.0;
        rt.Gesture = WindowGesture.None;
        rt.GestureSeconds = 0;
        rt.PerchAge = 2.0;
        rt.AiNextActionInSeconds = 10.0;
        rt.VelocityX = 54.0;
        rt.TargetVelocityX = 54.0;
        rt.FacingRight = true;
        rt.AnimationState = PetAnimationState.Walk;

        var seenWalkFrames = new HashSet<int>();
        var expectedPerchY = win.Top - size + size * (1.0 - 250.0 / 256.0);

        for (int i = 0; i < 110; i++)
        {
            rt.AiNextActionInSeconds = 10.0;
            rt.GestureSeconds = 0;
            rt.TargetVelocityX = 54.0;
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([hazen], 1.0 / 60.0, Area, openWindows: windows);

            var spec = HazenPoseResolver.Resolve(hazen, rt, i / 60.0);
            Assert.True(spec.WalkFrame.HasValue);
            Assert.True(spec.HideShadow);
            Assert.True(spec.FlipHorizontal);
            Assert.Equal(0.0, spec.OffsetYRatio);
            Assert.Equal(0.0, spec.ExtraTiltDegrees);
            Assert.Equal(0.0, rt.HopOffsetY);
            Assert.Equal(expectedPerchY, hazen.PositionY, precision: 4);
            seenWalkFrames.Add(spec.WalkFrame!.Value);
        }

        Assert.Equal(12, seenWalkFrames.Count);

        // Verify sitting on window ledge uses exact seat contact line (y=219 vs y=250)
        rt.AnimationState = PetAnimationState.Idle;
        rt.Gesture = WindowGesture.Sit;
        var sitSpec = HazenPoseResolver.Resolve(hazen, rt, 2.0);
        Assert.Equal(HazenPose.SitLedge, sitSpec.Pose);
        Assert.Null(sitSpec.WalkFrame);
        Assert.Equal(31.0 / 256.0, sitSpec.OffsetYRatio, precision: 5);

        // Verify running branch remains distinct (laser/high speed uses Run/WalkB, not 12-frame walk)
        rt.IsPerchedOnWindow = false;
        rt.AnimationState = PetAnimationState.Walk;
        rt.VelocityX = 160.0;
        var runSpec = HazenPoseResolver.Resolve(hazen, rt, 2.1, laserActive: true);
        Assert.Null(runSpec.WalkFrame);
        Assert.True(runSpec.Pose is HazenPose.Run or HazenPose.WalkB);
    }

    [Fact]
    public void All90HazenV3FrameSpritesExistAsValid256Pngs()
    {
        var framesRoot = Path.Combine(FindSpritesRoot(), "hazen", "frames");
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        string[] groups = ["walk", "wall", "climb", "jump", "fall", "splat", "rest", "mood", "touch", "play"];

        int count = 0;
        foreach (var group in groups)
        {
            for (int f = 1; f <= 9; f++)
            {
                var path = Path.Combine(framesRoot, group, $"{f:00}.png");
                Assert.True(File.Exists(path), $"Missing Hazen V3 frame: {group}/{f:00}.png");
                var bytes = File.ReadAllBytes(path);
                Assert.True(bytes.Length > 1000, $"Empty/corrupt Hazen V3 frame: {group}/{f:00}.png");
                Assert.Equal(pngMagic, bytes[..8]);
                int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
                int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
                Assert.Equal(256, width);
                Assert.Equal(256, height);
                count++;
            }
        }

        Assert.Equal(90, count);
    }

    [Fact]
    public void HazenResolverCoversAllTenSheetsAndCorePoses()
    {
        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 500,
            PositionY = Area.Bottom - 112.0
        };
        var seenSheets = new HashSet<HazenSheet>();
        var seenPoses = new HashSet<(HazenSheet, int)>();

        void Record(PetRuntimeState rt, double elapsed = 0, bool hover = false, bool laser = false)
        {
            var pose = HazenPoseResolver.Resolve(hazen, rt, elapsed, hover, laser);
            Assert.InRange(pose.Frame, 1, 9);
            seenSheets.Add(pose.Sheet);
            seenPoses.Add((pose.Sheet, pose.Frame));
        }

        Record(new PetRuntimeState { AnimationState = PetAnimationState.Idle }, elapsed: 0);
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Idle }, elapsed: 17);
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Idle }, hover: true);
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Walk, HazenWalkPhase = 0.2 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Walk, HazenWalkPhase = 1.2 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Walk, VelocityX = 160, HazenWalkPhase = 0.0 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Walk, VelocityX = 160, HazenWalkPhase = 1.0 });
        Record(new PetRuntimeState { HazenAction = HazenActivity.Braking, HazenActionDuration = 0.28, HazenActionElapsed = 0.1 });

        for (double t = 0; t <= 1.85; t += 0.05)
            Record(new PetRuntimeState { ClimbSide = -1, Gesture = WindowGesture.Climb, ClimbProgress = t });
        Record(new PetRuntimeState { HazenAction = HazenActivity.WallSlip, HazenActionDuration = 0.44, HazenActionElapsed = 0.2, HazenLastClimbSide = 1 });
        for (double m = 0.05; m <= 1.0; m += 0.25)
            Record(new PetRuntimeState { ClimbSide = -1, Gesture = WindowGesture.None, HazenMantleProgress = m });

        for (double jt = 0; jt <= 1.0; jt += 0.15)
            Record(new PetRuntimeState { IsJumpClimbing = true, JumpDurationSeconds = 1.0, JumpElapsedSeconds = jt });
        Record(new PetRuntimeState { HazenAction = HazenActivity.LandingCelebrate, HazenActionDuration = 1.0, HazenActionElapsed = 0.1 });
        Record(new PetRuntimeState { HazenAction = HazenActivity.LandingCelebrate, HazenActionDuration = 1.0, HazenActionElapsed = 0.7 });
        Record(new PetRuntimeState { IsFalling = true, VelocityY = 200 });
        Record(new PetRuntimeState { OnRide = true, LadderFrame = 1 });
        Record(new PetRuntimeState { OnRide = true, LadderFrame = 2 });
        Record(new PetRuntimeState { IsPerchedOnWindow = true, Gesture = WindowGesture.Balance });
        Record(new PetRuntimeState { IsPerchedOnWindow = true, Gesture = WindowGesture.Peek });
        Record(new PetRuntimeState { IsPerchedOnWindow = true, Gesture = WindowGesture.Sit, PerchAge = 0.5 });

        for (double t = 0; t <= 1.0; t += 0.05)
        {
            Record(new PetRuntimeState { HazenAction = HazenActivity.Trip, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.SitRest, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.MirrorSuy, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.BallPlay, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.PetBliss, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.GreetWave, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.AngryMood, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.CryMood, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.LaughMood, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.TongueHunt, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.SnackBreak, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { HazenAction = HazenActivity.WakeStretch, HazenActionDuration = 1.0, HazenActionElapsed = t });
            Record(new PetRuntimeState { IsWallSplatted = true, WallSplatSide = -1, WallSplatDuration = 1.0, WallSplatElapsed = t });
        }

        Record(new PetRuntimeState { AnimationState = PetAnimationState.Sleep, HazenSleepElapsed = 0.2 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Sleep, HazenSleepElapsed = 1.0 });
        Record(new PetRuntimeState { AnimationState = PetAnimationState.Sleep, HazenSleepElapsed = 3.0 });
        Record(new PetRuntimeState { IsDragging = true, HazenDragElapsed = 0.2 });
        Record(new PetRuntimeState { IsDragging = true, HazenDragElapsed = 0.4, DragSmoothVelocityX = 50 });
        Record(new PetRuntimeState { IsDragging = true, HazenDragElapsed = 3.0 });

        Assert.Equal(10, seenSheets.Count);
        Assert.True(seenPoses.Count >= 82, $"Expected >= 82 distinct Hazen V3 poses exercised, got {seenPoses.Count}");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void HazenWalksToTallWindowEdgeCrawlHopsUpMantlesAndPerches(int side)
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(42));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, GrowthStage.Adult);
        var tallWindow = new WindowPlatformRect(600, 320, 620, 760) { Id = 10, SampleMs = 1000 };
        var startX = side < 0 ? 400.0 : 1380.0;
        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = startX,
            PositionY = Area.Bottom - size
        };
        var rt = engine.GetOrCreateRuntime(hazen);

        Assert.True(engine.TriggerHazenClimbNearestWindow(hazen, [tallWindow], [hazen], Area));

        bool sawWallClimb = false;
        bool sawWallHopPose = false;
        bool sawMantlePose = false;
        bool perched = false;

        for (int i = 0; i < 900; i++)
        {
            engine.Step([hazen], 1.0 / 60.0, Area, openWindows: [tallWindow]);
            if (rt.IsClimbingEdge)
            {
                sawWallClimb = true;
                var pose = HazenPoseResolver.Resolve(hazen, rt, i / 60.0);
                if (pose.Sheet == HazenSheet.Wall && pose.Frame == 5) sawWallHopPose = true;
                if (pose.Sheet == HazenSheet.Climb && pose.Frame is 4 or 5 or 6) sawMantlePose = true;
                if (rt.HazenMantleProgress > 0.001)
                {
                    var handsLeft = hazen.PositionX + size * 0.24;
                    var handsRight = hazen.PositionX + size * 0.76;
                    Assert.True(handsLeft >= tallWindow.Left - 0.5);
                    Assert.True(handsRight <= tallWindow.Right + 0.5);
                }
            }
            if (rt.IsPerchedOnWindow)
            {
                perched = true;
                Assert.InRange(hazen.PositionX, tallWindow.Left + 7.5, tallWindow.Right - size - 7.5);
                break;
            }
        }

        Assert.True(sawWallClimb, "Hazen should latch onto the vertical window edge.");
        Assert.True(sawWallHopPose, "Hazen should execute the upward wall-hop pose (wall 5).");
        Assert.True(sawMantlePose, "Hazen should mantle over the top corner (climb 4..6).");
        Assert.True(perched, "Hazen should finish perched on top of the tall window.");
        Assert.Equal(tallWindow.Id, rt.Support?.Id);
    }

    [Fact]
    public void HazenWallSlipFallsHitsFloorAndPlaysFallRecovery()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(5));
        var tallWindow = new WindowPlatformRect(600, 260, 620, 820) { Id = 11, SampleMs = 1000 };
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, GrowthStage.Adult);
        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 600 - size,
            PositionY = 500
        };
        var rt = engine.GetOrCreateRuntime(hazen);

        engine.BeginDrag(hazen);
        engine.UpdateDrag(hazen, 600 - size + 6, 500, Area);
        engine.EndDrag(hazen, Area, allPets: [hazen], openWindows: [tallWindow]);
        Assert.True(rt.IsClimbingEdge);

        Assert.True(engine.TriggerHazenInteractiveAction(hazen, HazenActivity.WallSlip, Area, [tallWindow]));
        Assert.Equal(HazenActivity.WallSlip, rt.HazenAction);
        Assert.Equal(HazenSheet.Wall, HazenPoseResolver.Resolve(hazen, rt, 0).Sheet);
        Assert.Equal(9, HazenPoseResolver.Resolve(hazen, rt, 0).Frame);

        bool sawFreeFall = false;
        bool sawFallRecover = false;
        double? landingY = null;
        for (int i = 0; i < 360; i++)
        {
            engine.Step([hazen], 1.0 / 60.0, Area, openWindows: [tallWindow]);
            if (rt.IsFalling)
            {
                sawFreeFall = true;
                var fallPose = HazenPoseResolver.Resolve(hazen, rt, i / 60.0);
                Assert.True(fallPose.Sheet is HazenSheet.Climb or HazenSheet.Jump);
            }
            if (rt.HazenAction == HazenActivity.FallRecover && landingY is null)
            {
                sawFallRecover = true;
                landingY = hazen.PositionY;
                break;
            }
        }

        Assert.True(sawFreeFall, "WallSlip must release Hazen into free fall.");
        Assert.True(sawFallRecover, "Hard landing after WallSlip must play FallRecover.");
        Assert.NotNull(landingY);
        Assert.Equal(Area.Bottom - size, landingY!.Value, precision: 1);
    }

    [Fact]
    public void HazenTripAdvancesThroughAllNineFallFramesAndRecovers()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(3));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, GrowthStage.Adult);
        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 600,
            PositionY = Area.Bottom - size
        };
        var rt = engine.GetOrCreateRuntime(hazen);
        rt.FacingRight = true;

        Assert.True(engine.TriggerHazenInteractiveAction(hazen, HazenActivity.Trip, Area));
        var startX = hazen.PositionX;
        var seenFallFrames = new HashSet<int>();

        for (int i = 0; i < 240; i++)
        {
            if (rt.HazenAction == HazenActivity.Trip)
            {
                var pose = HazenPoseResolver.Resolve(hazen, rt, i / 60.0);
                Assert.Equal(HazenSheet.Fall, pose.Sheet);
                seenFallFrames.Add(pose.Frame);
            }
            engine.Step([hazen], 1.0 / 60.0, Area);
        }

        Assert.Equal(9, seenFallFrames.Count);
        Assert.True(hazen.PositionX > startX, "Tripping while facing right should lunge slightly forward.");
        Assert.Equal(HazenActivity.None, rt.HazenAction);
    }

    [Fact]
    public void HazenEggLeapClimbsMonitorBorderAndZapsCursorLikePepe()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(21));
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, GrowthStage.Adult);
        var floorY = Area.Bottom - size;
        var hazen = new PetEntity
        {
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = GrowthStage.Adult,
            IsAlive = true,
            PositionX = 400,
            PositionY = floorY
        };
        var rt = engine.GetOrCreateRuntime(hazen);

        // 1. Egg leap across desktop
        Assert.True(engine.TriggerHazenInteractiveAction(hazen, HazenActivity.FrogLeap, Area));
        double minLeapY = floorY;
        bool sawCelebrate = false;
        for (int i = 0; i < 120; i++)
        {
            engine.Step([hazen], 1.0 / 60.0, Area);
            minLeapY = Math.Min(minLeapY, hazen.PositionY);
            if (rt.HazenAction == HazenActivity.LandingCelebrate) sawCelebrate = true;
        }
        Assert.True(minLeapY < floorY - 75.0);
        Assert.True(sawCelebrate);

        // 2. Screen border climb without floating windows (walking smoothly with 12-frame cycle until reaching edge)
        hazen.PositionX = 900;
        hazen.PositionY = floorY;
        rt.HazenAction = HazenActivity.None;
        rt.ActionLockRemainingSeconds = 0;
        Assert.True(engine.TriggerHazenInteractiveAction(hazen, HazenActivity.ScreenWallClimb, Area));

        var walkFramesDuringApproach = new HashSet<int>();
        bool sawWallFrames = false;
        double minWallY = floorY;
        bool sawExit = false;

        for (int i = 0; i < 650; i++)
        {
            engine.Step([hazen], 1.0 / 60.0, Area);
            minWallY = Math.Min(minWallY, hazen.PositionY);
            if (rt.HazenAction == HazenActivity.ScreenWallClimb && !rt.HazenScreenWallReachedEdge)
            {
                var pose = HazenPoseResolver.Resolve(hazen, rt, i / 60.0);
                if (pose.WalkFrame is int wf) walkFramesDuringApproach.Add(wf);
            }
            else if (rt.HazenAction == HazenActivity.ScreenWallClimb && rt.HazenScreenWallReachedEdge)
            {
                var pose = HazenPoseResolver.Resolve(hazen, rt, i / 60.0);
                if (pose.Sheet == HazenSheet.Wall) sawWallFrames = true;
            }
            if (sawWallFrames && (rt.HazenAction is HazenActivity.FrogLeap or HazenActivity.WallSlip || rt.IsFalling))
            {
                sawExit = true;
                break;
            }
        }

        Assert.True(walkFramesDuringApproach.Count >= 6, "Hazen must keep walking animation while approaching screen edge.");
        Assert.True(sawWallFrames);
        Assert.True(minWallY < floorY - 120.0);
        Assert.True(sawExit);

        // 3. Cursor mischief
        hazen.PositionX = 600;
        hazen.PositionY = floorY;
        rt.HazenAction = HazenActivity.None;
        rt.IsFalling = false;
        rt.ActionLockRemainingSeconds = 0;
        rt.HazenCursorCooldown = 0;
        engine.WindowCursor = (600 + size / 2.0 + 70.0, hazen.PositionY + size / 2.0);
        engine.Step([hazen], 1.0 / 60.0, Area);
        Assert.Equal(HazenActivity.TongueHunt, rt.HazenAction);
        Assert.True(rt.FacingRight);
    }

    [Fact]
    public void HazenMantleOffsetsMatchHandAndSeatContactsMonotonically()
    {
        var hazen = new PetEntity { Name = "Hazen", Species = PetSpecies.Hazen, Stage = GrowthStage.Adult, IsAlive = true };
        double[] progressSteps = [0.10, 0.35, 0.65, 0.90];
        var poses = progressSteps.Select(m => HazenPoseResolver.Resolve(
            hazen,
            new PetRuntimeState { ClimbSide = -1, Gesture = WindowGesture.None, HazenMantleProgress = m },
            elapsedSec: 0.0)).ToArray();

        Assert.Equal([4, 5, 6, 7], poses.Select(p => p.Frame).ToArray());
        Assert.All(poses, p => Assert.Equal(HazenSheet.Climb, p.Sheet));
        Assert.True(poses[0].OffsetYRatio > poses[1].OffsetYRatio);
        Assert.True(poses[1].OffsetYRatio > poses[2].OffsetYRatio);
        Assert.True(poses[2].OffsetYRatio > poses[3].OffsetYRatio);
        Assert.Equal(HazenPoseResolver.WindowSitOffsetYRatio, poses[3].OffsetYRatio, precision: 5);
    }
}
