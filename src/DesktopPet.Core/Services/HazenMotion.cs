using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

/// <summary>
/// Pure, deterministic 90-pose (Hazen V3) + 12-frame walk (Hazen V2) animation resolver for
/// Hazen (Trứng Bắc Thảo xanh). Maps every physics, window-climb, mantle, jump, trip, fall,
/// wall-splat, mood, touch, rest, and play state to exact (HazenSheet, 1..9) or WalkFrame (0..11).
/// </summary>
public static class HazenPoseResolver
{
    public const int WalkFrameCount = 12;
    public const double WallCycleSeconds = 1.15;
    public const double WallGrabIntroSeconds = 0.14;
    // Matches output/Hazen-v2 preview (70 ms/frame × 12 frames = 0.84 s per full loop at WalkSpeedPxPerSec).
    public const double WalkCycleSeconds = 0.84;
    // Exact ground anchor (128, 250) on all 256×256 Hazen frames.
    public const double FootBaselineRatio = 250.0 / 256.0;
    // Measured contact lines on Hazen-v3/frames/climb/04..07.png mapped to 256×256 so hands/belly
    // rest directly on window.Top while legs dangle naturally below it.
    public const double MantleHangOffsetYRatio = 230.0 / 256.0; // climb 04: palms gripping at y=20
    public const double MantlePullOffsetYRatio = 118.0 / 256.0; // climb 05: chin-up straining
    public const double MantleHookOffsetYRatio = 62.0 / 256.0;  // climb 06: palms + hooked foot at y=188
    // Exact seat/belly contact line on climb/07.png & sit_ledge.png (belly bottom y=219 vs feet bottom y=250).
    public const double WindowSitSeatRatio = 219.0 / 256.0;
    public const double WindowSitOffsetYRatio = (250.0 - 219.0) / 256.0;

    public static bool UsesDetailedSheet(PetEntity pet) =>
        pet.Species == PetSpecies.Hazen &&
        pet.IsAlive &&
        pet.Stage != GrowthStage.Egg &&
        OutfitCatalog.IsDefault(pet.OutfitId);

    private static HazenPoseSpec Spec(
        HazenSheet sheet,
        int frame,
        bool flipHorizontal,
        double offsetXRatio = 0.0,
        double offsetYRatio = 0.0,
        double extraTiltDegrees = 0.0,
        double shadowScaleX = 1.0,
        bool hideShadow = false,
        bool useBreathing = false,
        double scaleXOverride = 1.0,
        double scaleYOverride = 1.0,
        int? walkFrame = null,
        HazenPose? poseOverride = null)
    {
        var clamped = Math.Clamp(frame, 1, 9);
        var legacyPose = poseOverride ?? MapLegacyPose(sheet, clamped);
        return new HazenPoseSpec(
            legacyPose,
            flipHorizontal,
            offsetXRatio,
            offsetYRatio,
            extraTiltDegrees,
            shadowScaleX,
            hideShadow,
            useBreathing,
            scaleXOverride,
            scaleYOverride,
            walkFrame,
            sheet,
            clamped);
    }

    private static HazenPose MapLegacyPose(HazenSheet sheet, int frame) => (sheet, frame) switch
    {
        (HazenSheet.Walk, 1) => HazenPose.Front,
        (HazenSheet.Walk, 2 or 3 or 4 or 5) => HazenPose.WalkA,
        (HazenSheet.Walk, 6 or 7 or 8) => HazenPose.WalkB,
        (HazenSheet.Walk, 9) => HazenPose.Run,

        (HazenSheet.Wall, 1 or 2 or 3 or 4) => HazenPose.ClimbA,
        (HazenSheet.Wall, 5 or 6 or 7 or 8) => HazenPose.ClimbB,
        (HazenSheet.Wall, 9) => HazenPose.Shock,

        (HazenSheet.Climb, 1 or 2 or 4 or 5) => HazenPose.ClimbA,
        (HazenSheet.Climb, 3 or 6 or 8) => HazenPose.ClimbB,
        (HazenSheet.Climb, 7) => HazenPose.SitLedge,
        (HazenSheet.Climb, 9) => HazenPose.FallAir,

        (HazenSheet.Jump, 1) => HazenPose.ThreeQuarter,
        (HazenSheet.Jump, 2 or 3 or 4 or 7) => HazenPose.JumpUp,
        (HazenSheet.Jump, 5 or 9) => HazenPose.Laugh,
        (HazenSheet.Jump, 6 or 8) => HazenPose.FallAir,

        (HazenSheet.Fall, 1 or 2 or 3) => HazenPose.FallAir,
        (HazenSheet.Fall, 4 or 5 or 6) => HazenPose.FallFlat,
        (HazenSheet.Fall, 7 or 8) => HazenPose.ExhaustedSit,
        (HazenSheet.Fall, 9) => HazenPose.Laugh,

        (HazenSheet.Splat, _) => HazenPose.SplatWall,

        (HazenSheet.Rest, 1) => HazenPose.Drool,
        (HazenSheet.Rest, 2 or 3 or 4 or 5) => HazenPose.ExhaustedSit,
        (HazenSheet.Rest, 6 or 7 or 8) => HazenPose.Sleep,
        (HazenSheet.Rest, 9) => HazenPose.Laugh,

        (HazenSheet.Mood, 1) => HazenPose.Smirk,
        (HazenSheet.Mood, 2) => HazenPose.Laugh,
        (HazenSheet.Mood, 3) => HazenPose.Angry,
        (HazenSheet.Mood, 4) => HazenPose.Pout,
        (HazenSheet.Mood, 5) => HazenPose.Shock,
        (HazenSheet.Mood, 6 or 7 or 8) => HazenPose.Cry,
        (HazenSheet.Mood, 9) => HazenPose.PetBliss,

        (HazenSheet.Touch, 1 or 2) => HazenPose.ThreeQuarter,
        (HazenSheet.Touch, 3) => HazenPose.PetBliss,
        (HazenSheet.Touch, 4) => HazenPose.Dragged,
        (HazenSheet.Touch, 5) => HazenPose.Shock,
        (HazenSheet.Touch, 6) => HazenPose.Angry,
        (HazenSheet.Touch, 7) => HazenPose.Wave,
        (HazenSheet.Touch, 8 or 9) => HazenPose.Smirk,

        (HazenSheet.Play, 1 or 2 or 3) => HazenPose.Eat,
        (HazenSheet.Play, 4 or 5 or 6) => HazenPose.Laugh,
        (HazenSheet.Play, 7 or 8 or 9) => HazenPose.Cry,

        _ => HazenPose.Front
    };

    private static HazenPoseSpec ResolveFloorBounce(PetRuntimeState rt)
    {
        var speed = rt.BounceLaunchSpeed;
        var strength = Math.Clamp(speed / 420.0, 0.2, 1.15);
        if (rt.FloorContactSeconds > 0)
        {
            var remaining = rt.FloorContactSeconds / DesktopWorldEngine.BounceContactDuration(speed);
            var squash = strength * (0.10 * remaining + 0.25 * Math.Sin(Math.PI * remaining));
            return Spec(
                HazenSheet.Fall,
                4,
                rt.FacingRight,
                shadowScaleX: 1.35 + squash,
                scaleXOverride: 1.0 + squash * 0.70,
                scaleYOverride: Math.Max(0.62, 1.0 - squash));
        }

        var phase = Math.Clamp((1.0 + rt.VelocityY / Math.Max(1.0, speed)) * 0.5, 0.0, 1.0);
        var lift = Math.Sin(Math.PI * phase);
        var pitch = -Math.Sin(2.0 * Math.PI * phase) * strength * 18.0;
        var frame = phase switch
        {
            < 0.12 or > 0.86 => 4,
            < 0.34 when speed >= 170 => 5,
            _ when speed >= 225 => 3,
            _ when speed >= 150 => 5,
            _ => 4
        };

        return Spec(
            HazenSheet.Fall,
            frame,
            rt.FacingRight,
            extraTiltDegrees: rt.FacingRight ? pitch : -pitch,
            hideShadow: true,
            scaleXOverride: 1.0 - 0.08 * lift * strength,
            scaleYOverride: 1.0 + 0.14 * lift * strength);
    }

    public static HazenPoseSpec Resolve(
        PetEntity pet,
        PetRuntimeState rt,
        double elapsedSec,
        bool pointerHovering = false,
        bool laserActive = false)
    {
        bool flip = rt.FacingRight;

        // 1. Dragged by user (touch 4: Bị nhấc -> touch 5: Giãy giụa -> touch 6: Dỗi)
        if (rt.IsDragging)
        {
            var swingSpeed = Math.Abs(rt.DragSmoothVelocityX);
            int frame;
            if (swingSpeed > 26.0)
            {
                frame = 5;
            }
            else if (rt.HazenDragElapsed < 0.55)
            {
                frame = 4;
            }
            else if (rt.HazenDragElapsed < 2.2)
            {
                frame = ((int)(rt.HazenDragElapsed * 2.4) % 2 == 0) ? 5 : 4;
            }
            else
            {
                frame = 6;
            }

            return Spec(HazenSheet.Touch, frame, flip, hideShadow: true);
        }

        // 1b. Wall / Window-edge splat compression & 9-frame sticky slide / ricochet
        if (rt.IsWallSplatted)
        {
            var progress = Math.Clamp(rt.WallSplatElapsed / Math.Max(0.01, rt.WallSplatDuration), 0.0, 1.0);
            var impactDecay = Math.Exp(-rt.WallSplatElapsed * 8.5);
            var jitterY = Math.Sin(rt.WallSplatElapsed * 56.0) * 0.03 * impactDecay;
            int splatFrame = rt.IsWallRebound ? progress switch
            {
                < 0.25 => 1,
                < 0.55 => 2,
                < 0.80 => 3,
                _ => 9
            } : progress switch
            {
                < 0.06 => 1,
                < 0.15 => 2,
                < 0.26 => 3,
                < 0.36 => 4,
                < 0.54 => 5,
                < 0.68 => 6,
                < 0.81 => 7,
                < 0.93 => 8,
                _ => 9
            };
            var impactPower = Math.Clamp(rt.WallSplatImpactSpeed / 1150.0, 0.38, 1.20);
            var squish = rt.IsWallRebound
                ? Math.Sin(Math.Min(1.0, progress * 1.15) * Math.PI) * impactPower
                : 0.0;
            // Splat frames are aligned against the LEFT wall; flip when hitting the RIGHT wall.
            return Spec(
                HazenSheet.Splat,
                splatFrame,
                flipHorizontal: rt.WallSplatSide > 0,
                offsetXRatio: rt.IsWallRebound ? rt.WallSplatSide * (0.04 * squish) : 0.0,
                offsetYRatio: jitterY,
                hideShadow: true,
                scaleXOverride: rt.IsWallRebound ? Math.Clamp(1.0 - 0.16 * squish, 0.74, 1.0) : 1.0,
                scaleYOverride: rt.IsWallRebound ? Math.Clamp(1.0 + 0.14 * squish, 1.0, 1.24) : 1.0);
        }

        // 1c. Floor skidding face-down after throw
        if (rt.IsFloorSkidding)
        {
            var drag = Math.Clamp(Math.Abs(rt.VelocityX) / 600.0, 0.0, 1.0);
            return Spec(
                HazenSheet.Fall,
                4,
                rt.FacingRight,
                shadowScaleX: 1.32 + 0.12 * drag,
                scaleXOverride: 1.0 + 0.14 * drag,
                scaleYOverride: 1.0 - 0.16 * drag);
        }

        // 1d. Mid-air ballistic throw & floor bounce
        if (rt.IsThrown)
        {
            if (rt.BounceLaunchSpeed > 0)
            {
                return ResolveFloorBounce(rt);
            }

            if (rt.ThrowLandingBlend > 0)
            {
                var reach = rt.ThrowLandingBlend;
                var pitch = (rt.FacingRight ? 1 : -1) * 22.0 * (1.0 - reach);
                return Spec(
                    HazenSheet.Fall,
                    3,
                    rt.FacingRight,
                    extraTiltDegrees: pitch - rt.DynamicTiltDegrees,
                    hideShadow: true,
                    scaleXOverride: 1.0 + reach * 0.10,
                    scaleYOverride: 1.0 - reach * 0.10);
            }

            if (rt.IsWallRebound)
            {
                return Spec(HazenSheet.Climb, 9, rt.WallSplatSide > 0, hideShadow: true);
            }

            bool flyingRight = Math.Abs(rt.VelocityX) > 15.0 ? rt.VelocityX > 0 : flip;
            bool fastHorizontal = Math.Abs(rt.VelocityX) > Math.Abs(rt.VelocityY) * 1.15 && Math.Abs(rt.VelocityX) > 420.0;
            if (fastHorizontal)
            {
                double slopeDeg = Math.Atan2(rt.VelocityY, Math.Max(1.0, Math.Abs(rt.VelocityX))) * (180.0 / Math.PI);
                double flightTilt = flyingRight ? slopeDeg : -slopeDeg;
                return Spec(
                    HazenSheet.Fall,
                    3,
                    flyingRight,
                    extraTiltDegrees: flightTilt - rt.DynamicTiltDegrees,
                    hideShadow: true,
                    scaleXOverride: 1.08,
                    scaleYOverride: 0.94);
            }

            var speed = Math.Sqrt(rt.VelocityX * rt.VelocityX + rt.VelocityY * rt.VelocityY);
            var stretch = Math.Clamp((speed - 350.0) / 2200.0, 0.0, 0.14);
            return Spec(
                HazenSheet.Climb,
                9,
                flyingRight,
                hideShadow: true,
                scaleXOverride: 1.0 - stretch * 0.42,
                scaleYOverride: 1.0 + stretch * 0.70);
        }

        // 2. Hand slip on window edge (wall 9: Tuột tay)
        if (rt.HazenAction == HazenActivity.WallSlip)
        {
            var t = ActionProgress(rt);
            var side = rt.HazenLastClimbSide != 0 ? rt.HazenLastClimbSide : (flip ? -1 : 1);
            bool slipFlip = side < 0;
            return Spec(
                HazenSheet.Wall,
                9,
                slipFlip,
                offsetXRatio: side * 0.08 * t,
                offsetYRatio: 0.14 * t,
                extraTiltDegrees: side * 9.0 * t,
                hideShadow: true);
        }

        // 3. Vertical window edge crawling & hop-climbing + 4-stage top-corner mantle
        if (rt.IsClimbingEdge)
        {
            var side = rt.ClimbSide;
            bool wallFlip = side < 0;

            if (rt.HazenMantleProgress > 0.001 || rt.Gesture != WindowGesture.Climb)
            {
                var m = Math.Clamp(rt.HazenMantleProgress, 0.0, 1.0);
                int mantleFrame = m < 0.25 ? 4 : m < 0.52 ? 5 : m < 0.80 ? 6 : 7;
                double mantleOffsetY = mantleFrame switch
                {
                    4 => MantleHangOffsetYRatio,
                    5 => MantlePullOffsetYRatio,
                    6 => MantleHookOffsetYRatio,
                    _ => WindowSitOffsetYRatio
                };
                return Spec(
                    HazenSheet.Climb,
                    mantleFrame,
                    wallFlip,
                    offsetYRatio: mantleOffsetY,
                    hideShadow: true);
            }

            if (rt.ClimbProgress < WallGrabIntroSeconds)
            {
                return Spec(HazenSheet.Climb, 1, wallFlip, hideShadow: true);
            }

            var climbTime = Math.Max(0.0, rt.ClimbProgress - WallGrabIntroSeconds);
            var phase = (climbTime % WallCycleSeconds) / WallCycleSeconds;
            var (wallFrame, springGap) = ResolveWallCyclePose(phase);

            double nearTopDamp = 1.0;
            if (rt.DestinationWindow is { } dw)
            {
                var size = DesktopWorldEngine.GetPetSize(pet);
                nearTopDamp = Math.Clamp((pet.PositionY - dw.Top) / Math.Max(1.0, size * 0.45), 0.0, 1.0);
            }
            double offsetX = side * springGap * nearTopDamp;
            return Spec(
                HazenSheet.Wall,
                wallFrame,
                wallFlip,
                offsetXRatio: offsetX,
                hideShadow: true);
        }

        // 4. Free-fall through the air (climb 9: Rơi hoảng hốt, or jump 6 for soft short hop)
        if (rt.IsFalling)
        {
            bool hardFall = rt.VelocityY > 85.0 || rt.AnimationState == PetAnimationState.Dragged;
            return Spec(
                hardFall ? HazenSheet.Climb : HazenSheet.Jump,
                hardFall ? 9 : 6,
                flip,
                hideShadow: true);
        }

        // 5. Parabolic jump-climb onto window (jump 2 -> 3 -> 4 -> 5 -> 6 -> 7)
        if (rt.IsJumpClimbing)
        {
            var t = Math.Clamp(rt.JumpElapsedSeconds / Math.Max(0.2, rt.JumpDurationSeconds), 0.0, 1.0);
            int jFrame = t < 0.14 ? 2 : t < 0.28 ? 3 : t < 0.46 ? 4 : t < 0.68 ? 5 : t < 0.90 ? 6 : 7;
            return Spec(HazenSheet.Jump, jFrame, flip, hideShadow: true);
        }

        // 5b. Parabolic jump-dodge vaulting cleanly over another pet
        if (rt.IsDodgeJumping)
        {
            var t = Math.Clamp(rt.DodgeJumpElapsed / Math.Max(0.15, rt.DodgeJumpDuration), 0.0, 1.0);
            int jFrame = t < 0.12 ? 2 : t < 0.24 ? 3 : t < 0.44 ? 4 : t < 0.68 ? 5 : t < 0.88 ? 6 : t < 0.96 ? 7 : 8;
            bool airborne = t is >= 0.12 and < 0.92;
            return Spec(HazenSheet.Jump, jFrame, flip, hideShadow: airborne || rt.IsPerchedOnWindow);
        }

        // 5c. Brief bump/collision recoil reaction (shock -> brake)
        if (rt.CollisionBumpRemainingSeconds > 0 && !rt.PairSceneId.HasValue)
        {
            return rt.CollisionBumpRemainingSeconds > 0.18
                ? Spec(HazenSheet.Mood, 5, flip, hideShadow: rt.IsPerchedOnWindow)
                : Spec(HazenSheet.Walk, 9, flip, hideShadow: rt.IsPerchedOnWindow);
        }

        // 6. Playground rides
        if (rt.OnRide)
        {
            if (rt.LadderFrame > 0)
            {
                return Spec(HazenSheet.Climb, rt.LadderFrame == 1 ? 2 : 3, flip, hideShadow: true);
            }

            return rt.Pose switch
            {
                RidePose.Seated => Spec(HazenSheet.Climb, 7, flip, hideShadow: true),
                RidePose.Sliding => Spec(HazenSheet.Jump, 5, flip, hideShadow: true),
                RidePose.Landing => Spec(HazenSheet.Jump, 8, flip, hideShadow: true),
                _ => ResolveWalkPose(rt, flip, hideShadow: true)
            };
        }

        // 7. Explicit Hazen Activities & Expressions
        if (rt.PairHazenPoseOverride is { } pairPose)
        {
            return pairPose;
        }

        if (rt.HazenAction != HazenActivity.None)
        {
            return ResolveActivityPose(rt, flip, rt.IsPerchedOnWindow);
        }

        // 8. Hurt fallback
        if (rt.AnimationState == PetAnimationState.Hurt)
        {
            var f = Math.Clamp(1.0 - rt.ActionLockRemainingSeconds / Math.Max(0.2, DesktopWorldEngine.HurtDurationSeconds), 0.0, 1.0);
            int frame = f < 0.24 ? 4 : f < 0.46 ? 5 : f < 0.66 ? 6 : f < 0.80 ? 7 : f < 0.92 ? 8 : 9;
            double shadowScale = frame is 4 or 5 or 6 ? 1.28 : 1.0;
            return Spec(HazenSheet.Fall, frame, flip, shadowScaleX: shadowScale, hideShadow: rt.IsPerchedOnWindow);
        }

        // 9. Sleeping (rest 6: Ngáp -> rest 7: Ngủ ngồi -> rest 8: Ngủ nằm cuộn)
        if (rt.AnimationState == PetAnimationState.Sleep || pet.IsOnSleepBed)
        {
            int sleepFrame = rt.HazenSleepElapsed < 0.75 ? 6 : rt.HazenSleepElapsed < 1.55 ? 7 : 8;
            return Spec(
                HazenSheet.Rest,
                sleepFrame,
                flip,
                shadowScaleX: sleepFrame == 8 ? 1.24 : 1.05,
                hideShadow: rt.IsPerchedOnWindow,
                useBreathing: true);
        }

        // 10. Eating (play 1: Cắn cơm -> play 2: Nhai -> play 3: Uống nước)
        if (rt.AnimationState == PetAnimationState.Eat)
        {
            int eatStep = (int)Math.Floor(elapsedSec * 2.2) % 5;
            int playFrame = eatStep switch
            {
                0 or 2 => 1,
                1 or 3 => 2,
                _ => 3
            };
            return Spec(HazenSheet.Play, playFrame, flip, hideShadow: rt.IsPerchedOnWindow);
        }

        // 11. Sick (mood 6: Rưng rưng -> mood 7: Khóc òa -> play 8: Lau lệ -> rest 3: Tủi thân)
        if (rt.AnimationState == PetAnimationState.Sick || pet.IsSick)
        {
            int sickStep = (int)Math.Floor(elapsedSec * 0.55) % 4;
            return sickStep switch
            {
                0 => Spec(HazenSheet.Mood, 6, flip, hideShadow: rt.IsPerchedOnWindow, useBreathing: true),
                1 => Spec(HazenSheet.Mood, 7, flip, hideShadow: rt.IsPerchedOnWindow),
                2 => Spec(HazenSheet.Play, 8, flip, hideShadow: rt.IsPerchedOnWindow),
                _ => Spec(HazenSheet.Rest, 3, flip, hideShadow: rt.IsPerchedOnWindow, useBreathing: true)
            };
        }

        // 12. Perched on window ledge
        if (rt.IsPerchedOnWindow && rt.AnimationState != PetAnimationState.Walk)
        {
            switch (rt.Gesture)
            {
                case WindowGesture.Balance:
                    return Spec(HazenSheet.Climb, 8, flip, hideShadow: true);
                case WindowGesture.Peek:
                    return Spec(HazenSheet.Jump, 1, flip, hideShadow: true);
                case WindowGesture.Sit:
                {
                    var gentleSway = Math.Sin(elapsedSec * 1.45) * 1.4;
                    return Spec(
                        HazenSheet.Climb,
                        7,
                        flip,
                        offsetYRatio: WindowSitOffsetYRatio,
                        extraTiltDegrees: gentleSway,
                        hideShadow: true,
                        useBreathing: true);
                }
            }
        }

        // 13. Happy (bathing, playing, celebrating)
        if (rt.AnimationState == PetAnimationState.Happy)
        {
            if (rt.IsBathing)
            {
                int bathFrame = ((int)Math.Floor(elapsedSec * 1.6) % 2 == 0) ? 2 : 1;
                return Spec(HazenSheet.Mood, bathFrame, flip, hideShadow: true);
            }
            int happyStep = (int)Math.Floor(elapsedSec * 2.0) % 3;
            int mFrame = happyStep == 0 ? 1 : happyStep == 1 ? 2 : 9;
            return Spec(HazenSheet.Mood, mFrame, flip, hideShadow: rt.IsPerchedOnWindow);
        }

        // 14. Laser stalking close-up (touch 8: Rón rén chụp)
        if (laserActive && rt.AnimationState == PetAnimationState.Walk && Math.Abs(rt.VelocityX) > 95.0)
        {
            int sneakStep = (int)Math.Floor(rt.HazenWalkPhase) % 2;
            if (sneakStep == 0)
            {
                return Spec(HazenSheet.Touch, 8, flip, hideShadow: rt.IsPerchedOnWindow, poseOverride: HazenPose.Run);
            }
        }

        // 15. Walking / Running
        if (rt.AnimationState == PetAnimationState.Walk)
        {
            return ResolveWalkPose(rt, flip, hideShadow: rt.IsPerchedOnWindow, laserActive: laserActive);
        }

        // 16. Pointer hover curiosity (touch 1: Ngước nhìn tò mò!)
        if (pointerHovering)
        {
            return Spec(HazenSheet.Touch, 1, flip, hideShadow: rt.IsPerchedOnWindow, useBreathing: true);
        }

        // 17. Calm idle: signature blank deadpan stare (walk 1) + occasional drooling head-scratch (rest 1)
        int idleBucket = (int)Math.Floor(elapsedSec * 0.25) % 6;
        if (idleBucket == 4)
        {
            return Spec(HazenSheet.Rest, 1, flip, hideShadow: rt.IsPerchedOnWindow, useBreathing: true);
        }
        return Spec(HazenSheet.Walk, 1, flip, hideShadow: rt.IsPerchedOnWindow, useBreathing: true);
    }

    private static HazenPoseSpec ResolveWalkPose(
        PetRuntimeState rt,
        bool flip,
        bool hideShadow,
        bool laserActive = false)
    {
        bool running = laserActive || Math.Abs(rt.VelocityX) > 125.0;
        if (running)
        {
            var waddle = Math.Sin(rt.HazenWalkPhase * Math.PI);
            int step = ((int)Math.Floor(rt.HazenWalkPhase) % 2 + 2) % 2;
            return Spec(
                HazenSheet.Walk,
                step == 0 ? 3 : 6,
                flip,
                extraTiltDegrees: waddle * 4.0,
                hideShadow: hideShadow,
                poseOverride: step == 0 ? HazenPose.Run : HazenPose.WalkB);
        }

        // 12-frame V2 walk loop (walk/00.png..11.png): map HazenWalkPhase in [0, 2) -> floor(phase * 6) in [0..11].
        // Drawn facing left with ground anchor (128, 250); flip full frame when facing right.
        // Strictly zero Y-bounce and zero center rotation during normal walking (ground & window ledges).
        int walkFrame = ((int)Math.Floor(rt.HazenWalkPhase * 6.0) % WalkFrameCount + WalkFrameCount) % WalkFrameCount;
        return Spec(
            HazenSheet.Walk,
            walkFrame < 6 ? 4 : 7,
            flip,
            offsetXRatio: 0.0,
            offsetYRatio: 0.0,
            extraTiltDegrees: 0.0,
            hideShadow: hideShadow,
            walkFrame: walkFrame,
            poseOverride: walkFrame < 6 ? HazenPose.WalkA : HazenPose.WalkB);
    }

    private static HazenPoseSpec ResolveActivityPose(PetRuntimeState rt, bool flip, bool onWindow)
    {
        var t = ActionProgress(rt);
        switch (rt.HazenAction)
        {
            case HazenActivity.Trip:
            {
                // Full 9-frame trip & recovery: fall 1..9
                int frame = t < 0.08 ? 1
                    : t < 0.16 ? 2
                    : t < 0.25 ? 3
                    : t < 0.39 ? 4
                    : t < 0.53 ? 5
                    : t < 0.67 ? 6
                    : t < 0.78 ? 7
                    : t < 0.89 ? 8
                    : 9;
                double hopY = frame == 3 ? -0.10 : 0.0;
                double shadowScale = frame is 4 or 5 or 6 ? 1.32 : 1.0;
                return Spec(HazenSheet.Fall, frame, flip, offsetYRatio: hopY, shadowScaleX: shadowScale, hideShadow: onWindow);
            }

            case HazenActivity.FallRecover:
            {
                int frame = t < 0.18 ? 4
                    : t < 0.36 ? 5
                    : t < 0.54 ? 6
                    : t < 0.70 ? 7
                    : t < 0.86 ? 8
                    : 9;
                double shadowScale = frame is 4 or 5 or 6 ? 1.32 : 1.0;
                return Spec(HazenSheet.Fall, frame, flip, shadowScaleX: shadowScale, hideShadow: onWindow);
            }

            case HazenActivity.Mantle:
            {
                int frame = t < 0.25 ? 4 : t < 0.52 ? 5 : t < 0.80 ? 6 : 7;
                double offsetY = frame switch
                {
                    4 => MantleHangOffsetYRatio,
                    5 => MantlePullOffsetYRatio,
                    6 => MantleHookOffsetYRatio,
                    _ => WindowSitOffsetYRatio
                };
                return Spec(HazenSheet.Climb, frame, flip, offsetYRatio: offsetY, hideShadow: true);
            }

            case HazenActivity.SitRest:
            {
                // Stand -> crouch -> hug knees -> chin rest -> sigh -> hug knees -> stand (rest 2,3,4,5,4,3,2)
                int frame = t < 0.11 ? 2
                    : t < 0.28 ? 3
                    : t < 0.48 ? 4
                    : t < 0.68 ? 5
                    : t < 0.82 ? 4
                    : t < 0.92 ? 3
                    : 2;
                return Spec(HazenSheet.Rest, frame, flip, shadowScaleX: 1.14, hideShadow: onWindow, useBreathing: frame is 3 or 4 or 5);
            }

            case HazenActivity.WakeStretch:
            {
                int frame = t < 0.78 ? 9 : 1;
                return Spec(HazenSheet.Rest, frame, flip, hideShadow: onWindow);
            }

            case HazenActivity.MirrorSuy:
            {
                // Look in mirror -> shocked -> wipe tears -> wipe face -> teary quiver
                if (t < 0.24) return Spec(HazenSheet.Play, 7, flip, hideShadow: onWindow);
                if (t < 0.38) return Spec(HazenSheet.Mood, 5, flip, hideShadow: onWindow);
                if (t < 0.64) return Spec(HazenSheet.Play, 8, flip, hideShadow: onWindow);
                if (t < 0.84) return Spec(HazenSheet.Play, 9, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 6, flip, hideShadow: onWindow);
            }

            case HazenActivity.BallPlay:
            {
                // Hold ball -> wind up throw -> hold -> kick ball -> big laughing tears!
                if (t < 0.22) return Spec(HazenSheet.Play, 4, flip, hideShadow: onWindow);
                if (t < 0.44) return Spec(HazenSheet.Play, 5, flip, hideShadow: onWindow);
                if (t < 0.60) return Spec(HazenSheet.Play, 4, flip, hideShadow: onWindow);
                if (t < 0.82) return Spec(HazenSheet.Play, 6, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 2, flip, hideShadow: onWindow);
            }

            case HazenActivity.PetBliss:
            {
                // Look up -> bow -> petted bliss -> smirk -> heart hands!
                if (t < 0.14) return Spec(HazenSheet.Touch, 1, flip, hideShadow: onWindow);
                if (t < 0.38) return Spec(HazenSheet.Touch, 2, flip, hideShadow: onWindow);
                if (t < 0.62) return Spec(HazenSheet.Touch, 3, flip, hideShadow: onWindow);
                if (t < 0.80) return Spec(HazenSheet.Mood, 1, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 9, flip, hideShadow: onWindow, useBreathing: true);
            }

            case HazenActivity.GreetWave:
            {
                if (t < 0.48) return Spec(HazenSheet.Touch, 7, flip, hideShadow: onWindow);
                if (t < 0.74) return Spec(HazenSheet.Mood, 1, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 9, flip, hideShadow: onWindow);
            }

            case HazenActivity.AngryMood:
            {
                // Sulking arms crossed -> puffed cheeks -> hide face -> quiver lip
                int frame = t < 0.25 ? 3 : t < 0.55 ? 4 : t < 0.80 ? 8 : 6;
                return Spec(
                    HazenSheet.Mood,
                    frame,
                    flip,
                    offsetXRatio: frame is 3 or 4 ? Math.Sin(t * Math.PI * 10.0) * 0.015 : 0.0,
                    hideShadow: onWindow);
            }

            case HazenActivity.TongueHunt:
            {
                // Spot target -> crouch/grab -> stick tongue out! -> crouch -> sulk
                if (t < 0.16) return Spec(HazenSheet.Touch, 1, flip, hideShadow: onWindow);
                if (t < 0.42) return Spec(HazenSheet.Touch, 8, flip, hideShadow: onWindow);
                if (t < 0.66) return Spec(HazenSheet.Touch, 9, flip, hideShadow: onWindow);
                if (t < 0.82) return Spec(HazenSheet.Touch, 8, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 3, flip, hideShadow: onWindow);
            }

            case HazenActivity.SnackBreak:
            {
                // Bite rice ball -> chew -> sip water -> heart hands!
                if (t < 0.24) return Spec(HazenSheet.Play, 1, flip, hideShadow: onWindow);
                if (t < 0.48) return Spec(HazenSheet.Play, 2, flip, hideShadow: onWindow);
                if (t < 0.80) return Spec(HazenSheet.Play, 3, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 9, flip, hideShadow: onWindow);
            }

            case HazenActivity.LandingCelebrate:
            {
                int frame = t < 0.35 ? 8 : 9;
                return Spec(HazenSheet.Jump, frame, flip, hideShadow: onWindow);
            }

            case HazenActivity.Braking:
                return Spec(HazenSheet.Walk, 9, flip, hideShadow: onWindow);

            case HazenActivity.HeadScratch:
            case HazenActivity.DroolDaze:
            {
                if (t < 0.20) return Spec(HazenSheet.Walk, 1, flip, hideShadow: onWindow, useBreathing: true);
                if (t < 0.72) return Spec(HazenSheet.Rest, 1, flip, hideShadow: onWindow, useBreathing: true);
                return Spec(HazenSheet.Touch, 1, flip, hideShadow: onWindow, useBreathing: true);
            }

            case HazenActivity.LaughMood:
            {
                if (t < 0.48) return Spec(HazenSheet.Mood, 2, flip, offsetYRatio: -Math.Abs(Math.Sin(t * Math.PI * 5.0)) * 0.035, hideShadow: onWindow);
                if (t < 0.76) return Spec(HazenSheet.Mood, 1, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 9, flip, hideShadow: onWindow);
            }

            case HazenActivity.CryMood:
            {
                if (t < 0.22) return Spec(HazenSheet.Mood, 6, flip, hideShadow: onWindow);
                if (t < 0.56) return Spec(HazenSheet.Mood, 7, flip, hideShadow: onWindow);
                if (t < 0.82) return Spec(HazenSheet.Play, 8, flip, hideShadow: onWindow);
                return Spec(HazenSheet.Mood, 8, flip, hideShadow: onWindow);
            }

            case HazenActivity.SmirkMood:
                return Spec(HazenSheet.Mood, 1, flip, hideShadow: onWindow, useBreathing: true);

            case HazenActivity.PoutMood:
                return Spec(HazenSheet.Mood, t < 0.65 ? 4 : 9, flip, hideShadow: onWindow, useBreathing: true);

            case HazenActivity.ShockMood:
                return Spec(HazenSheet.Mood, 5, flip, hideShadow: onWindow);

            case HazenActivity.ExhaustedSit:
            {
                int frame = t < 0.35 ? 3 : t < 0.75 ? 4 : 5;
                return Spec(HazenSheet.Rest, frame, flip, shadowScaleX: 1.16, hideShadow: onWindow, useBreathing: true);
            }

            case HazenActivity.FrogLeap:
            {
                int jFrame = t < 0.14 ? 2
                    : t < 0.28 ? 3
                    : t < 0.48 ? 4
                    : t < 0.70 ? 5
                    : t < 0.90 ? 6
                    : 7;
                bool airborne = t is >= 0.16 and < 0.92;
                return Spec(HazenSheet.Jump, jFrame, flip, hideShadow: airborne || onWindow);
            }

            case HazenActivity.ScreenWallClimb:
            {
                if (!rt.HazenScreenWallReachedEdge)
                {
                    return ResolveWalkPose(rt, flip, hideShadow: onWindow);
                }

                bool wallFlip = rt.HazenScreenWallSide > 0;
                if (rt.HazenScreenWallClimbTime < WallGrabIntroSeconds)
                {
                    return Spec(HazenSheet.Climb, 1, wallFlip, hideShadow: true);
                }

                var climbTime = Math.Max(0.0, rt.HazenScreenWallClimbTime - WallGrabIntroSeconds);
                var phase = (climbTime % WallCycleSeconds) / WallCycleSeconds;
                var (wallFrame, springGap) = ResolveWallCyclePose(phase);
                double offsetX = -rt.HazenScreenWallSide * springGap;
                return Spec(HazenSheet.Wall, wallFrame, wallFlip, offsetXRatio: offsetX, hideShadow: true);
            }

            default:
                return Spec(HazenSheet.Walk, 1, flip, hideShadow: onWindow, useBreathing: true);
        }
    }

    private static (int Frame, double SpringGap) ResolveWallCyclePose(double normalizedPhase)
    {
        if (normalizedPhase < 0.09) return (1, 0.0);       // Nhìn lên / co gối
        if (normalizedPhase < 0.18) return (2, 0.0);       // Bám
        if (normalizedPhase < 0.27) return (3, 0.0);       // Đạp
        if (normalizedPhase < 0.36) return (7, 0.0);       // Kéo một tay
        if (normalizedPhase < 0.45) return (8, 0.0);       // Co gối bám lại
        if (normalizedPhase < 0.53) return (2, 0.0);       // Bám
        if (normalizedPhase < 0.58) return (1, 0.0);       // Co người chuẩn bị bật
        if (normalizedPhase < 0.62) return (4, 0.0);       // Rướn hết sức
        if (normalizedPhase < 0.78)
        {
            var u = (normalizedPhase - 0.62) / 0.16;
            return (5, 0.15 * Math.Sin(Math.PI * Math.Clamp(u, 0.0, 1.0))); // Treo hai tay bật lên!
        }
        if (normalizedPhase < 0.87)
        {
            var u = (normalizedPhase - 0.78) / 0.09;
            return (6, 0.06 * (1.0 - Math.Clamp(u, 0.0, 1.0))); // Đạp hụt / bắt mép!
        }
        if (normalizedPhase < 0.94) return (7, 0.0);       // Kéo một tay
        return (8, 0.0);                                    // Co gối bám lại
    }

    private static double ActionProgress(PetRuntimeState rt) =>
        Math.Clamp(rt.HazenActionElapsed / Math.Max(0.05, rt.HazenActionDuration), 0.0, 1.0);
}

public sealed partial class DesktopWorldEngine
{
    public void StartHazenActivity(
        PetEntity pet,
        HazenActivity activity,
        double durationSeconds,
        string? speech = null,
        string? emotionIcon = null,
        string? quirkEffect = null)
    {
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.Stage == GrowthStage.Egg)
        {
            return;
        }

        var rt = GetOrCreateRuntime(pet);
        StartHazenActivityInternal(pet, rt, activity, durationSeconds, speech, emotionIcon, quirkEffect);
    }

    private void StartHazenActivityInternal(
        PetEntity pet,
        PetRuntimeState rt,
        HazenActivity activity,
        double durationSeconds,
        string? speech = null,
        string? emotionIcon = null,
        string? quirkEffect = null)
    {
        rt.HazenAction = activity;
        rt.HazenActionElapsed = 0.0;
        rt.HazenActionDuration = Math.Max(0.18, durationSeconds);
        rt.HazenActionCooldown = Math.Max(rt.HazenActionCooldown, durationSeconds + 1.4);

        if (activity is not (HazenActivity.Braking or HazenActivity.WallSlip or HazenActivity.Mantle or HazenActivity.FallRecover or HazenActivity.FrogLeap or HazenActivity.ScreenWallClimb))
        {
            rt.VelocityX = 0;
            rt.VelocityY = 0;
            rt.TargetVelocityX = 0;
            rt.TargetVelocityY = 0;
            rt.HopOffsetY = 0;
        }

        if (!string.IsNullOrWhiteSpace(quirkEffect))
        {
            rt.ActiveQuirkEffect = quirkEffect;
            rt.QuirkRemainingSeconds = Math.Max(rt.QuirkRemainingSeconds, durationSeconds);
        }

        if (!string.IsNullOrWhiteSpace(speech))
        {
            TriggerSpeech(pet.Id, speech, emotionIcon, Math.Clamp(durationSeconds, 1.8, 3.6));
        }
    }

    private static void ClearHazenActivity(PetRuntimeState rt)
    {
        rt.HazenAction = HazenActivity.None;
        rt.HazenActionElapsed = 0.0;
        rt.HazenActionDuration = 0.0;
        rt.HazenScreenWallReachedEdge = false;
        rt.HazenScreenWallClimbTime = 0.0;
    }

    public bool TriggerHazenManualAction(PetEntity pet, HazenActivity activity)
    {
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsInHouse)
        {
            return false;
        }

        var rt = GetOrCreateRuntime(pet);
        InterruptPairScene(pet, _lastWorkArea);
        ClearDestination(rt);
        rt.IsBathing = false;
        rt.IsFalling = false;
        rt.IsThrown = false;
        rt.IsWallSplatted = false;
        rt.IsFloorSkidding = false;
        rt.ActionLockRemainingSeconds = 0;

        if (activity == HazenActivity.FrogLeap)
        {
            rt.IsPerchedOnWindow = false;
            StartHazenEggLeap(pet, rt, new WorkAreaRect(0, 0, Math.Max(1280, pet.PositionX + 360), Math.Max(720, pet.PositionY + 120)));
            return true;
        }

        if (activity == HazenActivity.ScreenWallClimb)
        {
            rt.IsPerchedOnWindow = false;
            StartHazenScreenWallClimb(pet, rt, new WorkAreaRect(0, 0, Math.Max(1280, pet.PositionX + 360), Math.Max(720, pet.PositionY + 120)));
            return true;
        }

        if (activity == HazenActivity.WallSlip)
        {
            TriggerHazenWallSlip(pet, rt);
            return true;
        }

        var (dur, speech, icon, fx, anim) = activity switch
        {
            HazenActivity.SmirkMood => (2.8, "Heh... biết gì chưa? 😏", null, "sparkle", PetAnimationState.Idle),
            HazenActivity.CryMood => (3.8, "Hu hu hu!! Trứng tủi thân quá!!", null, "tears", PetAnimationState.Idle),
            HazenActivity.PoutMood => (2.6, "Phồng má giận rồi đó nha~ ♥", "heart", null, PetAnimationState.Idle),
            HazenActivity.DroolDaze => (3.0, "Ủa... nãy định làm gì quên mất rồi...", null, null, PetAnimationState.Idle),
            HazenActivity.HeadScratch => (2.8, "Gãi đầu... não trứng hơi lag xíu...", null, null, PetAnimationState.Idle),
            HazenActivity.LaughMood => (2.8, "HÁ HÁ HÁ!! Ôm bụng cười ra nước mắt!!", "sparkle", "sparkle", PetAnimationState.Happy),
            HazenActivity.AngryMood => (3.6, "Hứ!! Khoanh tay dỗi trứng rồi nha!!", null, null, PetAnimationState.Idle),
            HazenActivity.ShockMood => (2.4, "ỦA CÁI GÌ VẬY TRỜI?!", null, "sparkle", PetAnimationState.Idle),
            HazenActivity.ExhaustedSit => (3.6, "Hết pin rồi... cho trứng ngồi thở...", null, null, PetAnimationState.Idle),
            HazenActivity.GreetWave => (2.8, "Hé lô~ Trứng Bắc Thảo tới đây! ♥", "heart", "sparkle", PetAnimationState.Happy),
            HazenActivity.PetBliss => (2.6, "Êm quá... xoa nữa đi ♥", "heart", null, PetAnimationState.Happy),
            HazenActivity.Trip => (3.6, "Á! Chân ngắn quá vấp té rồi...", null, null, PetAnimationState.Idle),
            HazenActivity.SitRest => (5.0, "Ngồi xuống thở dốc suy nghĩ chuyện trứng...", null, null, PetAnimationState.Idle),
            HazenActivity.WakeStretch => (1.8, "Vươn vai tỉnh táo nào~", "sparkle", null, PetAnimationState.Idle),
            HazenActivity.MirrorSuy => (4.6, "Soi gương xong lại thấy suy...", null, "tears", PetAnimationState.Idle),
            HazenActivity.BallPlay => (3.2, "Ôm bóng đá một cú coi nè~", "sparkle", null, PetAnimationState.Happy),
            HazenActivity.TongueHunt => (3.0, "Rón rén... LÈ LƯỠI CHỤP!", "sparkle", null, PetAnimationState.Idle),
            HazenActivity.SnackBreak => (3.6, "Cắn cơm nắm uống miếng nước~", "heart", null, PetAnimationState.Idle),
            HazenActivity.Mantle => (1.2, "Rướn người trèo lên mép nè!", null, null, PetAnimationState.Idle),
            HazenActivity.LandingCelebrate => (1.2, "Hạ cánh chuẩn không cần chỉnh!", "sparkle", "sparkle", PetAnimationState.Happy),
            HazenActivity.Braking => (0.4, "Kéttt... phanh gấp!", null, null, PetAnimationState.Idle),
            _ => (2.4, "Hazen ngơ ngác...", null, null, PetAnimationState.Idle)
        };

        rt.AnimationState = anim;
        StartHazenActivityInternal(pet, rt, activity, dur, speech, icon, fx);
        rt.ActionLockRemainingSeconds = dur;
        return true;
    }

    /// <summary>
    /// Triggers any interactive Hazen action (from context menu or tests) with full work-area &amp; window awareness.
    /// </summary>
    public bool TriggerHazenInteractiveAction(
        PetEntity pet,
        HazenActivity activity,
        WorkAreaRect workArea,
        IReadOnlyList<WindowPlatformRect>? openWindows = null)
    {
        ArgumentNullException.ThrowIfNull(pet);
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsInHouse)
        {
            return false;
        }

        var rt = GetOrCreateRuntime(pet);
        if (rt.IsDragging || rt.IsFalling || rt.IsBathing || rt.OnRide)
        {
            return false;
        }
        InterruptPairScene(pet, workArea, openWindows);

        pet.IsOnSleepBed = false;

        switch (activity)
        {
            case HazenActivity.FrogLeap:
                rt.IsPerchedOnWindow = false;
                ClearDestination(rt);
                StartHazenEggLeap(pet, rt, workArea);
                return true;

            case HazenActivity.ScreenWallClimb:
                rt.IsPerchedOnWindow = false;
                ClearDestination(rt);
                StartHazenScreenWallClimb(pet, rt, workArea);
                return true;

            case HazenActivity.WallSlip when rt.IsClimbingEdge || (rt.HazenAction == HazenActivity.ScreenWallClimb && rt.HazenScreenWallReachedEdge):
                TriggerHazenWallSlip(pet, rt);
                return true;

            case HazenActivity.Trip:
                rt.IsPerchedOnWindow = false;
                ClearDestination(rt);
                return TriggerHazenManualAction(pet, activity);

            default:
                return TriggerHazenManualAction(pet, activity);
        }
    }

    /// <summary>
    /// Commands Hazen to walk over to the nearest clear vertical window edge and crawl-hop up it
    /// (falling back to climbing the monitor border if no floating window edge is reachable).
    /// </summary>
    public bool TriggerHazenClimbNearestWindow(
        PetEntity pet,
        IReadOnlyList<WindowPlatformRect>? frames,
        IReadOnlyList<PetEntity> allPets,
        WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pet);
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick || frames is not { Count: > 0 })
        {
            return false;
        }

        var rt = GetOrCreateRuntime(pet);
        if (rt.IsDragging || rt.IsFalling || rt.IsBathing || rt.OnRide)
        {
            return false;
        }
        InterruptPairScene(pet, workArea, frames);

        var size = GetPetSize(pet);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        var ledges = FreeLedges(frames, pet, allPets, workArea);
        if (ledges.Count == 0) return false;

        if (FindWallClimbTarget(pet, frames, ledges, workArea, floorY, maxHorizDistance: workArea.Width) is var (win, side))
        {
            pet.IsOnSleepBed = false;
            rt.IsPerchedOnWindow = false;
            ClearHazenActivity(rt);
            rt.ActionLockRemainingSeconds = 0;

            var edge = side < 0 ? win.Left : win.Right;
            var standX = side < 0 ? edge - size : edge;
            if (Math.Abs(pet.PositionX - standX) <= 22.0)
            {
                GrabEdge(pet, rt, win, side, workArea);
                TriggerSpeech(pet.Id, "Trứng bám mép leo lên nè!", "sparkle", 2.2);
            }
            else
            {
                WalkHazenToWallEdge(pet, rt, win, side, workArea);
                TriggerSpeech(pet.Id, "Trứng đi leo cửa sổ đây~", "sparkle", 2.2);
            }
            return true;
        }

        pet.IsOnSleepBed = false;
        rt.IsPerchedOnWindow = false;
        ClearDestination(rt);
        StartHazenScreenWallClimb(pet, rt, workArea);
        return true;
    }

    private void StartHazenEggLeap(
        PetEntity pet,
        PetRuntimeState rt,
        WorkAreaRect workArea,
        double? customTargetX = null,
        double? customApex = null,
        string? customSpeech = null)
    {
        var size = GetPetSize(pet);
        var maxX = Math.Max(workArea.Left, workArea.Right - size);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);

        double targetX;
        if (customTargetX.HasValue)
        {
            targetX = Math.Clamp(customTargetX.Value, workArea.Left, maxX);
        }
        else
        {
            var leapDist = 200.0 + _random.NextDouble() * 210.0;
            var preferRight = pet.PositionX < workArea.Left + workArea.Width * 0.25
                ? true
                : pet.PositionX > workArea.Right - workArea.Width * 0.25
                    ? false
                    : _random.Next(2) == 0;
            targetX = Math.Clamp(pet.PositionX + (preferRight ? leapDist : -leapDist), workArea.Left, maxX);
            if (Math.Abs(targetX - pet.PositionX) < 90.0)
            {
                targetX = Math.Clamp(pet.PositionX + (preferRight ? -leapDist : leapDist), workArea.Left, maxX);
            }
        }

        var horiz = Math.Abs(targetX - pet.PositionX);
        var duration = Math.Clamp(0.70 + horiz / 740.0, 0.72, 1.14);
        rt.HazenLeapStartX = pet.PositionX;
        rt.HazenLeapStartY = pet.PositionY;
        rt.HazenLeapTargetX = targetX;
        rt.HazenLeapTargetY = floorY;
        rt.HazenLeapApexHeight = customApex ?? (108.0 + _random.NextDouble() * 82.0);
        rt.FacingRight = targetX >= pet.PositionX;
        rt.AnimationState = PetAnimationState.Walk;

        var speech = customSpeech ?? (_random.Next(3) switch
        {
            0 => "Ốp! Trứng bật nhảy nè!!",
            1 => "Vèo một cái qua bên kia~",
            _ => "Lăn nhảy tung tăng nào!"
        });
        StartHazenActivityInternal(pet, rt, HazenActivity.FrogLeap, duration, speech, "sparkle");
        rt.ActionLockRemainingSeconds = duration;
    }

    private void StartHazenScreenWallClimb(PetEntity pet, PetRuntimeState rt, WorkAreaRect workArea, int? preferredSide = null)
    {
        var size = GetPetSize(pet);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        int side = preferredSide ?? (pet.PositionX + size / 2.0 < workArea.Left + workArea.Width / 2.0 ? -1 : 1);
        var minTargetY = workArea.Top + Math.Max(size * 0.6, workArea.Height * 0.16);
        var maxTargetY = Math.Max(minTargetY + 40.0, floorY - Math.Max(size * 1.9, workArea.Height * 0.34));
        var targetY = Math.Clamp(minTargetY + _random.NextDouble() * Math.Max(20.0, maxTargetY - minTargetY), workArea.Top + 24.0, floorY - 120.0);

        rt.HazenScreenWallSide = side;
        rt.HazenScreenWallTargetY = targetY;
        rt.HazenScreenWallReachedEdge = false;
        rt.HazenScreenWallClimbTime = 0.0;
        rt.HazenLastSlipCycle = 0;
        rt.FacingRight = side > 0;
        rt.AnimationState = PetAnimationState.Walk;

        StartHazenActivityInternal(pet, rt, HazenActivity.ScreenWallClimb, 12.0, "Trứng bò leo mép màn hình chơi nè!", "sparkle");
        rt.ActionLockRemainingSeconds = 12.0;
    }

    private void WalkHazenToWallEdge(PetEntity pet, PetRuntimeState rt, WindowPlatformRect w, int side, WorkAreaRect workArea)
    {
        var size = GetPetSize(pet);
        var maxX = Math.Max(workArea.Left, workArea.Right - size);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        var landX = side < 0 ? w.Left + 8 : w.Right - size - 8;

        ClearDestination(rt);
        ClearHazenActivity(rt);
        rt.ActionLockRemainingSeconds = 0;
        rt.DestinationKind = PetDestinationKind.WindowPerch;
        rt.DestinationWindow = w;
        rt.DestinationX = Math.Clamp(landX, workArea.Left, maxX);
        rt.DestinationY = GetWindowPerchY(pet, w.Top, workArea, floorY);
        rt.DestinationTimeoutSeconds = 14.0;
        rt.HazenWalkingToWallEdge = true;
        rt.HazenTargetWallSide = side;
        rt.AnimationState = PetAnimationState.Walk;
    }

    private void TriggerHazenWallSlip(PetEntity pet, PetRuntimeState rt)
    {
        rt.HazenLastClimbSide = rt.ClimbSide != 0
            ? rt.ClimbSide
            : rt.HazenAction == HazenActivity.ScreenWallClimb && rt.HazenScreenWallSide != 0
                ? -rt.HazenScreenWallSide
                : (rt.FacingRight ? -1 : 1);
        ClearDestination(rt);
        rt.IsPerchedOnWindow = false;
        rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
        StartHazenActivityInternal(pet, rt, HazenActivity.WallSlip, 0.44, "Á! Trứng tuột tay rồi!!", null);
        rt.ActionLockRemainingSeconds = 0.44;
    }

    private bool AdvanceHazenState(
        PetEntity pet,
        PetRuntimeState rt,
        double dt,
        WorkAreaRect workArea,
        double floorY,
        double maxX)
    {
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.Stage == GrowthStage.Egg)
        {
            return false;
        }

        rt.HazenActionCooldown = Math.Max(0.0, rt.HazenActionCooldown - dt);
        rt.HazenCursorCooldown = Math.Max(0.0, rt.HazenCursorCooldown - dt);

        if (rt.IsDragging)
        {
            rt.HazenDragElapsed += dt;
            ClearHazenActivity(rt);
            rt.HazenWasWalking = false;
            rt.HazenWasSleeping = false;
            return false;
        }
        rt.HazenDragElapsed = 0.0;

        bool sleepingNow = (rt.AnimationState == PetAnimationState.Sleep || pet.IsOnSleepBed) && !pet.IsInHouse;
        if (sleepingNow)
        {
            rt.HazenSleepElapsed += dt;
            rt.HazenWasSleeping = true;
        }
        else
        {
            if (rt.HazenWasSleeping && rt.HazenSleepElapsed >= 2.2 &&
                !rt.IsFalling && !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsBathing && !rt.OnRide &&
                !Ball.IsActive && !Laser.IsActive && rt.HazenAction == HazenActivity.None)
            {
                StartHazenActivityInternal(pet, rt, HazenActivity.WakeStretch, 1.4, "Vươn vai... trứng dậy rồi đây~", null);
                rt.ActionLockRemainingSeconds = Math.Max(rt.ActionLockRemainingSeconds, 1.4);
            }
            rt.HazenSleepElapsed = 0.0;
            rt.HazenWasSleeping = false;
        }

        if (rt.HazenAction != HazenActivity.None)
        {
            if (rt.HazenAction == HazenActivity.Braking &&
                (rt.AnimationState == PetAnimationState.Walk || Math.Abs(rt.TargetVelocityX) > 2.0 || Math.Abs(rt.VelocityX) > 2.0))
            {
                ClearHazenActivity(rt);
                return false;
            }

            if (Ball.IsActive || Laser.IsActive || rt.IsBathing || rt.OnRide)
            {
                if (rt.HazenAction != HazenActivity.WallSlip)
                {
                    ClearHazenActivity(rt);
                    return false;
                }
            }

            rt.HazenActionElapsed += dt;

            if (rt.HazenAction == HazenActivity.WallSlip)
            {
                pet.PositionY = Math.Min(floorY, pet.PositionY + 38.0 * dt);
                if (pet.PositionY >= floorY - 0.5)
                {
                    ClearHazenActivity(rt);
                    rt.ActionLockRemainingSeconds = 0;
                    FinishHardThrowLanding(pet, rt, floorY);
                    return true;
                }
                if (rt.HazenActionElapsed >= rt.HazenActionDuration)
                {
                    ClearHazenActivity(rt);
                    rt.ActionLockRemainingSeconds = 0;
                    LeaveWindow(pet, rt, floorY, soft: false);
                    rt.FallStartY = Math.Min(pet.PositionY, floorY - HurtFallThresholdPx - 12.0);
                }
                return true;
            }

            if (rt.HazenAction == HazenActivity.FallRecover)
            {
                rt.VelocityX = 0;
                rt.VelocityY = 0;
                rt.TargetVelocityX = 0;
                rt.TargetVelocityY = 0;
                rt.HopOffsetY = 0;
                if (!rt.IsPerchedOnWindow)
                {
                    pet.PositionY = floorY;
                }
                if (rt.HazenActionElapsed >= rt.HazenActionDuration)
                {
                    ClearHazenActivity(rt);
                    rt.AnimationState = PetAnimationState.Idle;
                    rt.AiNextActionInSeconds = 0.6;
                }
                return !rt.IsPerchedOnWindow;
            }

            if (rt.HazenAction == HazenActivity.Trip)
            {
                var p = rt.HazenActionElapsed / Math.Max(0.05, rt.HazenActionDuration);
                if (p < 0.25)
                {
                    var dir = rt.FacingRight ? 1.0 : -1.0;
                    var lunge = 82.0 * (1.0 - p / 0.25);
                    pet.PositionX = Math.Clamp(pet.PositionX + dir * lunge * dt, workArea.Left, maxX);
                }
                if (rt.HazenActionElapsed >= rt.HazenActionDuration)
                {
                    ClearHazenActivity(rt);
                    rt.AnimationState = PetAnimationState.Idle;
                    rt.AiNextActionInSeconds = 0.5;
                }
                return true;
            }

            if (rt.HazenAction == HazenActivity.FrogLeap)
            {
                var t = Math.Clamp(rt.HazenActionElapsed / Math.Max(0.15, rt.HazenActionDuration), 0.0, 1.0);
                var airT = Math.Clamp((t - 0.14) / 0.86, 0.0, 1.0);
                var nextX = rt.HazenLeapStartX + (rt.HazenLeapTargetX - rt.HazenLeapStartX) * airT;
                var apexY = Math.Max(workArea.Top + 12.0, Math.Min(rt.HazenLeapStartY, rt.HazenLeapTargetY) - rt.HazenLeapApexHeight);
                var ctrlY = 2.0 * apexY - 0.5 * (rt.HazenLeapStartY + rt.HazenLeapTargetY);
                var nextY = (1.0 - airT) * (1.0 - airT) * rt.HazenLeapStartY
                          + 2.0 * (1.0 - airT) * airT * ctrlY
                          + airT * airT * rt.HazenLeapTargetY;
                pet.PositionX = Math.Clamp(nextX, workArea.Left, maxX);
                pet.PositionY = Math.Clamp(nextY, workArea.Top, floorY);
                rt.HopOffsetY = 0;

                if (t >= 1.0)
                {
                    pet.PositionY = floorY;
                    ClearHazenActivity(rt);
                    StartHazenActivityInternal(pet, rt, HazenActivity.LandingCelebrate, 0.72);
                    rt.ActionLockRemainingSeconds = 0.72;
                    rt.AiNextActionInSeconds = 0.4;
                }
                return true;
            }

            if (rt.HazenAction == HazenActivity.ScreenWallClimb)
            {
                var edgeX = rt.HazenScreenWallSide < 0 ? workArea.Left : maxX;
                if (!rt.HazenScreenWallReachedEdge)
                {
                    var dx = edgeX - pet.PositionX;
                    if (Math.Abs(dx) <= 14.0)
                    {
                        pet.PositionX = edgeX;
                        rt.HazenScreenWallReachedEdge = true;
                        rt.HazenScreenWallClimbTime = 0.0;
                        rt.HazenActionElapsed = 0.0;
                        rt.VelocityX = 0;
                        rt.AnimationState = PetAnimationState.Idle;
                    }
                    else
                    {
                        var dir = Math.Sign(dx);
                        var runSpeed = WalkSpeedPxPerSec * 1.85;
                        rt.VelocityX = dir * runSpeed;
                        rt.FacingRight = dir > 0;
                        pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                        pet.PositionY = Math.Min(floorY, pet.PositionY + 120.0 * dt);
                        rt.AnimationState = PetAnimationState.Walk;
                        rt.HazenActionElapsed = Math.Min(rt.HazenActionElapsed, rt.HazenActionDuration * 0.5);
                        rt.ActionLockRemainingSeconds = Math.Max(rt.ActionLockRemainingSeconds, 1.0);
                    }
                    return true;
                }

                pet.PositionX = edgeX;
                var prevT = Math.Max(0.0, rt.HazenScreenWallClimbTime - HazenPoseResolver.WallGrabIntroSeconds);
                rt.HazenScreenWallClimbTime += dt;
                var currT = Math.Max(0.0, rt.HazenScreenWallClimbTime - HazenPoseResolver.WallGrabIntroSeconds);
                var ascent = PepeAscent(currT) - PepeAscent(prevT);
                pet.PositionY = Math.Max(rt.HazenScreenWallTargetY, pet.PositionY - ascent);
                rt.HopOffsetY = 0;

                int cycle = (int)Math.Floor(currT / HazenPoseResolver.WallCycleSeconds);
                if (cycle >= 1 && cycle != rt.HazenLastSlipCycle)
                {
                    rt.HazenLastSlipCycle = cycle;
                    if (pet.PositionY < floorY - 120.0 && pet.PositionY > rt.HazenScreenWallTargetY + 60.0 && _random.NextDouble() < 0.18)
                    {
                        TriggerHazenWallSlip(pet, rt);
                        return true;
                    }
                }

                if (pet.PositionY <= rt.HazenScreenWallTargetY + 2.0 || rt.HazenActionElapsed >= rt.HazenActionDuration)
                {
                    var wallSide = rt.HazenScreenWallSide;
                    if (_random.NextDouble() < 0.28)
                    {
                        TriggerHazenWallSlip(pet, rt);
                    }
                    else
                    {
                        var leapDist = 250.0 + _random.NextDouble() * 250.0;
                        var landingX = edgeX - wallSide * leapDist;
                        ClearHazenActivity(rt);
                        StartHazenEggLeap(pet, rt, workArea, landingX, customApex: 75.0, customSpeech: "Ốp! Nhảy từ tường xuống nè!!");
                    }
                }
                return true;
            }

            if (rt.HazenActionElapsed >= rt.HazenActionDuration)
            {
                ClearHazenActivity(rt);
            }
        }

        // Playful cursor mischief: stalk & tongue-zap the mouse cursor when it approaches!
        if (WindowCursor is { } cur &&
            !pet.IsSick && !pet.IsInHouse && !pet.IsOnSleepBed &&
            !rt.IsFalling && !rt.IsThrown && !rt.IsWallSplatted && !rt.IsFloorSkidding &&
            !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsBathing && !rt.OnRide &&
            !Ball.IsActive && !Laser.IsActive &&
            rt.HazenAction == HazenActivity.None &&
            rt.ActionLockRemainingSeconds <= 0 &&
            rt.HazenCursorCooldown <= 0 &&
            rt.AnimationState != PetAnimationState.Sleep)
        {
            var size = GetPetSize(pet);
            var petCx = pet.PositionX + size / 2.0;
            var petCy = pet.PositionY + size / 2.0;
            var dx = cur.X - petCx;
            var dy = cur.Y - petCy;
            var absDx = Math.Abs(dx);
            var absDy = Math.Abs(dy);

            if (absDx <= 230.0 && absDy <= 170.0 && absDx > 24.0)
            {
                rt.FacingRight = dx > 0;
                if (absDx <= 115.0)
                {
                    rt.HazenCursorCooldown = 9.0 + _random.NextDouble() * 6.0;
                    var taunt = _random.Next(4) switch
                    {
                        0 => "Bắt được con trỏ rồi nè!",
                        1 => "Đứng yên cho trứng lè lưỡi coi!",
                        2 => "Con chuột chạy đâu cho thoát~",
                        _ => "Chọc phá xíu cho vui nè!"
                    };
                    StartHazenActivityInternal(pet, rt, HazenActivity.TongueHunt, 1.9, taunt, "sparkle");
                    rt.ActionLockRemainingSeconds = 1.9;
                    rt.AiNextActionInSeconds = 0.6;
                    return !rt.IsPerchedOnWindow;
                }
            }
        }

        return false;
    }

    private void UpdateHazenWalkStride(
        PetEntity pet,
        PetRuntimeState rt,
        double dt,
        double prevX,
        double prevY,
        double floorY,
        WorkAreaRect workArea)
    {
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.Stage == GrowthStage.Egg ||
            rt.PairSceneId.HasValue || rt.IsDodgeJumping || rt.CollisionBumpRemainingSeconds > 0)
        {
            return;
        }

        bool isScreenWallApproach = rt.HazenAction == HazenActivity.ScreenWallClimb && !rt.HazenScreenWallReachedEdge;
        bool walkingNow = rt.AnimationState == PetAnimationState.Walk &&
                          !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsFalling && !rt.OnRide &&
                          (rt.HazenAction == HazenActivity.None || isScreenWallApproach);

        if (walkingNow)
        {
            var dx = pet.PositionX - prevX;
            var dy = pet.PositionY - prevY;
            var moved = Math.Sqrt(dx * dx + dy * dy);
            rt.HazenWalkElapsed += dt;

            // 0.84 s per full 12-frame loop (HazenWalkPhase in [0, 2)) at WalkSpeedPxPerSec (64 px/s),
            // adjusted smoothly by actual distance moved across both ground and window ledges while keeping phase across ticks.
            const double nominalPhasePerSec = 2.0 / HazenPoseResolver.WalkCycleSeconds;
            var actualSpeed = dt > 1e-6 ? moved / dt : Math.Abs(rt.VelocityX);
            var speedScale = Math.Clamp(actualSpeed / WalkSpeedPxPerSec, 0.50, 2.0);
            rt.HazenWalkPhase = (rt.HazenWalkPhase + dt * nominalPhasePerSec * speedScale) % 2.0;

            if (rt.HazenWalkElapsed > 0.55 &&
                !isScreenWallApproach &&
                !rt.HazenWalkingToWallEdge &&
                !rt.IsPerchedOnWindow &&
                rt.DestinationKind == PetDestinationKind.None &&
                !Ball.IsActive && !Laser.IsActive &&
                !pet.IsSick &&
                pet.PositionY >= floorY - 46.0 &&
                rt.HazenActionCooldown <= 0.0 &&
                Math.Abs(rt.VelocityX) > 25.0 &&
                _random.NextDouble() < dt * 0.045)
            {
                StartHazenActivityInternal(pet, rt, HazenActivity.Trip, 3.1, "Á! Chân ngắn quá vấp té rồi...", null);
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 3.1;
                rt.HazenWalkElapsed = 0;
                rt.HazenWasWalking = false;
                return;
            }

            rt.HazenWasWalking = true;
        }
        else
        {
            if (rt.HazenWasWalking &&
                rt.HazenWalkElapsed >= 0.45 &&
                rt.AnimationState == PetAnimationState.Idle &&
                rt.HazenAction == HazenActivity.None &&
                !rt.IsFalling && !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsDragging && !rt.OnRide)
            {
                StartHazenActivityInternal(pet, rt, HazenActivity.Braking, 0.28);
            }
            rt.HazenWalkElapsed = 0.0;
            rt.HazenWasWalking = false;
        }
    }

    private bool TryTriggerHazenAutonomousActivity(PetEntity pet, PetRuntimeState rt, double floorY, WorkAreaRect workArea)
    {
        if (pet.Species != PetSpecies.Hazen || !pet.IsAlive || pet.IsSick ||
            rt.HazenAction != HazenActivity.None || rt.HazenActionCooldown > 0 ||
            rt.IsPerchedOnWindow || pet.PositionY < floorY - 48.0)
        {
            return false;
        }

        if (_random.NextDouble() > 0.44)
        {
            return false;
        }

        var roll = _random.Next(100);
        if (roll < 24)
        {
            StartHazenEggLeap(pet, rt, workArea);
            return true;
        }
        if (roll < 44)
        {
            StartHazenScreenWallClimb(pet, rt, workArea);
            return true;
        }
        if (roll < 56)
        {
            StartHazenActivityInternal(pet, rt, HazenActivity.BallPlay, 2.5, "Ôm bóng đá một cái cho vui~", "sparkle");
            rt.AnimationState = PetAnimationState.Happy;
            rt.ActionLockRemainingSeconds = 2.5;
            return true;
        }
        if (roll < 66)
        {
            StartHazenActivityInternal(pet, rt, HazenActivity.TongueHunt, 2.2, "Thấy gì kìa... LÈ LƯỠI CHỤP!", "sparkle");
            rt.AnimationState = PetAnimationState.Idle;
            rt.ActionLockRemainingSeconds = 2.2;
            return true;
        }
        if (roll < 74)
        {
            StartHazenActivityInternal(pet, rt, HazenActivity.Trip, 3.0, "Á! Vấp chân ngắn mất mặt quá...", null);
            rt.AnimationState = PetAnimationState.Idle;
            rt.ActionLockRemainingSeconds = 3.0;
            return true;
        }
        if (roll < 82)
        {
            StartHazenActivityInternal(pet, rt, HazenActivity.DroolDaze, 3.0, "Ủa... đang nghĩ gì quên mất tiêu...", null);
            rt.ActionLockRemainingSeconds = 3.0;
            return true;
        }
        if (roll < 89)
        {
            StartHazenActivityInternal(pet, rt, HazenActivity.SmirkMood, 2.6, "Heh... nhìn gì mà nhìn 😏", null, "sparkle");
            rt.ActionLockRemainingSeconds = 2.6;
            return true;
        }
        if (roll < 95)
        {
            StartHazenActivityInternal(pet, rt, HazenActivity.SnackBreak, 2.6, "Ăn nắm cơm nạp năng lượng cho trứng~", "heart");
            rt.ActionLockRemainingSeconds = 2.6;
            return true;
        }

        StartHazenActivityInternal(pet, rt, HazenActivity.LaughMood, 2.4, "HÁ HÁ HÁ!! Tự dưng thấy mắc cười quá!", "sparkle", "sparkle");
        rt.AnimationState = PetAnimationState.Happy;
        rt.ActionLockRemainingSeconds = 2.4;
        return true;
    }
}
