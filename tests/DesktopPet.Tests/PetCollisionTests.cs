using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class PetCollisionTests
{
    private static readonly WorkAreaRect Area = new(0, 0, 1920, 1080);

    private static PetEntity CreateFloorPet(PetSpecies species, double centerX, GrowthStage stage = GrowthStage.Adult)
    {
        var size = DesktopWorldEngine.GetPetSize(species, stage);
        return new PetEntity
        {
            Name = species.ToString(),
            Species = species,
            Stage = stage,
            IsAlive = true,
            Happiness = 80,
            PositionX = centerX - size / 2.0,
            PositionY = Area.Bottom - size
        };
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void TwoWalkingPetsNeverPassThroughEachOther_EitherDodgeJumpOrBump(int fps)
    {
        // Test across multiple seeds so both jump-dodge and bump branches are thoroughly exercised.
        int dodgeSeeds = 0;
        int bumpSeeds = 0;
        double dt = 1.0 / fps;

        for (int seed = 1; seed <= 12; seed++)
        {
            var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 16, 0, 0, TimeSpan.Zero));
            var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(seed));
            var left = CreateFloorPet(PetSpecies.Cat, centerX: 600);
            var right = CreateFloorPet(PetSpecies.Dog, centerX: 760);

            // Put pair on meeting cooldown so they resolve via dodge-jump or bump rather than Meet().
            engine.Step([left, right], dt, Area);
            // Force them to walk straight toward each other at brisk speed (after marking cooldown).
            left.PositionX = 500;
            right.PositionX = 500 + 40;
            engine.Step([left, right], dt, Area); // triggers initial meeting & 30s cooldown
            clock.Advance(TimeSpan.FromSeconds(1));

            var sizeL = DesktopWorldEngine.GetPetSize(left);
            var sizeR = DesktopWorldEngine.GetPetSize(right);
            var contactDist = DesktopWorldEngine.GetBodyContactDistance(left, right);

            left.PositionX = 600 - sizeL / 2.0;
            right.PositionX = 760 - sizeR / 2.0;
            var rtL = engine.GetOrCreateRuntime(left);
            var rtR = engine.GetOrCreateRuntime(right);
            rtL.ActionLockRemainingSeconds = 0;
            rtR.ActionLockRemainingSeconds = 0;
            rtL.CollisionCooldownSeconds = 0;
            rtR.CollisionCooldownSeconds = 0;
            rtL.VelocityX = rtL.TargetVelocityX = 120.0;
            rtR.VelocityX = rtR.TargetVelocityX = -120.0;
            rtL.AiNextActionInSeconds = 10.0;
            rtR.AiNextActionInSeconds = 10.0;
            rtL.NextQuirkInSeconds = 99.0;
            rtR.NextQuirkInSeconds = 99.0;

            bool sawDodge = false;
            bool sawBump = false;
            bool crossedWhileOnGround = false;

            for (int tick = 0; tick < fps * 2; tick++)
            {
                clock.Advance(TimeSpan.FromSeconds(dt));
                engine.Step([left, right], dt, Area);

                if (rtL.IsDodgeJumping || rtR.IsDodgeJumping) sawDodge = true;
                if (rtL.CollisionBumpRemainingSeconds > 0 || rtR.CollisionBumpRemainingSeconds > 0) sawBump = true;

                // While BOTH pets are grounded (not vaulting overhead), they must NEVER overlap horizontally.
                bool bothGrounded = !rtL.IsDodgeJumping && !rtR.IsDodgeJumping &&
                                    left.PositionY >= Area.Bottom - sizeL - 2.0 &&
                                    right.PositionY >= Area.Bottom - sizeR - 2.0;
                if (bothGrounded)
                {
                    double cL = left.PositionX + sizeL / 2.0;
                    double cR = right.PositionX + sizeR / 2.0;
                    double gap = Math.Abs(cR - cL);
                    Assert.True(gap >= contactDist - 1.0,
                        $"Pets overlapped on ground (seed={seed}, fps={fps}, tick={tick}): gap={gap:F1} < contact={contactDist:F1}");

                    if (!sawDodge && cL > cR)
                    {
                        crossedWhileOnGround = true;
                    }
                }
            }

            Assert.False(crossedWhileOnGround, $"Pets walked through each other without jumping (seed={seed}, fps={fps})!");
            Assert.True(sawDodge || sawBump, $"Expected either jump-dodge or bump (seed={seed}, fps={fps}).");
            if (sawDodge) dodgeSeeds++;
            if (sawBump) bumpSeeds++;
        }

        Assert.True(dodgeSeeds >= 1, $"Expected at least one seed to jump-dodge at {fps} FPS.");
        Assert.True(bumpSeeds >= 1, $"Expected at least one seed to bump at {fps} FPS.");
    }

    [Fact]
    public void DodgeJumpArcsCleanlyOverObstaclePetAndRespectsBlockedLanding()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(4));
        var pepe = CreateFloorPet(PetSpecies.Pepe, centerX: 600);
        var hazen = CreateFloorPet(PetSpecies.Hazen, centerX: 690);
        var rtP = engine.GetOrCreateRuntime(pepe);

        Assert.True(engine.TryStartDodgeJump(pepe, hazen, [pepe, hazen], Area));
        Assert.True(rtP.IsDodgeJumping);

        double sizeP = DesktopWorldEngine.GetPetSize(pepe);
        double floorYP = Area.Bottom - sizeP;
        double minY = floorYP;
        bool sawJumpPose = false;

        for (int i = 0; i < 60 && rtP.IsDodgeJumping; i++)
        {
            engine.Step([pepe, hazen], 1.0 / 60.0, Area);
            minY = Math.Min(minY, pepe.PositionY);
            if (rtP.IsDodgeJumping)
            {
                var pose = PepePoseResolver.Resolve(pepe, rtP, i / 60.0);
                if (pose.Sheet == PepeSheet.Jump) sawJumpPose = true;
            }
        }

        Assert.False(rtP.IsDodgeJumping);
        Assert.True(sawJumpPose, "Pepe should play Jump sheet frames while vaulting over Hazen.");
        Assert.True(minY < floorYP - 60.0, $"Dodge jump apex too low: lift={floorYP - minY:F1} px.");
        Assert.True(pepe.PositionX + sizeP / 2.0 > hazen.PositionX + DesktopWorldEngine.GetPetSize(hazen) / 2.0 + 40.0,
            "Pepe should land cleanly on the far side of Hazen.");

        // Blocked by a third pet right behind Hazen -> TryStartDodgeJump must refuse to land on the 3rd pet!
        var pepe2 = CreateFloorPet(PetSpecies.Pepe, centerX: 600);
        var blocker = CreateFloorPet(PetSpecies.Cat, centerX: 775);
        Assert.False(engine.TryStartDodgeJump(pepe2, hazen, [pepe2, hazen, blocker], Area));

        // Blocked by right screen edge -> must refuse to jump out of bounds.
        var edgeHazen = CreateFloorPet(PetSpecies.Hazen, centerX: Area.Right - 60);
        var edgePepe = CreateFloorPet(PetSpecies.Pepe, centerX: Area.Right - 150);
        Assert.False(engine.TryStartDodgeJump(edgePepe, edgeHazen, [edgePepe, edgeHazen], Area));
    }

    [Fact]
    public void HeadOnCollisionTriggersBumpRecoilShockPoseAndSeparation()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(7));
        // Senior pets do not dodge-jump, so head-on approach guarantees a physical bump!
        var pepe = CreateFloorPet(PetSpecies.Pepe, centerX: 600, stage: GrowthStage.Senior);
        var hazen = CreateFloorPet(PetSpecies.Hazen, centerX: 660, stage: GrowthStage.Senior);

        // First put pair on 30s meeting cooldown by starting & interrupting a meeting
        var meet = engine.Step([pepe, hazen], 0.016, Area);
        Assert.Equal(1, meet.PairInteractionsCount);
        engine.InterruptPairScene(pepe, Area);
        clock.Advance(TimeSpan.FromSeconds(1));

        var sizeP = DesktopWorldEngine.GetPetSize(pepe);
        var sizeH = DesktopWorldEngine.GetPetSize(hazen);
        var contactDist = DesktopWorldEngine.GetBodyContactDistance(pepe, hazen);
        pepe.PositionX = 700 - sizeP / 2.0;
        hazen.PositionX = 700 + contactDist + 6.0 - sizeH / 2.0;

        var rtP = engine.GetOrCreateRuntime(pepe);
        var rtH = engine.GetOrCreateRuntime(hazen);
        rtP.PairGlanceAfterInterruptSeconds = 0;
        rtH.PairGlanceAfterInterruptSeconds = 0;
        rtP.CollisionCooldownSeconds = 0;
        rtH.CollisionCooldownSeconds = 0;
        rtP.VelocityX = rtP.TargetVelocityX = 110.0;
        rtH.VelocityX = rtH.TargetVelocityX = -110.0;
        rtP.AiNextActionInSeconds = 10.0;
        rtH.AiNextActionInSeconds = 10.0;
        rtP.PepeActionCooldown = 99.0;
        rtH.HazenActionCooldown = 99.0;

        bool sawBump = false;
        bool sawPepeShock = false;
        bool sawHazenShock = false;

        for (int i = 0; i < 45; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            engine.Step([pepe, hazen], 1.0 / 60.0, Area);

            double cP = pepe.PositionX + sizeP / 2.0;
            double cH = hazen.PositionX + sizeH / 2.0;
            Assert.True(cH - cP >= contactDist - 0.5, $"Pepe and Hazen overlapped on bump: gap={cH - cP:F1} < {contactDist:F1}");

            if (rtP.CollisionBumpRemainingSeconds > 0 && rtH.CollisionBumpRemainingSeconds > 0)
            {
                sawBump = true;
                var pPose = PepePoseResolver.Resolve(pepe, rtP, i / 60.0);
                var hPose = HazenPoseResolver.Resolve(hazen, rtH, i / 60.0);
                if (pPose.Sheet == PepeSheet.Mood && pPose.Frame == 5) sawPepeShock = true;
                if (hPose.Sheet == HazenSheet.Mood && hPose.Frame == 5) sawHazenShock = true;
                Assert.True(rtP.CollisionBumpVelocityX < 0, "Left pet should recoil left.");
                Assert.True(rtH.CollisionBumpVelocityX > 0, "Right pet should recoil right.");
            }
        }

        Assert.True(sawBump, "Expected head-on collision bump.");
        Assert.True(sawPepeShock, "Pepe should show shock pose (Mood 5) on bump.");
        Assert.True(sawHazenShock, "Hazen should show shock pose (Mood 5) on bump.");
    }

    [Fact]
    public void WindowLedgePetsDoNotPassThroughAndClosingWindowMidDodgeJumpFallsCleanly()
    {
        var clock = new FakeClock(DateTimeOffset.UnixEpoch);
        var engine = new DesktopWorldEngine(clock, new PetCareService(clock), new Random(15));
        var win = new WindowPlatformRect(300, 420, 820, 420) { Id = 200, SampleMs = 1000 };

        var a = new PetEntity { Species = PetSpecies.Cat, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 480, PositionY = 334 };
        var b = new PetEntity { Species = PetSpecies.Dog, Stage = GrowthStage.Baby, IsAlive = true, PositionX = 650, PositionY = 334 };

        // Drop both onto the same window ledge
        engine.BeginDrag(a);
        engine.UpdateDrag(a, 480, 334, Area);
        engine.EndDrag(a, Area, allPets: [a, b], openWindows: [win]);

        engine.BeginDrag(b);
        engine.UpdateDrag(b, 650, 334, Area);
        engine.EndDrag(b, Area, allPets: [a, b], openWindows: [win]);

        var rtA = engine.GetOrCreateRuntime(a);
        var rtB = engine.GetOrCreateRuntime(b);
        Assert.True(rtA.IsPerchedOnWindow);
        Assert.True(rtB.IsPerchedOnWindow);

        // Start a dodge jump on the ledge, then close the window mid-air -> must fall cleanly!
        Assert.True(engine.TryStartDodgeJump(a, b, [a, b], Area));
        Assert.True(rtA.IsDodgeJumping);

        engine.Step([a, b], 1.0 / 60.0, Area, openWindows: [win]);
        Assert.True(rtA.IsDodgeJumping);

        // Window disappears mid-dodge-jump
        engine.Step([a, b], 1.0 / 60.0, Area, openWindows: []);
        Assert.False(rtA.IsDodgeJumping);
        Assert.True(rtA.IsFalling);
    }
}
