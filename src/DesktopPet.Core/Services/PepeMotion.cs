using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

/// <summary>
/// Pure, deterministic 90-pose animation resolver for Pepe (Ếch Suy) in default polo uniform.
/// Maps every physics, window-climb, jump, trip, fall, mood, touch, rest, and play state
/// to exact (PepeSheet, 1-based Frame 1..9) coordinates.
/// </summary>
public static class PepePoseResolver
{
    public const double WallCycleSeconds = 1.15;
    public const double WallGrabIntroSeconds = 0.14;
    // Grounded Pepe poses share VirtualBaselineY = 413 / 420 in PepeMotionSpriteLoader.
    public const double FootBaselineRatio = 413.0 / 420.0;
    // Measured contact lines on climb.png (1254x1254) mapped to the 420-unit virtual frame
    // so hands/hips rest directly on window.Top while legs dangle naturally below it.
    public const double MantleHangOffsetYRatio = 0.876;  // climb 4: gripping palms at top edge
    public const double MantlePullOffsetYRatio = 0.610;  // climb 5: palms pressing edge at chest
    public const double MantleHookOffsetYRatio = 0.406;  // climb 6: palms and raised foot at y=219 of 372
    public const double WindowSitOffsetYRatio = 0.224;   // climb 7: palms + seat flat on ledge, legs dangling

    private static PepePoseSpec ResolveFloorBounce(PetRuntimeState rt)
    {
        var speed = rt.BounceLaunchSpeed;
        var strength = speed / 420.0;
        if (rt.FloorContactSeconds > 0)
        {
            var remaining = rt.FloorContactSeconds / DesktopWorldEngine.BounceContactDuration(speed);
            var squash = strength * (0.09 * remaining + 0.23 * Math.Sin(Math.PI * remaining));
            return new(PepeSheet.Fall, 4, rt.FacingRight,
                ShadowScaleX: 1.32 + squash, ScaleXOverride: 1 + squash * 0.64, ScaleYOverride: 1 - squash);
        }

        // Velocity crosses zero at the apex. Keep the last small hop belly-down.
        var phase = Math.Clamp((1 + rt.VelocityY / speed) * 0.5, 0, 1);
        var lift = Math.Sin(Math.PI * phase);
        var pitch = -Math.Sin(2 * Math.PI * phase) * strength * 17;
        var frame = phase switch
        {
            < 0.10 or > 0.87 => 4,
            < 0.34 when speed >= 170 => 5,
            _ when speed >= 225 => 3,
            _ when speed >= 150 => 5,
            _ => 4
        };
        return new(PepeSheet.Fall, frame, rt.FacingRight,
            ExtraTiltDegrees: rt.FacingRight ? pitch : -pitch, HideShadow: true,
            ScaleXOverride: 1 - 0.07 * lift * strength, ScaleYOverride: 1 + 0.13 * lift * strength);
    }

    public static bool UsesDetailedSheet(PetEntity pet) =>
        pet.Species == PetSpecies.Pepe &&
        pet.IsAlive &&
        pet.Stage != GrowthStage.Egg &&
        OutfitCatalog.IsDefault(pet.OutfitId);

    public static PepePoseSpec Resolve(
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
                frame = 5; // Giãy giụa when swung around!
            }
            else if (rt.PepeDragElapsed < 0.55)
            {
                frame = 4; // Bị nhấc limp
            }
            else if (rt.PepeDragElapsed < 2.2)
            {
                frame = ((int)(rt.PepeDragElapsed * 2.4) % 2 == 0) ? 5 : 4; // Occasional wriggle
            }
            else
            {
                frame = 6; // Dỗi (sulking with crossed arms while held)
            }

            return new PepePoseSpec(PepeSheet.Touch, frame, flip, HideShadow: true);
        }

        // 1b. Slammed & stuck onto a wall (BẸP! Dính tường -> từ từ trượt xuống!)
        if (rt.IsWallSplatted)
        {
            var progress = Math.Clamp(rt.WallSplatElapsed / Math.Max(0.01, rt.WallSplatDuration), 0.0, 1.0);
            var impactDecay = Math.Exp(-rt.WallSplatElapsed * 8.5);
            var jitterY = Math.Sin(rt.WallSplatElapsed * 56.0) * 0.03 * impactDecay;
            // Hold the compressed poses until the slide accelerates at 36%.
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
            var impactPower = Math.Clamp(rt.WallSplatImpactSpeed / 1200.0, 0.35, 1.15);
            var squish = rt.IsWallRebound
                ? Math.Sin(Math.Min(1.0, progress * 1.15) * Math.PI) * impactPower
                : 0.0;
            return new PepePoseSpec(
                PepeSheet.Splat,
                splatFrame,
                rt.WallSplatSide > 0,
                OffsetXRatio: rt.IsWallRebound ? rt.WallSplatSide * (0.04 * squish) : 0.0,
                OffsetYRatio: jitterY,
                HideShadow: true,
                ScaleXOverride: rt.IsWallRebound ? Math.Clamp(1.0 - 0.14 * squish, 0.80, 1.0) : 1.0,
                ScaleYOverride: rt.IsWallRebound ? Math.Clamp(1.0 + 0.12 * squish, 1.0, 1.18) : 1.0);
        }

        // 1c. Skidding face-down across the floor after a fast low throw
        if (rt.IsFloorSkidding)
        {
            var drag = Math.Clamp(Math.Abs(rt.VelocityX) / 600, 0, 1);
            return new PepePoseSpec(
                PepeSheet.Fall,
                4,
                rt.FacingRight,
                ShadowScaleX: 1.32 + 0.10 * drag,
                ScaleXOverride: 1 + 0.12 * drag,
                ScaleYOverride: 1 - 0.15 * drag);
        }

        // 1d. High-speed ballistic throw flight across the screen!
        if (rt.IsThrown)
        {
            if (rt.BounceLaunchSpeed > 0)
                return ResolveFloorBounce(rt);

            if (rt.ThrowLandingBlend > 0)
            {
                var reach = rt.ThrowLandingBlend;
                var pitch = (rt.FacingRight ? 1 : -1) * 24 * (1 - reach);
                return new(PepeSheet.Fall, 3, rt.FacingRight,
                    ExtraTiltDegrees: pitch - rt.DynamicTiltDegrees, HideShadow: true,
                    ScaleXOverride: 1 + reach * 0.08, ScaleYOverride: 1 - reach * 0.08);
            }

            if (rt.IsWallRebound)
            {
                // Tumble backwards, keeping the face toward the wall that was hit.
                return new PepePoseSpec(PepeSheet.Climb, 9, rt.WallSplatSide > 0, HideShadow: true);
            }
            bool flyingRight = Math.Abs(rt.VelocityX) > 15 ? rt.VelocityX > 0 : flip;
            bool fastHorizontal = Math.Abs(rt.VelocityX) > Math.Abs(rt.VelocityY) * 1.15 && Math.Abs(rt.VelocityX) > 420.0;
            if (fastHorizontal)
            {
                // Flying headfirst horizontally (fall 3: Chúi đầu) aligned with trajectory!
                double slopeDeg = Math.Atan2(rt.VelocityY, Math.Max(1.0, Math.Abs(rt.VelocityX))) * (180.0 / Math.PI);
                double flightTilt = flyingRight ? slopeDeg : -slopeDeg;
                // Subtract rt.DynamicTiltDegrees since ApplyPepeProceduralMotion adds it, keeping exact flight orientation
                return new PepePoseSpec(
                    PepeSheet.Fall,
                    3,
                    flyingRight,
                    ExtraTiltDegrees: flightTilt - rt.DynamicTiltDegrees,
                    HideShadow: true,
                    ScaleXOverride: 1.10,
                    ScaleYOverride: 0.92);
            }

            // Wildly flailing & tumbling through the air (climb 9: Rơi spinning via rt.DynamicTiltDegrees!)
            return new PepePoseSpec(
                PepeSheet.Climb,
                9,
                flyingRight,
                HideShadow: true,
                ScaleXOverride: 0.96,
                ScaleYOverride: 1.05);
        }

        // 2. Hand slip on window edge (wall 9: Tuột tay)
        if (rt.PepeAction == PepeActivity.WallSlip)
        {
            var t = ActionProgress(rt);
            var side = rt.PepeLastClimbSide != 0 ? rt.PepeLastClimbSide : (flip ? -1 : 1);
            bool slipFlip = side < 0;
            // Slight outward lean & downward slip before free-fall
            return new PepePoseSpec(
                PepeSheet.Wall,
                9,
                slipFlip,
                OffsetXRatio: side * 0.08 * t,
                OffsetYRatio: 0.14 * t,
                ExtraTiltDegrees: side * 9.0 * t,
                HideShadow: true);
        }

        // 3. Vertical window edge crawling & hop-climbing + top-corner mantle
        if (rt.IsClimbingEdge)
        {
            var side = rt.ClimbSide;
            bool wallFlip = side < 0; // Left edge of window -> face right toward wall

            // Mantling over the top corner onto the window ledge (climb 4 -> 5 -> 6 -> 7)
            if (rt.PepeMantleProgress > 0.001 || rt.Gesture != WindowGesture.Climb)
            {
                var m = Math.Clamp(rt.PepeMantleProgress, 0.0, 1.0);
                int mantleFrame = m < 0.25 ? 4 : m < 0.52 ? 5 : m < 0.80 ? 6 : 7;
                double mantleOffsetY = mantleFrame switch
                {
                    4 => MantleHangOffsetYRatio,
                    5 => MantlePullOffsetYRatio,
                    6 => MantleHookOffsetYRatio,
                    _ => WindowSitOffsetYRatio
                };
                return new PepePoseSpec(
                    PepeSheet.Climb,
                    mantleFrame,
                    wallFlip,
                    OffsetYRatio: mantleOffsetY,
                    HideShadow: true);
            }

            // Brief reach-up grab when first latching onto edge (climb 1: Với lên)
            if (rt.ClimbProgress < WallGrabIntroSeconds)
            {
                return new PepePoseSpec(PepeSheet.Climb, 1, wallFlip, HideShadow: true);
            }

            // Synchronized with WindowPlay.PepeAscent(seconds) over WallCycleSeconds (1.15s)
            var climbTime = Math.Max(0.0, rt.ClimbProgress - WallGrabIntroSeconds);
            var phase = (climbTime % WallCycleSeconds) / WallCycleSeconds; // 0..1 normalized cycle
            var (wallFrame, springGap) = ResolveWallCyclePose(phase);

            // Spring outward away from the window edge during the upward hop,
            // but hug the corner cleanly once near the top edge so Pepe never pops out past the bar.
            double nearTopDamp = 1.0;
            if (rt.DestinationWindow is { } dw)
            {
                var size = DesktopWorldEngine.GetPetSize(pet);
                nearTopDamp = Math.Clamp((pet.PositionY - dw.Top) / Math.Max(1.0, size * 0.45), 0.0, 1.0);
            }
            double offsetX = side * springGap * nearTopDamp;
            return new PepePoseSpec(
                PepeSheet.Wall,
                wallFrame,
                wallFlip,
                OffsetXRatio: offsetX,
                HideShadow: true);
        }

        // 4. Free-fall through the air (climb 9: Rơi panic, or jump 6 for soft short hop)
        if (rt.IsFalling)
        {
            bool hardFall = rt.VelocityY > 85.0 || rt.AnimationState == PetAnimationState.Dragged;
            return new PepePoseSpec(
                hardFall ? PepeSheet.Climb : PepeSheet.Jump,
                hardFall ? 9 : 6,
                flip,
                HideShadow: true);
        }

        // 5. Parabolic jump-climb arc onto a window (jump 2 -> 3 -> 4 -> 5 -> 6 -> 7)
        if (rt.IsJumpClimbing)
        {
            var t = Math.Clamp(rt.JumpElapsedSeconds / Math.Max(0.2, rt.JumpDurationSeconds), 0.0, 1.0);
            int jFrame = t < 0.14 ? 2 : t < 0.28 ? 3 : t < 0.46 ? 4 : t < 0.68 ? 5 : t < 0.90 ? 6 : 7;
            return new PepePoseSpec(PepeSheet.Jump, jFrame, flip, HideShadow: true);
        }

        // 5b. Parabolic jump-dodge vaulting cleanly over another pet
        if (rt.IsDodgeJumping)
        {
            var t = Math.Clamp(rt.DodgeJumpElapsed / Math.Max(0.15, rt.DodgeJumpDuration), 0.0, 1.0);
            int jFrame = t < 0.12 ? 2 : t < 0.24 ? 3 : t < 0.44 ? 4 : t < 0.68 ? 5 : t < 0.88 ? 6 : t < 0.96 ? 7 : 8;
            bool airborne = t is >= 0.12 and < 0.92;
            return new PepePoseSpec(PepeSheet.Jump, jFrame, flip, HideShadow: airborne || rt.IsPerchedOnWindow);
        }

        // 5c. Brief bump/collision recoil reaction (shock -> brake)
        if (rt.CollisionBumpRemainingSeconds > 0 && !rt.PairSceneId.HasValue)
        {
            return rt.CollisionBumpRemainingSeconds > 0.18
                ? new PepePoseSpec(PepeSheet.Mood, 5, flip, HideShadow: rt.IsPerchedOnWindow)
                : new PepePoseSpec(PepeSheet.Walk, 9, flip, HideShadow: rt.IsPerchedOnWindow);
        }

        // 6. Playground rides (Swing / Slide / Seesaw)
        if (rt.OnRide)
        {
            if (rt.LadderFrame > 0)
            {
                return new PepePoseSpec(PepeSheet.Climb, rt.LadderFrame == 1 ? 2 : 3, flip, HideShadow: true);
            }

            return rt.Pose switch
            {
                RidePose.Seated => new PepePoseSpec(PepeSheet.Climb, 7, flip, HideShadow: true),
                RidePose.Sliding => new PepePoseSpec(PepeSheet.Jump, 5, flip, HideShadow: true),
                RidePose.Landing => new PepePoseSpec(PepeSheet.Jump, 8, flip, HideShadow: true),
                _ => ResolveWalkPose(rt, flip, hideShadow: true)
            };
        }

        // 7. Expressive Pepe Activities (Trip, FallRecover, MirrorSuy, SitRest, PetHappy, BallPlay, TongueHunt, etc.)
        if (rt.PairPepePoseOverride is { } pairPose)
        {
            return pairPose;
        }

        if (rt.PepeAction != PepeActivity.None)
        {
            return ResolveActivityPose(rt, flip, rt.IsPerchedOnWindow);
        }

        // 8. Hurt fallback (if Hurt triggered externally without FallRecover activity)
        if (rt.AnimationState == PetAnimationState.Hurt)
        {
            var f = Math.Clamp(1.0 - rt.ActionLockRemainingSeconds / Math.Max(0.2, DesktopWorldEngine.HurtDurationSeconds), 0.0, 1.0);
            int frame = f < 0.24 ? 4 : f < 0.46 ? 5 : f < 0.66 ? 6 : f < 0.80 ? 7 : f < 0.92 ? 8 : 9;
            double shadowScale = frame is 4 or 5 or 6 ? 1.32 : 1.0;
            return new PepePoseSpec(PepeSheet.Fall, frame, flip, ShadowScaleX: shadowScale, HideShadow: rt.IsPerchedOnWindow);
        }

        // 9. Sleeping (rest 6: Ngáp -> rest 7: Gật gù -> rest 8: Ngủ cuộn)
        if (rt.AnimationState == PetAnimationState.Sleep || pet.IsOnSleepBed)
        {
            int sleepFrame = rt.PepeSleepElapsed < 0.75 ? 6 : rt.PepeSleepElapsed < 1.55 ? 7 : 8;
            return new PepePoseSpec(
                PepeSheet.Rest,
                sleepFrame,
                flip,
                ShadowScaleX: sleepFrame == 8 ? 1.28 : 1.05,
                HideShadow: rt.IsPerchedOnWindow,
                UseBreathing: true);
        }

        // 10. Eating (play 1: Cắn cơm -> play 2: Nhai -> play 3: Uống nước)
        if (rt.AnimationState == PetAnimationState.Eat)
        {
            int eatStep = (int)Math.Floor(elapsedSec * 2.2) % 5;
            int playFrame = eatStep switch
            {
                0 or 2 => 1, // Cắn cơm
                1 or 3 => 2, // Nhai
                _ => 3       // Uống nước
            };
            return new PepePoseSpec(PepeSheet.Play, playFrame, flip, HideShadow: rt.IsPerchedOnWindow);
        }

        // 11. Sick (mood 6: Mếu -> mood 7: Khóc òa -> play 9: Lau mắt -> rest 3: Ôm gối)
        if (rt.AnimationState == PetAnimationState.Sick || pet.IsSick)
        {
            int sickStep = (int)Math.Floor(elapsedSec * 0.55) % 4;
            return sickStep switch
            {
                0 => new PepePoseSpec(PepeSheet.Mood, 6, flip, HideShadow: rt.IsPerchedOnWindow, UseBreathing: true),
                1 => new PepePoseSpec(PepeSheet.Mood, 7, flip, HideShadow: rt.IsPerchedOnWindow),
                2 => new PepePoseSpec(PepeSheet.Play, 9, flip, HideShadow: rt.IsPerchedOnWindow),
                _ => new PepePoseSpec(PepeSheet.Rest, 3, flip, HideShadow: rt.IsPerchedOnWindow, UseBreathing: true)
            };
        }

        // 12. Window Perching Gestures (Balance = climb 8 Chới với, Sit = climb 7 Đung đưa / rest 3-4, Peek = jump 1 Nhìn xuống)
        if (rt.IsPerchedOnWindow && rt.AnimationState != PetAnimationState.Walk)
        {
            switch (rt.Gesture)
            {
                case WindowGesture.Balance:
                    return new PepePoseSpec(PepeSheet.Climb, 8, flip, HideShadow: true);
                case WindowGesture.Peek:
                    return new PepePoseSpec(PepeSheet.Jump, 1, flip, HideShadow: true);
                case WindowGesture.Sit:
                {
                    // Sit with palms & seat anchored directly on the top window edge, legs dangling below.
                    var gentleSway = Math.Sin(elapsedSec * 1.45) * 1.4;
                    return new PepePoseSpec(
                        PepeSheet.Climb,
                        7,
                        flip,
                        OffsetYRatio: WindowSitOffsetYRatio,
                        ExtraTiltDegrees: gentleSway,
                        HideShadow: true,
                        UseBreathing: true);
                }
            }
        }

        // 13. Happy (bath / celebration / friend greeting)
        if (rt.AnimationState == PetAnimationState.Happy)
        {
            if (rt.IsBathing)
            {
                int bathFrame = ((int)Math.Floor(elapsedSec * 1.6) % 2 == 0) ? 2 : 1;
                return new PepePoseSpec(PepeSheet.Mood, bathFrame, flip, HideShadow: true);
            }
            int happyStep = (int)Math.Floor(elapsedSec * 2.0) % 3;
            int mFrame = happyStep == 0 ? 1 : happyStep == 1 ? 2 : 9;
            return new PepePoseSpec(PepeSheet.Mood, mFrame, flip, HideShadow: rt.IsPerchedOnWindow);
        }

        // 14. Laser stalking close-up (touch 8: Rón rén)
        if (laserActive && rt.AnimationState == PetAnimationState.Walk && Math.Abs(rt.VelocityX) > 95.0)
        {
            int sneakStep = (int)Math.Floor(rt.PepeWalkPhase) % 2;
            if (sneakStep == 0)
            {
                return new PepePoseSpec(PepeSheet.Touch, 8, flip, HideShadow: rt.IsPerchedOnWindow);
            }
        }

        // 15. Walking (walk 2: Khởi bước -> walk 3..8: 6-frame stride cycle)
        if (rt.AnimationState == PetAnimationState.Walk)
        {
            return ResolveWalkPose(rt, flip, hideShadow: rt.IsPerchedOnWindow);
        }

        // 16. Pointer hover curiosity (touch 1: Tò mò looking up at mouse!)
        if (pointerHovering)
        {
            return new PepePoseSpec(PepeSheet.Touch, 1, flip, HideShadow: rt.IsPerchedOnWindow, UseBreathing: true);
        }

        // 17. Calm Idle (walk 1: Đứng suy, occasionally rest 1: Gãi đầu)
        int idleTick = (int)Math.Floor(elapsedSec * 0.25) % 6;
        if (idleTick == 4)
        {
            return new PepePoseSpec(PepeSheet.Rest, 1, flip, HideShadow: rt.IsPerchedOnWindow, UseBreathing: true);
        }

        return new PepePoseSpec(PepeSheet.Walk, 1, flip, HideShadow: rt.IsPerchedOnWindow, UseBreathing: true);
    }

    private static PepePoseSpec ResolveWalkPose(PetRuntimeState rt, bool flip, bool hideShadow)
    {
        if (rt.PepeWalkElapsed < 0.11)
        {
            return new PepePoseSpec(PepeSheet.Walk, 2, flip, HideShadow: hideShadow);
        }

        int strideIndex = ((int)Math.Floor(rt.PepeWalkPhase) % 6 + 6) % 6;
        return new PepePoseSpec(PepeSheet.Walk, 3 + strideIndex, flip, HideShadow: hideShadow);
    }

    private static PepePoseSpec ResolveActivityPose(PetRuntimeState rt, bool flip, bool onWindow)
    {
        var t = ActionProgress(rt);
        switch (rt.PepeAction)
        {
            case PepeActivity.Trip:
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
                return new PepePoseSpec(PepeSheet.Fall, frame, flip, OffsetYRatio: hopY, ShadowScaleX: shadowScale, HideShadow: onWindow);
            }

            case PepeActivity.FallRecover:
            {
                // Land flat -> dazed -> rub cheek -> push up -> kneel -> brush off polo (fall 4..9)
                int frame = t < 0.18 ? 4
                    : t < 0.36 ? 5
                    : t < 0.54 ? 6
                    : t < 0.70 ? 7
                    : t < 0.86 ? 8
                    : 9;
                double shadowScale = frame is 4 or 5 or 6 ? 1.32 : 1.0;
                return new PepePoseSpec(PepeSheet.Fall, frame, flip, ShadowScaleX: shadowScale, HideShadow: onWindow);
            }

            case PepeActivity.Mantle:
            {
                int frame = t < 0.25 ? 4 : t < 0.52 ? 5 : t < 0.80 ? 6 : 7;
                double offsetY = frame switch
                {
                    4 => MantleHangOffsetYRatio,
                    5 => MantlePullOffsetYRatio,
                    6 => MantleHookOffsetYRatio,
                    _ => WindowSitOffsetYRatio
                };
                return new PepePoseSpec(PepeSheet.Climb, frame, flip, OffsetYRatio: offsetY, HideShadow: true);
            }

            case PepeActivity.SitRest:
            {
                // Stand -> crouch -> hug knees -> chin rest -> sigh -> hug knees -> stand (rest 2,3,4,5,4,3,2)
                int frame = t < 0.11 ? 2
                    : t < 0.28 ? 3
                    : t < 0.48 ? 4
                    : t < 0.68 ? 5
                    : t < 0.82 ? 4
                    : t < 0.92 ? 3
                    : 2;
                return new PepePoseSpec(PepeSheet.Rest, frame, flip, ShadowScaleX: 1.12, HideShadow: onWindow, UseBreathing: frame is 3 or 4 or 5);
            }

            case PepeActivity.WakeStretch:
            {
                int frame = t < 0.78 ? 9 : 1;
                return new PepePoseSpec(PepeSheet.Rest, frame, flip, HideShadow: onWindow);
            }

            case PepeActivity.MirrorSuy:
            {
                // Look in mirror -> shocked -> cover eyes tearfully -> wipe tears -> quiver lip
                if (t < 0.24) return new PepePoseSpec(PepeSheet.Play, 7, flip, HideShadow: onWindow);
                if (t < 0.38) return new PepePoseSpec(PepeSheet.Mood, 5, flip, HideShadow: onWindow);
                if (t < 0.64) return new PepePoseSpec(PepeSheet.Play, 8, flip, HideShadow: onWindow);
                if (t < 0.84) return new PepePoseSpec(PepeSheet.Play, 9, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 6, flip, HideShadow: onWindow);
            }

            case PepeActivity.BallPlay:
            {
                // Hold ball -> wind up -> hold -> kick ball -> big laugh!
                if (t < 0.22) return new PepePoseSpec(PepeSheet.Play, 4, flip, HideShadow: onWindow);
                if (t < 0.44) return new PepePoseSpec(PepeSheet.Play, 5, flip, HideShadow: onWindow);
                if (t < 0.60) return new PepePoseSpec(PepeSheet.Play, 4, flip, HideShadow: onWindow);
                if (t < 0.82) return new PepePoseSpec(PepeSheet.Play, 6, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 2, flip, HideShadow: onWindow);
            }

            case PepeActivity.PetHappy:
            {
                // Curious -> petted -> blushing cheeks -> shy smile -> heart hands!
                if (t < 0.14) return new PepePoseSpec(PepeSheet.Touch, 1, flip, HideShadow: onWindow);
                if (t < 0.38) return new PepePoseSpec(PepeSheet.Touch, 2, flip, HideShadow: onWindow);
                if (t < 0.62) return new PepePoseSpec(PepeSheet.Touch, 3, flip, HideShadow: onWindow);
                if (t < 0.80) return new PepePoseSpec(PepeSheet.Mood, 1, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 9, flip, HideShadow: onWindow);
            }

            case PepeActivity.GreetWave:
            {
                // Wave hello -> shy smile -> heart hands!
                if (t < 0.48) return new PepePoseSpec(PepeSheet.Touch, 7, flip, HideShadow: onWindow);
                if (t < 0.74) return new PepePoseSpec(PepeSheet.Mood, 1, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 9, flip, HideShadow: onWindow);
            }

            case PepeActivity.SulkMood:
            {
                // Suspicious -> angry puffed cheeks -> hide face -> quiver lip
                int frame = t < 0.25 ? 3 : t < 0.55 ? 4 : t < 0.80 ? 8 : 6;
                return new PepePoseSpec(PepeSheet.Mood, frame, flip, HideShadow: onWindow);
            }

            case PepeActivity.TongueHunt:
            {
                // Spot target -> sneak -> crouch -> ZAP TONGUE! -> sneak back -> suspicious -> wave
                if (t < 0.16) return new PepePoseSpec(PepeSheet.Touch, 1, flip, HideShadow: onWindow);
                if (t < 0.42) return new PepePoseSpec(PepeSheet.Touch, 8, flip, HideShadow: onWindow);
                if (t < 0.66) return new PepePoseSpec(PepeSheet.Touch, 9, flip, HideShadow: onWindow);
                if (t < 0.82) return new PepePoseSpec(PepeSheet.Touch, 8, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 3, flip, HideShadow: onWindow);
            }

            case PepeActivity.SnackBreak:
            {
                // Bite rice ball -> chew -> sip water -> shy smile
                if (t < 0.24) return new PepePoseSpec(PepeSheet.Play, 1, flip, HideShadow: onWindow);
                if (t < 0.48) return new PepePoseSpec(PepeSheet.Play, 2, flip, HideShadow: onWindow);
                if (t < 0.80) return new PepePoseSpec(PepeSheet.Play, 3, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 1, flip, HideShadow: onWindow);
            }

            case PepeActivity.LandingCelebrate:
            {
                // Cushion landing -> fist pump cheer!
                int frame = t < 0.35 ? 8 : 9;
                return new PepePoseSpec(PepeSheet.Jump, frame, flip, HideShadow: onWindow);
            }

            case PepeActivity.Braking:
            {
                return new PepePoseSpec(PepeSheet.Walk, 9, flip, HideShadow: onWindow);
            }

            case PepeActivity.HeadScratch:
            {
                if (t < 0.22) return new PepePoseSpec(PepeSheet.Walk, 1, flip, HideShadow: onWindow, UseBreathing: true);
                if (t < 0.68) return new PepePoseSpec(PepeSheet.Rest, 1, flip, HideShadow: onWindow, UseBreathing: true);
                return new PepePoseSpec(PepeSheet.Touch, 1, flip, HideShadow: onWindow, UseBreathing: true);
            }

            case PepeActivity.LaughMood:
            {
                if (t < 0.48) return new PepePoseSpec(PepeSheet.Mood, 2, flip, HideShadow: onWindow);
                if (t < 0.76) return new PepePoseSpec(PepeSheet.Mood, 1, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 9, flip, HideShadow: onWindow);
            }

            case PepeActivity.CryMood:
            {
                if (t < 0.22) return new PepePoseSpec(PepeSheet.Mood, 6, flip, HideShadow: onWindow);
                if (t < 0.56) return new PepePoseSpec(PepeSheet.Mood, 7, flip, HideShadow: onWindow);
                if (t < 0.82) return new PepePoseSpec(PepeSheet.Play, 9, flip, HideShadow: onWindow);
                return new PepePoseSpec(PepeSheet.Mood, 8, flip, HideShadow: onWindow);
            }

            case PepeActivity.FrogLeap:
            {
                // Full athletic frog jump arc: crouch -> takeoff -> stretch -> apex -> descend -> touchdown
                int jFrame = t < 0.14 ? 2
                    : t < 0.28 ? 3
                    : t < 0.48 ? 4
                    : t < 0.70 ? 5
                    : t < 0.90 ? 6
                    : 7;
                bool airborne = t is >= 0.16 and < 0.92;
                return new PepePoseSpec(PepeSheet.Jump, jFrame, flip, HideShadow: airborne || onWindow);
            }

            case PepeActivity.ScreenWallClimb:
            {
                if (!rt.PepeScreenWallReachedEdge)
                {
                    return ResolveWalkPose(rt, flip, hideShadow: onWindow);
                }

                // Left monitor edge (side < 0) -> wall is on Pepe's LEFT (wallFlip = false).
                // Right monitor edge (side > 0) -> wall is on Pepe's RIGHT (wallFlip = true).
                bool wallFlip = rt.PepeScreenWallSide > 0;
                if (rt.PepeScreenWallClimbTime < WallGrabIntroSeconds)
                {
                    return new PepePoseSpec(PepeSheet.Climb, 1, wallFlip, HideShadow: true);
                }

                var climbTime = Math.Max(0.0, rt.PepeScreenWallClimbTime - WallGrabIntroSeconds);
                var phase = (climbTime % WallCycleSeconds) / WallCycleSeconds;
                var (wallFrame, springGap) = ResolveWallCyclePose(phase);
                double offsetX = -rt.PepeScreenWallSide * springGap;
                return new PepePoseSpec(PepeSheet.Wall, wallFrame, wallFlip, OffsetXRatio: offsetX, HideShadow: true);
            }

            default:
                return new PepePoseSpec(PepeSheet.Walk, 1, flip, HideShadow: onWindow, UseBreathing: true);
        }
    }

    private static (int Frame, double SpringGap) ResolveWallCyclePose(double normalizedPhase)
    {
        if (normalizedPhase < 0.09) return (1, 0.0);       // Co gối
        if (normalizedPhase < 0.18) return (2, 0.0);       // Vươn tay
        if (normalizedPhase < 0.27) return (3, 0.0);       // Duỗi thân
        if (normalizedPhase < 0.36) return (7, 0.0);       // Thu gối
        if (normalizedPhase < 0.45) return (8, 0.0);       // Bám lại
        if (normalizedPhase < 0.53) return (2, 0.0);       // Vươn tay
        if (normalizedPhase < 0.58) return (1, 0.0);       // Co gối chuẩn bị nhảy
        if (normalizedPhase < 0.62) return (4, 0.0);       // Đạp chân
        if (normalizedPhase < 0.78)
        {
            var u = (normalizedPhase - 0.62) / 0.16;
            return (5, 0.16 * Math.Sin(Math.PI * Math.Clamp(u, 0.0, 1.0))); // Bật lên!
        }
        if (normalizedPhase < 0.87)
        {
            var u = (normalizedPhase - 0.78) / 0.09;
            return (6, 0.06 * (1.0 - Math.Clamp(u, 0.0, 1.0))); // Bắt mép!
        }
        if (normalizedPhase < 0.94) return (7, 0.0);       // Thu gối
        return (8, 0.0);                                    // Bám lại
    }

    private static double ActionProgress(PetRuntimeState rt) =>
        Math.Clamp(rt.PepeActionElapsed / Math.Max(0.05, rt.PepeActionDuration), 0.0, 1.0);
}

public sealed partial class DesktopWorldEngine
{
    public void StartPepeActivity(
        PetEntity pet,
        PepeActivity activity,
        double durationSeconds,
        string? speech = null,
        string? emotionIcon = null,
        string? quirkEffect = null)
    {
        if (pet.Species != PetSpecies.Pepe || !pet.IsAlive || pet.Stage == GrowthStage.Egg)
        {
            return;
        }

        var rt = GetOrCreateRuntime(pet);
        StartPepeActivityInternal(pet, rt, activity, durationSeconds, speech, emotionIcon, quirkEffect);
    }

    private void StartPepeActivityInternal(
        PetEntity pet,
        PetRuntimeState rt,
        PepeActivity activity,
        double durationSeconds,
        string? speech = null,
        string? emotionIcon = null,
        string? quirkEffect = null)
    {
        rt.PepeAction = activity;
        rt.PepeActionElapsed = 0.0;
        rt.PepeActionDuration = Math.Max(0.18, durationSeconds);
        rt.PepeActionCooldown = Math.Max(rt.PepeActionCooldown, durationSeconds + 1.4);

        if (activity is not (PepeActivity.Braking or PepeActivity.WallSlip or PepeActivity.Mantle or PepeActivity.FallRecover or PepeActivity.FrogLeap or PepeActivity.ScreenWallClimb))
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

    private static void ClearPepeActivity(PetRuntimeState rt)
    {
        rt.PepeAction = PepeActivity.None;
        rt.PepeActionElapsed = 0.0;
        rt.PepeActionDuration = 0.0;
        rt.PepeScreenWallReachedEdge = false;
        rt.PepeScreenWallClimbTime = 0.0;
    }

    /// <summary>
    /// Allows the user (via Pepe's context menu) or tests to trigger any Pepe action directly.
    /// </summary>
    public bool TriggerPepeInteractiveAction(
        PetEntity pet,
        PepeActivity activity,
        WorkAreaRect workArea,
        IReadOnlyList<WindowPlatformRect>? openWindows = null)
    {
        ArgumentNullException.ThrowIfNull(pet);
        if (pet.Species != PetSpecies.Pepe || !pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsInHouse)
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
            case PepeActivity.Trip:
                rt.IsPerchedOnWindow = false;
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.Trip, 3.6, "Á! Vấp chân rồi...", null);
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 3.6;
                return true;

            case PepeActivity.SitRest:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.SitRest, 5.2, "Ngồi ôm gối suy đời chút...", null);
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 5.2;
                return true;

            case PepeActivity.MirrorSuy:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.MirrorSuy, 4.6, "Soi gương xong lại thấy suy...", null, "tears");
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 4.6;
                return true;

            case PepeActivity.BallPlay:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.BallPlay, 3.2, "Tâng bóng chút cho đỡ buồn~", "sparkle");
                rt.AnimationState = PetAnimationState.Happy;
                rt.ActionLockRemainingSeconds = 3.2;
                return true;

            case PepeActivity.TongueHunt:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.TongueHunt, 3.0, "Rón rén... PHÓNG LƯỠI!", "sparkle");
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 3.0;
                return true;

            case PepeActivity.GreetWave:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.GreetWave, 2.8, "Chào bạn nha! ♥", "heart");
                rt.AnimationState = PetAnimationState.Happy;
                rt.ActionLockRemainingSeconds = 2.8;
                return true;

            case PepeActivity.SulkMood:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.SulkMood, 4.0, "Hứ... dỗi rồi đấy!", null);
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 4.0;
                return true;

            case PepeActivity.CryMood:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.CryMood, 3.8, "Hu hu... cuộc đời thật suy...", null, "tears");
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 3.8;
                return true;

            case PepeActivity.SnackBreak:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.SnackBreak, 3.6, "Ăn nắm cơm uống miếng nước~", "heart");
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 3.6;
                return true;

            case PepeActivity.LaughMood:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.LaughMood, 2.8, "Haha vui quá đi! ♥", "heart");
                rt.AnimationState = PetAnimationState.Happy;
                rt.ActionLockRemainingSeconds = 2.8;
                return true;

            case PepeActivity.WakeStretch:
                ClearDestination(rt);
                StartPepeActivityInternal(pet, rt, PepeActivity.WakeStretch, 1.8, "Vươn vai tỉnh táo nào~", "sparkle");
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 1.8;
                return true;

            case PepeActivity.FrogLeap:
                rt.IsPerchedOnWindow = false;
                ClearDestination(rt);
                StartPepeFrogLeap(pet, rt, workArea);
                return true;

            case PepeActivity.ScreenWallClimb:
                rt.IsPerchedOnWindow = false;
                ClearDestination(rt);
                StartPepeScreenWallClimb(pet, rt, workArea);
                return true;

            case PepeActivity.WallSlip when rt.IsClimbingEdge || (rt.PepeAction == PepeActivity.ScreenWallClimb && rt.PepeScreenWallReachedEdge):
                TriggerPepeWallSlip(pet, rt);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Commands Pepe to walk over to the nearest clear vertical window edge and crawl-hop up it!
    /// </summary>
    public bool TriggerPepeClimbNearestWindow(
        PetEntity pet,
        IReadOnlyList<WindowPlatformRect>? frames,
        IReadOnlyList<PetEntity> allPets,
        WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pet);
        if (pet.Species != PetSpecies.Pepe || !pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick || frames is not { Count: > 0 })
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
            ClearPepeActivity(rt);
            rt.ActionLockRemainingSeconds = 0;

            var edge = side < 0 ? win.Left : win.Right;
            var standX = side < 0 ? edge - size : edge;
            if (Math.Abs(pet.PositionX - standX) <= 22.0)
            {
                GrabEdge(pet, rt, win, side, workArea);
                TriggerSpeech(pet.Id, "Bám mép leo lên nào!", "sparkle", 2.2);
            }
            else
            {
                WalkPepeToWallEdge(pet, rt, win, side, workArea);
                TriggerSpeech(pet.Id, "Đi leo cửa sổ đây~", "sparkle", 2.2);
            }
            return true;
        }

        // No floating window available (e.g. maximized browser/IDE) -> climb the monitor border instead!
        pet.IsOnSleepBed = false;
        rt.IsPerchedOnWindow = false;
        ClearDestination(rt);
        StartPepeScreenWallClimb(pet, rt, workArea);
        return true;
    }

    private (WindowPlatformRect Window, int Side)? FindWallClimbTarget(
        PetEntity pet,
        IReadOnlyList<WindowPlatformRect> frames,
        IReadOnlyList<WindowPlatformRect> ledges,
        WorkAreaRect workArea,
        double floorY,
        double maxHorizDistance)
    {
        var size = GetPetSize(pet);
        var petCx = pet.PositionX + size / 2.0;
        (WindowPlatformRect Window, int Side)? best = null;
        double bestDist = maxHorizDistance;

        foreach (var w in ledges)
        {
            // Only wall-climb windows whose vertical side is actually reachable from the floor (no air-climbing!)
            if (w.Top >= floorY - size * 0.35 || w.Top + w.Height < floorY - size * 0.35)
            {
                continue;
            }

            foreach (var side in new[] { -1, 1 })
            {
                var edge = side < 0 ? w.Left : w.Right;
                var dist = Math.Abs(petCx - edge);
                if (dist > bestDist) continue;
                if (!SideClear(frames, w, side, floorY, size, workArea)) continue;
                bestDist = dist;
                best = (w, side);
            }
        }

        return best;
    }

    private void StartPepeFrogLeap(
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
            var leapDist = 220.0 + _random.NextDouble() * 220.0;
            var preferRight = pet.PositionX < workArea.Left + workArea.Width * 0.25
                ? true
                : pet.PositionX > workArea.Right - workArea.Width * 0.25
                    ? false
                    : _random.Next(2) == 0;
            targetX = Math.Clamp(pet.PositionX + (preferRight ? leapDist : -leapDist), workArea.Left, maxX);
            if (Math.Abs(targetX - pet.PositionX) < 100.0)
            {
                targetX = Math.Clamp(pet.PositionX + (preferRight ? -leapDist : leapDist), workArea.Left, maxX);
            }
        }

        var horiz = Math.Abs(targetX - pet.PositionX);
        var duration = Math.Clamp(0.68 + horiz / 760.0, 0.72, 1.12);
        rt.PepeLeapStartX = pet.PositionX;
        rt.PepeLeapStartY = pet.PositionY;
        rt.PepeLeapTargetX = targetX;
        rt.PepeLeapTargetY = floorY;
        rt.PepeLeapApexHeight = customApex ?? (115.0 + _random.NextDouble() * 85.0);
        rt.FacingRight = targetX >= pet.PositionX;
        rt.AnimationState = PetAnimationState.Walk;

        var speech = customSpeech ?? (_random.Next(3) switch
        {
            0 => "Ộp! Nhảy xa nè!!",
            1 => "Vèo một phát qua kia~",
            _ => "Bay nhảy phá phách nào!"
        });
        StartPepeActivityInternal(pet, rt, PepeActivity.FrogLeap, duration, speech, "sparkle");
        rt.ActionLockRemainingSeconds = duration;
    }

    private void StartPepeScreenWallClimb(PetEntity pet, PetRuntimeState rt, WorkAreaRect workArea, int? preferredSide = null)
    {
        var size = GetPetSize(pet);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        int side = preferredSide ?? (pet.PositionX + size / 2.0 < workArea.Left + workArea.Width / 2.0 ? -1 : 1);
        var minTargetY = workArea.Top + Math.Max(size * 0.6, workArea.Height * 0.16);
        var maxTargetY = Math.Max(minTargetY + 40.0, floorY - Math.Max(size * 1.9, workArea.Height * 0.34));
        var targetY = Math.Clamp(minTargetY + _random.NextDouble() * Math.Max(20.0, maxTargetY - minTargetY), workArea.Top + 24.0, floorY - 120.0);

        rt.PepeScreenWallSide = side;
        rt.PepeScreenWallTargetY = targetY;
        rt.PepeScreenWallReachedEdge = false;
        rt.PepeScreenWallClimbTime = 0.0;
        rt.PepeLastSlipCycle = 0;
        rt.FacingRight = side > 0;
        rt.AnimationState = PetAnimationState.Walk;

        StartPepeActivityInternal(pet, rt, PepeActivity.ScreenWallClimb, 12.0, "Bò leo mép màn hình chơi nè!", "sparkle");
        rt.ActionLockRemainingSeconds = 12.0;
    }

    private void WalkPepeToWallEdge(PetEntity pet, PetRuntimeState rt, WindowPlatformRect w, int side, WorkAreaRect workArea)
    {
        var size = GetPetSize(pet);
        var maxX = Math.Max(workArea.Left, workArea.Right - size);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        var landX = side < 0 ? w.Left + 8 : w.Right - size - 8;

        ClearDestination(rt);
        ClearPepeActivity(rt);
        rt.ActionLockRemainingSeconds = 0;
        rt.DestinationKind = PetDestinationKind.WindowPerch;
        rt.DestinationWindow = w;
        rt.DestinationX = Math.Clamp(landX, workArea.Left, maxX);
        rt.DestinationY = GetWindowPerchY(pet, w.Top, workArea, floorY);
        rt.DestinationTimeoutSeconds = 14.0;
        rt.PepeWalkingToWallEdge = true;
        rt.PepeTargetWallSide = side;
        rt.AnimationState = PetAnimationState.Walk;
    }

    private void TriggerPepeWallSlip(PetEntity pet, PetRuntimeState rt)
    {
        rt.PepeLastClimbSide = rt.ClimbSide != 0
            ? rt.ClimbSide
            : rt.PepeAction == PepeActivity.ScreenWallClimb && rt.PepeScreenWallSide != 0
                ? -rt.PepeScreenWallSide
                : (rt.FacingRight ? -1 : 1);
        ClearDestination(rt);
        rt.IsPerchedOnWindow = false;
        rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
        StartPepeActivityInternal(pet, rt, PepeActivity.WallSlip, 0.44, "Á! Tuột tay rồi!!", null);
        rt.ActionLockRemainingSeconds = 0.44;
    }

    /// <summary>
    /// Advances Pepe-specific timers, walk stride phases, slip transitions, tripping momentum,
    /// sleep-to-wake stretch, and autonomous animations. Returns true if Pepe's active motion
    /// handled this tick (preventing ordinary idle/walk logic from overriding it).
    /// </summary>
    private bool AdvancePepeState(
        PetEntity pet,
        PetRuntimeState rt,
        double dt,
        WorkAreaRect workArea,
        double floorY,
        double maxX)
    {
        if (pet.Species != PetSpecies.Pepe || !pet.IsAlive || pet.Stage == GrowthStage.Egg)
        {
            return false;
        }

        rt.PepeActionCooldown = Math.Max(0.0, rt.PepeActionCooldown - dt);
        rt.PepeCursorCooldown = Math.Max(0.0, rt.PepeCursorCooldown - dt);

        // Track drag duration for limp -> wriggle -> sulk progression
        if (rt.IsDragging)
        {
            rt.PepeDragElapsed += dt;
            ClearPepeActivity(rt);
            rt.PepeWasWalking = false;
            rt.PepeWasSleeping = false;
            return false;
        }
        rt.PepeDragElapsed = 0.0;

        // Track sleep duration for yawn -> nod off -> curled sleep -> wake stretch
        bool sleepingNow = (rt.AnimationState == PetAnimationState.Sleep || pet.IsOnSleepBed) && !pet.IsInHouse;
        if (sleepingNow)
        {
            rt.PepeSleepElapsed += dt;
            rt.PepeWasSleeping = true;
        }
        else
        {
            if (rt.PepeWasSleeping && rt.PepeSleepElapsed >= 2.2 &&
                !rt.IsFalling && !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsBathing && !rt.OnRide &&
                !Ball.IsActive && !Laser.IsActive && rt.PepeAction == PepeActivity.None)
            {
                StartPepeActivityInternal(pet, rt, PepeActivity.WakeStretch, 1.4, "Vươn vai... lại một ngày suy~", null);
                rt.ActionLockRemainingSeconds = Math.Max(rt.ActionLockRemainingSeconds, 1.4);
            }
            rt.PepeSleepElapsed = 0.0;
            rt.PepeWasSleeping = false;
        }

        // Advance active Pepe activity
        if (rt.PepeAction != PepeActivity.None)
        {
            if (Ball.IsActive || Laser.IsActive || rt.IsBathing || rt.OnRide)
            {
                if (rt.PepeAction != PepeActivity.WallSlip)
                {
                    ClearPepeActivity(rt);
                    return false;
                }
            }

            rt.PepeActionElapsed += dt;

            // Special physics during WallSlip: slide down briefly then release into free fall (guaranteed faceplant)!
            if (rt.PepeAction == PepeActivity.WallSlip)
            {
                pet.PositionY = Math.Min(floorY, pet.PositionY + 38.0 * dt);
                if (pet.PositionY >= floorY - 0.5)
                {
                    ClearPepeActivity(rt);
                    rt.ActionLockRemainingSeconds = 0;
                    FinishHardThrowLanding(pet, rt, floorY);
                    return true;
                }
                if (rt.PepeActionElapsed >= rt.PepeActionDuration)
                {
                    ClearPepeActivity(rt);
                    rt.ActionLockRemainingSeconds = 0;
                    LeaveWindow(pet, rt, floorY, soft: false);
                    rt.FallStartY = Math.Min(pet.PositionY, floorY - HurtFallThresholdPx - 12.0);
                }
                return true;
            }

            // Keep Pepe firmly grounded & stationary throughout FallRecover so he never slides mid-faceplant.
            if (rt.PepeAction == PepeActivity.FallRecover)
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
                if (rt.PepeActionElapsed >= rt.PepeActionDuration)
                {
                    ClearPepeActivity(rt);
                    rt.AnimationState = PetAnimationState.Idle;
                    rt.AiNextActionInSeconds = 0.6;
                }
                return !rt.IsPerchedOnWindow;
            }

            // Special momentum during Trip stumble frames (fall 1..3)
            if (rt.PepeAction == PepeActivity.Trip)
            {
                var p = rt.PepeActionElapsed / Math.Max(0.05, rt.PepeActionDuration);
                if (p < 0.25)
                {
                    var dir = rt.FacingRight ? 1.0 : -1.0;
                    var lunge = 86.0 * (1.0 - p / 0.25);
                    pet.PositionX = Math.Clamp(pet.PositionX + dir * lunge * dt, workArea.Left, maxX);
                }
                if (rt.PepeActionElapsed >= rt.PepeActionDuration)
                {
                    ClearPepeActivity(rt);
                    rt.AnimationState = PetAnimationState.Idle;
                    rt.AiNextActionInSeconds = 0.5;
                }
                return true;
            }

            // Athletic parabolic frog leap across the desktop (or leaping off a screen wall!)
            if (rt.PepeAction == PepeActivity.FrogLeap)
            {
                var t = Math.Clamp(rt.PepeActionElapsed / Math.Max(0.15, rt.PepeActionDuration), 0.0, 1.0);
                // First 14% is crouch anticipation (jump 2), then soar from 0.14..1.0!
                var airT = Math.Clamp((t - 0.14) / 0.86, 0.0, 1.0);
                var nextX = rt.PepeLeapStartX + (rt.PepeLeapTargetX - rt.PepeLeapStartX) * airT;
                var apexY = Math.Max(workArea.Top + 12.0, Math.Min(rt.PepeLeapStartY, rt.PepeLeapTargetY) - rt.PepeLeapApexHeight);
                var ctrlY = 2.0 * apexY - 0.5 * (rt.PepeLeapStartY + rt.PepeLeapTargetY);
                var nextY = (1.0 - airT) * (1.0 - airT) * rt.PepeLeapStartY
                          + 2.0 * (1.0 - airT) * airT * ctrlY
                          + airT * airT * rt.PepeLeapTargetY;
                pet.PositionX = Math.Clamp(nextX, workArea.Left, maxX);
                pet.PositionY = Math.Clamp(nextY, workArea.Top, floorY);
                rt.HopOffsetY = 0;

                if (t >= 1.0)
                {
                    pet.PositionY = floorY;
                    ClearPepeActivity(rt);
                    StartPepeActivityInternal(pet, rt, PepeActivity.LandingCelebrate, 0.72);
                    rt.ActionLockRemainingSeconds = 0.72;
                    rt.AiNextActionInSeconds = 0.4;
                }
                return true;
            }

            // Screen-border vertical crawl-hop climbing (works even when user has maximized windows!)
            if (rt.PepeAction == PepeActivity.ScreenWallClimb)
            {
                var edgeX = rt.PepeScreenWallSide < 0 ? workArea.Left : maxX;
                if (!rt.PepeScreenWallReachedEdge)
                {
                    var dx = edgeX - pet.PositionX;
                    if (Math.Abs(dx) <= 14.0)
                    {
                        pet.PositionX = edgeX;
                        rt.PepeScreenWallReachedEdge = true;
                        rt.PepeScreenWallClimbTime = 0.0;
                        rt.PepeActionElapsed = 0.0;
                        rt.VelocityX = 0;
                        rt.AnimationState = PetAnimationState.Idle;
                    }
                    else
                    {
                        var dir = Math.Sign(dx);
                        var runSpeed = WalkSpeedPxPerSec * 2.15;
                        rt.VelocityX = dir * runSpeed;
                        rt.FacingRight = dir > 0;
                        pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                        pet.PositionY = Math.Min(floorY, pet.PositionY + 120.0 * dt);
                        rt.AnimationState = PetAnimationState.Walk;
                        // Keep full climb duration available once Pepe reaches the screen edge
                        rt.PepeActionElapsed = Math.Min(rt.PepeActionElapsed, rt.PepeActionDuration * 0.5);
                        rt.ActionLockRemainingSeconds = Math.Max(rt.ActionLockRemainingSeconds, 1.0);
                    }
                    return true;
                }

                pet.PositionX = edgeX;
                var prevT = Math.Max(0.0, rt.PepeScreenWallClimbTime - PepePoseResolver.WallGrabIntroSeconds);
                rt.PepeScreenWallClimbTime += dt;
                var currT = Math.Max(0.0, rt.PepeScreenWallClimbTime - PepePoseResolver.WallGrabIntroSeconds);
                var ascent = PepeAscent(currT) - PepeAscent(prevT);
                pet.PositionY = Math.Max(rt.PepeScreenWallTargetY, pet.PositionY - ascent);
                rt.HopOffsetY = 0;

                // Playful slip chance mid-wall (~18% per cycle)
                int cycle = (int)Math.Floor(currT / PepePoseResolver.WallCycleSeconds);
                if (cycle >= 1 && cycle != rt.PepeLastSlipCycle)
                {
                    rt.PepeLastSlipCycle = cycle;
                    if (pet.PositionY < floorY - 120.0 && pet.PositionY > rt.PepeScreenWallTargetY + 60.0 && _random.NextDouble() < 0.18)
                    {
                        TriggerPepeWallSlip(pet, rt);
                        return true;
                    }
                }

                if (pet.PositionY <= rt.PepeScreenWallTargetY + 2.0 || rt.PepeActionElapsed >= rt.PepeActionDuration)
                {
                    // Reached the top of the wall climb -> spring off in a big frog leap or slip!
                    var wallSide = rt.PepeScreenWallSide;
                    if (_random.NextDouble() < 0.28)
                    {
                        TriggerPepeWallSlip(pet, rt);
                    }
                    else
                    {
                        var leapDist = 260.0 + _random.NextDouble() * 260.0;
                        var landingX = edgeX - wallSide * leapDist;
                        ClearPepeActivity(rt);
                        StartPepeFrogLeap(pet, rt, workArea, landingX, customApex: 75.0, customSpeech: "Hí hí nhảy xuống phá tiếp nè!!");
                    }
                }
                return true;
            }

            if (rt.PepeActionElapsed >= rt.PepeActionDuration)
            {
                ClearPepeActivity(rt);
            }
        }

        // Playful cursor mischief: stalk & tongue-zap the mouse cursor when it comes nearby!
        if (WindowCursor is { } cur &&
            !pet.IsSick && !pet.IsInHouse && !pet.IsOnSleepBed &&
            !rt.IsFalling && !rt.IsThrown && !rt.IsWallSplatted && !rt.IsFloorSkidding &&
            !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsBathing && !rt.OnRide &&
            !Ball.IsActive && !Laser.IsActive &&
            rt.PepeAction == PepeActivity.None &&
            rt.ActionLockRemainingSeconds <= 0 &&
            rt.PepeCursorCooldown <= 0 &&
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
                    rt.PepeCursorCooldown = 9.0 + _random.NextDouble() * 6.0;
                    var taunt = _random.Next(4) switch
                    {
                        0 => "Bắt được con trỏ rồi nè!",
                        1 => "Đứng yên cho ếch liếm coi!",
                        2 => "Con chuột chạy đâu cho thoát~",
                        _ => "Chọc phá xíu cho vui nè!"
                    };
                    StartPepeActivityInternal(pet, rt, PepeActivity.TongueHunt, 1.9, taunt, "sparkle");
                    rt.ActionLockRemainingSeconds = 1.9;
                    rt.AiNextActionInSeconds = 0.6;
                    return !rt.IsPerchedOnWindow;
                }
            }
        }

        return false;
    }

    private void UpdatePepeWalkStrideAndBraking(
        PetEntity pet,
        PetRuntimeState rt,
        double dt,
        double prevX,
        double prevY,
        double floorY,
        WorkAreaRect workArea)
    {
        if (pet.Species != PetSpecies.Pepe || !pet.IsAlive || pet.Stage == GrowthStage.Egg ||
            rt.PairSceneId.HasValue || rt.IsDodgeJumping || rt.CollisionBumpRemainingSeconds > 0)
        {
            return;
        }

        var size = GetPetSize(pet);
        bool isScreenWallApproach = rt.PepeAction == PepeActivity.ScreenWallClimb && !rt.PepeScreenWallReachedEdge;
        bool walkingNow = rt.AnimationState == PetAnimationState.Walk &&
                          !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsFalling && !rt.OnRide &&
                          (rt.PepeAction == PepeActivity.None || isScreenWallApproach);

        if (walkingNow)
        {
            var dx = pet.PositionX - prevX;
            var dy = pet.PositionY - prevY;
            var moved = Math.Sqrt(dx * dx + dy * dy);
            rt.PepeWalkElapsed += dt;
            var minPhaseRate = isScreenWallApproach ? 9.5 : 5.2;
            rt.PepeWalkPhase = (rt.PepeWalkPhase + Math.Max(dt * minPhaseRate, moved / Math.Max(14.0, size * 0.23))) % 6.0;

            // Frequent funny stumble & faceplant while running around on the floor!
            if (rt.PepeWalkElapsed > 0.55 &&
                !isScreenWallApproach &&
                !rt.PepeWalkingToWallEdge &&
                !rt.IsPerchedOnWindow &&
                rt.DestinationKind == PetDestinationKind.None &&
                !Ball.IsActive && !Laser.IsActive &&
                !pet.IsSick &&
                pet.PositionY >= floorY - 46.0 &&
                rt.PepeActionCooldown <= 0.0 &&
                Math.Abs(rt.VelocityX) > 25.0 &&
                _random.NextDouble() < dt * 0.055)
            {
                StartPepeActivityInternal(pet, rt, PepeActivity.Trip, 3.1, "Á! Chạy nhanh quá vấp chân rồi...", null);
                rt.AnimationState = PetAnimationState.Idle;
                rt.ActionLockRemainingSeconds = 3.1;
                rt.PepeWalkElapsed = 0;
                rt.PepeWasWalking = false;
                return;
            }

            rt.PepeWasWalking = true;
        }
        else
        {
            if (rt.PepeWasWalking &&
                rt.PepeWalkElapsed >= 0.45 &&
                rt.AnimationState == PetAnimationState.Idle &&
                rt.PepeAction == PepeActivity.None &&
                !rt.IsFalling && !rt.IsClimbingEdge && !rt.IsJumpClimbing && !rt.IsDragging && !rt.OnRide)
            {
                // Crisp braking pose (walk 9: Phanh) when coming to a halt!
                StartPepeActivityInternal(pet, rt, PepeActivity.Braking, 0.28);
            }
            rt.PepeWalkElapsed = 0.0;
            rt.PepeWasWalking = false;
        }
    }

    private bool TryTriggerPepeAutonomousActivity(PetEntity pet, PetRuntimeState rt, double floorY, WorkAreaRect workArea)
    {
        if (pet.Species != PetSpecies.Pepe || !pet.IsAlive || pet.IsSick ||
            rt.PepeAction != PepeActivity.None || rt.PepeActionCooldown > 0 ||
            rt.IsPerchedOnWindow || pet.PositionY < floorY - 48.0)
        {
            return false;
        }

        // 52% chance when deciding next move to pull an energetic jump, wall climb, or mischievous stunt!
        if (_random.NextDouble() > 0.52)
        {
            return false;
        }

        var roll = _random.Next(100);
        if (roll < 32)
        {
            StartPepeFrogLeap(pet, rt, workArea);
            return true;
        }
        if (roll < 56)
        {
            StartPepeScreenWallClimb(pet, rt, workArea);
            return true;
        }
        if (roll < 70)
        {
            StartPepeActivityInternal(pet, rt, PepeActivity.BallPlay, 2.5, "Đá bóng phá phách chút nè~", "sparkle");
            rt.AnimationState = PetAnimationState.Happy;
            rt.ActionLockRemainingSeconds = 2.5;
            return true;
        }
        if (roll < 80)
        {
            StartPepeActivityInternal(pet, rt, PepeActivity.TongueHunt, 2.2, "Có con muỗi... PHÓNG LƯỠI!", "sparkle");
            rt.AnimationState = PetAnimationState.Idle;
            rt.ActionLockRemainingSeconds = 2.2;
            return true;
        }
        if (roll < 88)
        {
            StartPepeActivityInternal(pet, rt, PepeActivity.Trip, 3.0, "Á! Vấp té mất mặt quá...", null);
            rt.AnimationState = PetAnimationState.Idle;
            rt.ActionLockRemainingSeconds = 3.0;
            return true;
        }
        if (roll < 93)
        {
            StartPepeActivityInternal(pet, rt, PepeActivity.SitRest, 2.6, "Ngồi ôm gối suy 3 giây rồi quậy tiếp...", null);
            rt.AnimationState = PetAnimationState.Idle;
            rt.ActionLockRemainingSeconds = 2.6;
            return true;
        }
        if (roll < 97)
        {
            StartPepeActivityInternal(pet, rt, PepeActivity.SnackBreak, 2.4, "Làm miếng cơm nạp năng lượng quậy~", "heart");
            rt.AnimationState = PetAnimationState.Idle;
            rt.ActionLockRemainingSeconds = 2.4;
            return true;
        }

        StartPepeActivityInternal(pet, rt, PepeActivity.LaughMood, 2.0, "Hê hê hôm nay sung sức quá!", "heart");
        rt.AnimationState = PetAnimationState.Happy;
        rt.ActionLockRemainingSeconds = 2.0;
        return true;
    }
}
