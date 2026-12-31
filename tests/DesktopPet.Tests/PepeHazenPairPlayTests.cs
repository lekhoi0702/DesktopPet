using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PepeHazenPairPlayTests
{
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    private static string FindSpritesRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "DesktopPet.App", "Assets", "Sprites");
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Assets/Sprites from " + AppContext.BaseDirectory);
    }

    private static PetEntity CreatePepe(double centerX, GrowthStage stage = GrowthStage.Adult, double happiness = 80.0, Guid? id = null)
    {
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Pepe, stage);
        return new PetEntity
        {
            Id = id ?? Guid.NewGuid(),
            Name = "Pepe",
            Species = PetSpecies.Pepe,
            Stage = stage,
            Happiness = happiness,
            IsAlive = true,
            PositionX = centerX - size / 2.0,
            PositionY = Area.Bottom - size
        };
    }

    private static PetEntity CreateHazen(double centerX, GrowthStage stage = GrowthStage.Adult, double happiness = 80.0, Guid? id = null)
    {
        var size = DesktopWorldEngine.GetPetSize(PetSpecies.Hazen, stage);
        return new PetEntity
        {
            Id = id ?? Guid.NewGuid(),
            Name = "Hazen",
            Species = PetSpecies.Hazen,
            Stage = stage,
            Happiness = happiness,
            IsAlive = true,
            PositionX = centerX - size / 2.0,
            PositionY = Area.Bottom - size
        };
    }

    [Fact]
    public void All68InteractionSpritesAndPropsExistWithExactDimensions()
    {
        var root = FindSpritesRoot();
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        var pepeFiles = Directory.GetFiles(Path.Combine(root, "pepe", "interact"), "*.png");
        var hazenFiles = Directory.GetFiles(Path.Combine(root, "hazen", "interact"), "*.png");
        var propFiles = Directory.GetFiles(Path.Combine(root, "interact_props"), "*.png");

        Assert.Equal(67, pepeFiles.Length);
        Assert.Equal(64, hazenFiles.Length);
        Assert.Equal(5, propFiles.Length);

        foreach (var path in pepeFiles.Concat(hazenFiles))
        {
            var bytes = File.ReadAllBytes(path);
            Assert.Equal(pngMagic, bytes[..8]);
            int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            Assert.Equal(256, w);
            Assert.Equal(256, h);
        }

        foreach (var path in propFiles)
        {
            var bytes = File.ReadAllBytes(path);
            Assert.Equal(pngMagic, bytes[..8]);
            int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            Assert.Equal(128, w);
            Assert.Equal(128, h);
        }
    }

    [Fact]
    public void AC01_Threshold72Vs73Px_Cooldown30s_AndHappinessClamp100()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(1));

        // 73px apart on floor -> must NOT start.
        var pepe = CreatePepe(centerX: 500, happiness: 99.0);
        var hazen = CreateHazen(centerX: 573, happiness: 99.0);
        var sTooFar = engine.Step([pepe, hazen], 0.016, Area);
        Assert.Equal(0, sTooFar.PairInteractionsCount);
        Assert.Empty(engine.ActivePepeHazenScenes);
        Assert.Equal(99.0, pepe.Happiness, precision: 2);

        // 72px apart on floor -> starts C01 on first meeting and clamps happiness at 100.
        hazen.PositionX = 572 - DesktopWorldEngine.GetPetSize(hazen) / 2.0;
        var sMeet = engine.Step([pepe, hazen], 0.016, Area);
        Assert.Equal(1, sMeet.PairInteractionsCount);
        Assert.Single(engine.ActivePepeHazenScenes);
        Assert.Equal(PepeHazenSceneId.C01DoubleMissWave, engine.ActivePepeHazenScenes[0].Kind);
        Assert.Equal(100.0, pepe.Happiness, precision: 2);
        Assert.Equal(100.0, hazen.Happiness, precision: 2);

        // Let C01 finish (~4s).
        for (int i = 0; i < 260; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe, hazen], 0.016, Area);
        }
        Assert.Empty(engine.ActivePepeHazenScenes);

        // Re-position at 50px after 29.9s total elapsed -> still on 30s cooldown.
        pepe.Happiness = 80.0;
        hazen.Happiness = 80.0;
        pepe.PositionX = 500 - DesktopWorldEngine.GetPetSize(pepe) / 2.0;
        hazen.PositionX = 550 - DesktopWorldEngine.GetPetSize(hazen) / 2.0;
        clock.Advance(TimeSpan.FromSeconds(25.7)); // 4.16 + 25.7 = 29.86s < 30s
        var sCooldown = engine.Step([pepe, hazen], 0.016, Area);
        Assert.Equal(0, sCooldown.PairInteractionsCount);
        Assert.Equal(80.0, pepe.Happiness, precision: 2);

        // Past 30.0s -> allowed to meet again.
        clock.Advance(TimeSpan.FromSeconds(0.5));
        pepe.PositionX = 500 - DesktopWorldEngine.GetPetSize(pepe) / 2.0;
        hazen.PositionX = 550 - DesktopWorldEngine.GetPetSize(hazen) / 2.0;
        var sAgain = engine.Step([pepe, hazen], 0.016, Area);
        Assert.Equal(1, sAgain.PairInteractionsCount);
        Assert.Equal(83.0, pepe.Happiness, precision: 2);
        Assert.Equal(83.0, hazen.Happiness, precision: 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AC02_AllTwelveScenesRunCleanlyInBothDirectionsAndReleasePets(bool pepeOnLeft)
    {
        var window = new WindowPlatformRect(400, 320, 720, 500) { Id = 88, SampleMs = 1000 };
        var scenes = new[]
        {
            PepeHazenSceneId.C01DoubleMissWave,
            PepeHazenSceneId.C02LowHighFive,
            PepeHazenSceneId.C03TryNotToLaugh,
            PepeHazenSceneId.C04ReversePeekaboo,
            PepeHazenSceneId.C05OffbeatJump,
            PepeHazenSceneId.C06PokeAndRun,
            PepeHazenSceneId.C07NutmegBall,
            PepeHazenSceneId.C08ShareLastCookie,
            PepeHazenSceneId.C09SitSuyTogether,
            PepeHazenSceneId.C10HelpUpFromTrip,
            PepeHazenSceneId.C11LedgePullUp,
            PepeHazenSceneId.C12ContagiousYawn
        };

        foreach (var scene in scenes)
        {
            var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 14, 0, 0, TimeSpan.Zero));
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(9));
            double pepeCx = pepeOnLeft ? 700.0 : 800.0;
            double hazenCx = pepeOnLeft ? 800.0 : 700.0;
            var pepe = CreatePepe(pepeCx);
            var hazen = CreateHazen(hazenCx);

            if (scene == PepeHazenSceneId.C11LedgePullUp)
            {
                int climbSide = pepeOnLeft ? 1 : -1;
                Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, scene, Area, window, climbSide));
            }
            else
            {
                Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, scene, Area));
            }

            var rtP = engine.GetOrCreateRuntime(pepe);
            var rtH = engine.GetOrCreateRuntime(hazen);
            var session = Assert.Single(engine.ActivePepeHazenScenes);
            Assert.Equal(pepeOnLeft, session.PepeIsLeft);

            bool sawC01MissedBeforeSync = false;
            bool sawC03PepeLaughFirst = false;
            bool sawC05BothAirborneSecondJump = false;

            double dt = 1.0 / 60.0;
            int maxTicks = (int)Math.Ceiling((DesktopWorldEngine.GetSceneDuration(scene) + 1.5) * 60.0);
            for (int tick = 0; tick < maxTicks && engine.ActivePepeHazenScenes.Count > 0; tick++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([pepe, hazen], dt, Area, openWindows: [window]);

                if (scene == PepeHazenSceneId.C01DoubleMissWave && !session.IsApproaching &&
                    session.SceneElapsed is >= 0.45 and <= 0.85 &&
                    rtP.PairInteractSprite == "c01_wave_mid" &&
                    rtH.PairInteractSprite == "c01_glance")
                {
                    sawC01MissedBeforeSync = true;
                }

                if (scene == PepeHazenSceneId.C03TryNotToLaugh && !session.IsApproaching &&
                    session.SceneElapsed is >= 2.52 and <= 2.70 &&
                    rtP.PairPepePoseOverride is { Sheet: PepeSheet.Mood, Frame: 2 } &&
                    rtH.PairHazenPoseOverride is { Sheet: HazenSheet.Mood, Frame: 5 })
                {
                    sawC03PepeLaughFirst = true;
                }

                if (scene == PepeHazenSceneId.C05OffbeatJump && !session.IsApproaching &&
                    session.SceneElapsed is >= 2.75 and <= 3.05 &&
                    pepe.PositionY < Area.Bottom - DesktopWorldEngine.GetPetSize(pepe) - 5.0 &&
                    hazen.PositionY < Area.Bottom - DesktopWorldEngine.GetPetSize(hazen) - 5.0)
                {
                    sawC05BothAirborneSecondJump = true;
                }
            }

            Assert.Empty(engine.ActivePepeHazenScenes);
            Assert.Empty(engine.ActiveInteractProps);
            Assert.Null(rtP.PairSceneId);
            Assert.Null(rtH.PairSceneId);
            Assert.Null(rtP.PairInteractSprite);
            Assert.Null(rtH.PairInteractSprite);

            if (scene == PepeHazenSceneId.C01DoubleMissWave) Assert.True(sawC01MissedBeforeSync);
            if (scene == PepeHazenSceneId.C03TryNotToLaugh) Assert.True(sawC03PepeLaughFirst);
            if (scene == PepeHazenSceneId.C05OffbeatJump) Assert.True(sawC05BothAirborneSecondJump);
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void AC03_C02PalmContactWithin2PxAtFps_C06NoPassThrough_C07SingleBall_C08NoLostCookie(int fps)
    {
        double dt = 1.0 / fps;

        // 1. C02: High-five palm contact during 1.60..1.72s within 2px tolerance
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(2));
            var pepe = CreatePepe(700);
            var hazen = CreateHazen(800);
            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C02LowHighFive, Area));

            var rtP = engine.GetOrCreateRuntime(pepe);
            var rtH = engine.GetOrCreateRuntime(hazen);
            int contactFrames = 0;

            for (int i = 0; i < fps * 5 && engine.ActivePepeHazenScenes.Count > 0; i++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([pepe, hazen], dt, Area);
                var s = engine.ActivePepeHazenScenes.FirstOrDefault();
                if (s is not null && !s.IsApproaching && s.SceneElapsed is >= 1.60 and < 1.72)
                {
                    contactFrames++;
                    Assert.Equal("c02_kneel_palm", rtP.PairInteractSprite);
                    Assert.Equal("c02_slap_palm", rtH.PairInteractSprite);
                    Assert.Null(rtP.SpeechText);
                    Assert.Null(rtH.SpeechText);

                    double sizeP = DesktopWorldEngine.GetPetSize(pepe);
                    double sizeH = DesktopWorldEngine.GetPetSize(hazen);
                    double pepePalmX = pepe.PositionX + (206.0 / 256.0) * sizeP;
                    double hazenPalmX = hazen.PositionX + (7.0 / 256.0) * sizeH;
                    double pepePalmY = pepe.PositionY + (135.0 / 256.0) * sizeP;
                    double hazenPalmY = hazen.PositionY + (126.0 / 256.0) * sizeH;
                    double palmError = Math.Sqrt(Math.Pow(pepePalmX - hazenPalmX, 2) + Math.Pow(pepePalmY - hazenPalmY, 2));
                    Assert.True(palmError <= 2.0, $"Palm contact error {palmError:F2} px exceeds 2 px at {fps} FPS.");
                }
            }
            Assert.True(contactFrames >= 1);
        }

        // 2. C06: Pepe never passes through Hazen
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(3));
            var pepe = CreatePepe(700);
            var hazen = CreateHazen(800);
            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C06PokeAndRun, Area));
            for (int i = 0; i < fps * 6 && engine.ActivePepeHazenScenes.Count > 0; i++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([pepe, hazen], dt, Area);
                double pCx = pepe.PositionX + DesktopWorldEngine.GetPetSize(pepe) / 2.0;
                double hCx = hazen.PositionX + DesktopWorldEngine.GetPetSize(hazen) / 2.0;
                Assert.True(pCx < hCx, "Pepe must stay to the left of Hazen without passing through.");
                Assert.True(hCx - pCx >= 70.0, $"Gap collapsed to {hCx - pCx:F1} px.");
            }
        }

        // 3. C07: Exactly 0 or 1 ball prop at any tick
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(4));
            var pepe = CreatePepe(700);
            var hazen = CreateHazen(800);
            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C07NutmegBall, Area));
            bool sawBall = false;
            for (int i = 0; i < fps * 6 && engine.ActivePepeHazenScenes.Count > 0; i++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([pepe, hazen], dt, Area);
                int balls = engine.ActiveInteractProps.Count(p => p.Kind == InteractPropKind.Ball);
                Assert.InRange(balls, 0, 1);
                if (balls == 1) sawBall = true;
            }
            Assert.True(sawBall);
            Assert.Empty(engine.ActiveInteractProps);
        }

        // 4. C08: Cookie never lost during break/handoff (always either c08_break_pose or cookie prop active until eaten)
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(5));
            var pepe = CreatePepe(700);
            var hazen = CreateHazen(800);
            var rtP = engine.GetOrCreateRuntime(pepe);
            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C08ShareLastCookie, Area));
            for (int i = 0; i < fps * 6 && engine.ActivePepeHazenScenes.Count > 0; i++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([pepe, hazen], dt, Area);
                var s = engine.ActivePepeHazenScenes.FirstOrDefault();
                if (s is not null && !s.IsApproaching && s.SceneElapsed < 2.7)
                {
                    bool hasCookieInHandsOrProp =
                        rtP.PairInteractSprite == "c08_break_pose" ||
                        engine.ActiveInteractProps.Any(p => p.Kind is InteractPropKind.CookieWhole or InteractPropKind.CookieHalfBig or InteractPropKind.CookieHalfSmall);
                    Assert.True(hasCookieInHandsOrProp, $"Cookie vanished at t={s.SceneElapsed:F2}s!");
                }
            }
        }
    }

    [Fact]
    public void AC04_InterruptionsInC10C11C12CleanUpStatePropsAndDoNotDoubleReward()
    {
        // 1. Interrupt C10 before/during/after hand grasp -> clean release, no double reward
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(6));
            var pepe = CreatePepe(700, happiness: 50);
            var hazen = CreateHazen(760, happiness: 50);
            var rtH = engine.GetOrCreateRuntime(hazen);
            engine.StartHazenActivity(hazen, HazenActivity.FallRecover, 2.1);
            engine.Step([pepe, hazen], 0.016, Area);

            var session = Assert.Single(engine.ActivePepeHazenScenes);
            Assert.Equal(PepeHazenSceneId.C10HelpUpFromTrip, session.Kind);
            Assert.Equal(53.0, pepe.Happiness, precision: 2);

            // Advance into grasp (t ~ 1.3s), then drag Pepe
            for (int i = 0; i < 80; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                engine.Step([pepe, hazen], 0.016, Area);
            }
            engine.BeginDrag(pepe, [pepe, hazen], Area);
            Assert.Empty(engine.ActivePepeHazenScenes);
            Assert.Null(rtH.PairSceneId);
            Assert.True(rtH.PairGlanceAfterInterruptSeconds > 0);
            engine.EndDrag(pepe, Area, allPets: [pepe, hazen]);

            // Must NOT re-reward while within 30s cooldown
            clock.Advance(TimeSpan.FromSeconds(1));
            engine.Step([pepe, hazen], 0.016, Area);
            Assert.Equal(53.0, pepe.Happiness, precision: 2);
        }

        // 2. C11: Closing window mid-rescue drops both without leaving floating hands
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
            var win = new WindowPlatformRect(500, 300, 720, 500) { Id = 99, SampleMs = 1000 };
            var pepe = CreatePepe(700);
            var hazen = CreateHazen(800);
            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C11LedgePullUp, Area, win, climbSide: -1));

            for (int i = 0; i < 75; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                engine.Step([pepe, hazen], 0.016, Area, openWindows: [win]);
            }
            Assert.Single(engine.ActivePepeHazenScenes);

            // Window closed (empty openWindows)
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe, hazen], 0.016, Area, openWindows: []);
            Assert.Empty(engine.ActivePepeHazenScenes);
            Assert.True(engine.GetOrCreateRuntime(pepe).IsFalling);
            Assert.True(engine.GetOrCreateRuntime(hazen).IsFalling);
        }

        // 3. C12: Dragging one pet during sleep wakes partner cleanly with no stuck sleep state
        {
            var clock = new FakeClock(DateTimeOffset.UnixEpoch);
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(8));
            var pepe = CreatePepe(700);
            var hazen = CreateHazen(800);
            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C12ContagiousYawn, Area));
            for (int i = 0; i < 240; i++) // 3.84s -> inside sleep phase (3.2..8.2s)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                engine.Step([pepe, hazen], 0.016, Area);
            }
            var rtH = engine.GetOrCreateRuntime(hazen);
            Assert.Equal(PetAnimationState.Sleep, rtH.AnimationState);

            engine.BeginDrag(pepe, [pepe, hazen], Area);
            Assert.Empty(engine.ActivePepeHazenScenes);
            Assert.NotEqual(PetAnimationState.Sleep, rtH.AnimationState);
            Assert.Null(rtH.PairSceneId);
        }
    }

    [Fact]
    public void AC05_OnePartnerAtATime_NewbornSeniorFilter_AndOtherPairsPreserved()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 15, 0, 0, TimeSpan.Zero));
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(10));

        // 1. Two Pepes meeting one Hazen -> Hazen only pairs with ONE Pepe at a time.
        var pepe1 = CreatePepe(600);
        var hazen = CreateHazen(640);
        var pepe2 = CreatePepe(660);
        var summary = engine.Step([pepe1, hazen, pepe2], 0.016, Area);
        Assert.Equal(1, summary.PairInteractionsCount);
        Assert.Single(engine.ActivePepeHazenScenes);
        Assert.True(engine.IsInPairScene(pepe1.Id));
        Assert.True(engine.IsInPairScene(hazen.Id));
        Assert.False(engine.IsInPairScene(pepe2.Id));

        // 2. Newborn/Senior pair only picks {01, 03, 08, 09, 12}.
        var clock2 = new FakeClock(new DateTimeOffset(2026, 12, 31, 15, 0, 0, TimeSpan.Zero));
        var engine2 = new DesktopWorldEngine(clock2, new PetCareService(clock2), new Random(12));
        var nbPepe = CreatePepe(600, stage: GrowthStage.Newborn);
        var srHazen = CreateHazen(640, stage: GrowthStage.Senior);
        nbPepe.FriendId = srHazen.Id;
        srHazen.FriendId = nbPepe.Id;
        nbPepe.Meetings = 2;
        srHazen.Meetings = 2;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            clock2.Advance(TimeSpan.FromSeconds(35));
            nbPepe.PositionX = 600 - DesktopWorldEngine.GetPetSize(nbPepe) / 2.0;
            srHazen.PositionX = 640 - DesktopWorldEngine.GetPetSize(srHazen) / 2.0;
            engine2.Step([nbPepe, srHazen], 0.016, Area);
            var active = Assert.Single(engine2.ActivePepeHazenScenes);
            Assert.Contains(active.Kind, new[]
            {
                PepeHazenSceneId.C01DoubleMissWave,
                PepeHazenSceneId.C03TryNotToLaugh,
                PepeHazenSceneId.C08ShareLastCookie,
                PepeHazenSceneId.C09SitSuyTogether,
                PepeHazenSceneId.C12ContagiousYawn
            });
            engine2.InterruptPairScene(nbPepe, Area);
        }

        // 3. Other pairs (Cat + Cat) keep old Meet behavior without entering PepeHazenPairSession.
        var cat1 = new PetEntity { Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 300, PositionY = Area.Bottom - 86 };
        var cat2 = new PetEntity { Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 340, PositionY = Area.Bottom - 86 };
        var sCat = engine2.Step([cat1, cat2], 0.016, Area);
        Assert.Equal(1, sCat.PairInteractionsCount);
        Assert.Empty(engine2.ActivePepeHazenScenes);
        Assert.Equal(cat2.Id, cat1.FriendId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void C13ToC19_AllNewScenesRunCleanlyInBothDirectionsAndCleanup(bool pepeOnLeft)
    {
        var scenes = new[]
        {
            PepeHazenSceneId.C13FistBumpTooHard,
            PepeHazenSceneId.C14SecretWhisper,
            PepeHazenSceneId.C15DiscoDance,
            PepeHazenSceneId.C16SurpriseFlower,
            PepeHazenSceneId.C17BigSneeze,
            PepeHazenSceneId.C18SillyPhoto,
            PepeHazenSceneId.C19DesktopDuel
        };

        foreach (var scene in scenes)
        {
            var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 16, 0, 0, TimeSpan.Zero));
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(19));
            double pepeCx = pepeOnLeft ? 700.0 : 800.0;
            double hazenCx = pepeOnLeft ? 800.0 : 700.0;
            var pepe = CreatePepe(pepeCx);
            var hazen = CreateHazen(hazenCx);

            Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, scene, Area));
            var rtP = engine.GetOrCreateRuntime(pepe);
            var rtH = engine.GetOrCreateRuntime(hazen);
            var session = Assert.Single(engine.ActivePepeHazenScenes);
            Assert.Equal(pepeOnLeft, session.PepeIsLeft);

            bool sawEffect = false;
            double dt = 1.0 / 60.0;
            int maxTicks = (int)Math.Ceiling((DesktopWorldEngine.GetSceneDuration(scene) + 1.5) * 60.0);
            for (int tick = 0; tick < maxTicks && engine.ActivePepeHazenScenes.Count > 0; tick++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([pepe, hazen], dt, Area);
                if (engine.ActivePairEffects.Count > 0) sawEffect = true;

                // Ensure characters never swap sides or overlap centers during C13..C19.
                double pCx = pepe.PositionX + DesktopWorldEngine.GetPetSize(pepe) / 2.0;
                double hCx = hazen.PositionX + DesktopWorldEngine.GetPetSize(hazen) / 2.0;
                if (pepeOnLeft) Assert.True(pCx < hCx);
                else Assert.True(pCx > hCx);
            }

            Assert.Empty(engine.ActivePepeHazenScenes);
            Assert.Empty(engine.ActivePairEffects);
            Assert.Null(rtP.PairSceneId);
            Assert.Null(rtH.PairSceneId);
            Assert.Null(rtP.PairInteractSprite);
            Assert.Null(rtH.PairInteractSprite);

            if (scene is PepeHazenSceneId.C13FistBumpTooHard or PepeHazenSceneId.C17BigSneeze
                or PepeHazenSceneId.C18SillyPhoto or PepeHazenSceneId.C19DesktopDuel)
            {
                Assert.True(sawEffect, $"Expected impact/visual effect during {scene}.");
            }
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void C19DesktopDuel_EmitsCombatCollisionEffectsAcrossFpsAndCleansUpOnInterrupt(int fps)
    {
        double dt = 1.0 / fps;
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(21));
        var pepe = CreatePepe(700);
        var hazen = CreateHazen(800);

        Assert.True(engine.TriggerPepeHazenScene(pepe, hazen, PepeHazenSceneId.C19DesktopDuel, Area));

        bool sawBlock = false;
        bool sawHit = false;
        bool sawClash = false;
        bool sawDust = false;
        int clashFrames = 0;

        for (int i = 0; i < fps * 9 && engine.ActivePepeHazenScenes.Count > 0; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(dt));
            engine.Step([pepe, hazen], dt, Area);
            var s = engine.ActivePepeHazenScenes.FirstOrDefault();
            if (s is null || s.IsApproaching) continue;

            foreach (var fx in engine.ActivePairEffects)
            {
                Assert.InRange(fx.Progress, 0.0, 1.0);
                if (fx.Kind == PairImpactKind.BlockShockwave) sawBlock = true;
                if (fx.Kind == PairImpactKind.HitBurst) sawHit = true;
                if (fx.Kind == PairImpactKind.DustPuff) sawDust = true;
                if (fx.Kind == PairImpactKind.ClashExplosion)
                {
                    sawClash = true;
                    clashFrames++;
                    Assert.Equal("ẦM!!", fx.Label);
                    double pCx = pepe.PositionX + DesktopWorldEngine.GetPetSize(pepe) / 2.0;
                    double hCx = hazen.PositionX + DesktopWorldEngine.GetPetSize(hazen) / 2.0;
                    Assert.InRange(fx.CenterX, pCx, hCx);
                }
            }
        }

        Assert.True(sawBlock, "Expected BlockShockwave during guard beats.");
        Assert.True(sawHit, "Expected HitBurst during low-punch beat.");
        Assert.True(sawClash, "Expected ClashExplosion during final clash beat.");
        Assert.True(sawDust, "Expected DustPuff during dashes/landings.");
        Assert.True(clashFrames >= 1);
        Assert.Empty(engine.ActivePairEffects);

        // Interrupt mid-clash by dragging Pepe -> immediately clears effects and pair state.
        var clock2 = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine2 = new DesktopWorldEngine(clock2, new PetCareService(clock2), new Random(22));
        var pepe2 = CreatePepe(700);
        var hazen2 = CreateHazen(800);
        Assert.True(engine2.TriggerPepeHazenScene(pepe2, hazen2, PepeHazenSceneId.C19DesktopDuel, Area));
        while (engine2.ActivePepeHazenScenes.Count > 0)
        {
            clock2.Advance(TimeSpan.FromMilliseconds(16));
            engine2.Step([pepe2, hazen2], 0.016, Area);
            if (engine2.ActivePairEffects.Any(e => e.Kind == PairImpactKind.ClashExplosion))
            {
                break;
            }
        }
        Assert.NotEmpty(engine2.ActivePairEffects);

        engine2.BeginDrag(pepe2, [pepe2, hazen2], Area);
        Assert.Empty(engine2.ActivePepeHazenScenes);
        Assert.Empty(engine2.ActivePairEffects);
        var rtH2 = engine2.GetOrCreateRuntime(hazen2);
        Assert.Null(rtH2.PairSceneId);
        Assert.Equal(0.0, rtH2.PairOffsetXRatio);
        Assert.Equal(1.0, rtH2.PairScaleX);
    }
}
