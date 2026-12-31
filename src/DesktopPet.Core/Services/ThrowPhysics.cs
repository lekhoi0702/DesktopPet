using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed partial class DesktopWorldEngine
{
    public const double ThrowMinSpeedPxPerSec = 300.0;
    public const double ThrowMaxSpeedPxPerSec = 2600.0;
    public const double WallSplatMinSpeedPxPerSec = 220.0;
    public const double RicochetInitialMinSpeedPxPerSec = 155.0;
    public const double RicochetChainMinSpeedPxPerSec = 125.0;

    internal static double BounceContactDuration(double speed) => 0.045 + speed * 0.0001;

    private static bool IsElasticThrowSpecies(PetEntity pet) =>
        pet.Species is PetSpecies.Pepe or PetSpecies.Hazen && pet.Stage != GrowthStage.Egg;

    private void ResetThrowState(PetRuntimeState rt)
    {
        rt.IsThrown = false;
        rt.ThrowSpinDegrees = 0;
        rt.ThrowSpinRateDegPerSec = 0;
        rt.ThrowBounces = 0;
        rt.FloorContactSeconds = 0;
        rt.BounceLaunchSpeed = 0;
        rt.ThrowLandingBlend = 0;
        rt.IsWallRebound = false;
        rt.IsWallSplatted = false;
        rt.WallSplatSide = 0;
        rt.WallSplatElapsed = 0;
        rt.WallSplatDuration = 0;
        rt.WallSplatImpactSpeed = 0;
        rt.WallBounceCount = 0;
        rt.PreWallVelocityY = 0;
        rt.IsFloorSkidding = false;
    }

    private void RecordDragSample(PetRuntimeState rt, double x, double y)
    {
        var nowMs = _clock.UtcNow.ToUnixTimeMilliseconds();
        rt.DragTrail.Enqueue((x, y, nowMs));
        while (rt.DragTrail.Count > 8)
        {
            rt.DragTrail.Dequeue();
        }
        while (rt.DragTrail.Count > 2 && nowMs - rt.DragTrail.Peek().TickMs > 140)
        {
            rt.DragTrail.Dequeue();
        }
    }

    private bool TryComputeThrowVelocity(PetRuntimeState rt, out double vx, out double vy)
    {
        vx = 0;
        vy = 0;
        if (rt.DragTrail.Count < 2)
        {
            return false;
        }

        var samples = rt.DragTrail.ToArray();
        var nowMs = _clock.UtcNow.ToUnixTimeMilliseconds();
        var last = samples[^1];

        // If the user paused/held the pet still before releasing, treat as a gentle drop.
        if (nowMs - last.TickMs > 95)
        {
            return false;
        }

        // Find the oldest sample inside a 95ms flick window that is at least 8ms earlier.
        int anchorIndex = -1;
        for (int i = 0; i < samples.Length - 1; i++)
        {
            var ageFromLast = last.TickMs - samples[i].TickMs;
            if (ageFromLast >= 8 && ageFromLast <= 115)
            {
                anchorIndex = i;
                break;
            }
        }

        if (anchorIndex < 0)
        {
            return false;
        }

        var first = samples[anchorIndex];
        var dtSec = (last.TickMs - first.TickMs) / 1000.0;
        if (dtSec < 0.008)
        {
            return false;
        }

        var rawVx = (last.X - first.X) / dtSec;
        var rawVy = (last.Y - first.Y) / dtSec;
        var rawSpeed = Math.Sqrt(rawVx * rawVx + rawVy * rawVy);
        if (rawSpeed < ThrowMinSpeedPxPerSec)
        {
            return false;
        }

        // Amplify flick naturally with slight upward lift so horizontal throws fly far across the monitor!
        vx = rawVx * 1.48;
        vy = rawVy * 1.25 - 65.0;
        var speed = Math.Sqrt(vx * vx + vy * vy);
        if (speed > ThrowMaxSpeedPxPerSec)
        {
            var scale = ThrowMaxSpeedPxPerSec / speed;
            vx *= scale;
            vy *= scale;
        }

        return true;
    }

    private bool HasPendingFastThrow(PetRuntimeState rt) =>
        TryComputeThrowVelocity(rt, out _, out _);

    private void LaunchThrownPet(PetEntity pet, PetRuntimeState rt, double vx, double vy)
    {
        ClearDestination(rt);
        ClearPepeActivity(rt);
        ClearHazenActivity(rt);
        ResetThrowState(rt);
        rt.IsPerchedOnWindow = false;
        rt.IsFlying = false;
        rt.IsFalling = true;
        rt.IsThrown = true;
        rt.FallStartY = pet.PositionY;
        rt.VelocityX = vx;
        rt.VelocityY = vy;
        rt.TargetVelocityX = 0;
        rt.TargetVelocityY = 0;
        rt.HopOffsetY = 0;
        rt.FacingRight = vx >= 0;
        rt.AnimationState = PetAnimationState.Dragged;
        rt.FacingAngle = PetFacingAngle.Front;

        var speed = Math.Sqrt(vx * vx + vy * vy);
        var spinDir = Math.Abs(vx) > 40 ? Math.Sign(vx) : (rt.FacingRight ? 1 : -1);
        rt.ThrowSpinRateDegPerSec = spinDir * Math.Clamp(speed * 0.42, 180.0, 760.0);
        rt.ThrowSpinDegrees = 0;

        if (pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            var yell = pet.Species == PetSpecies.Pepe
                ? (_random.Next(3) switch
                {
                    0 => "ÁÁÁÁÁ!! BAY XA QUÁÀÀ!!",
                    1 => "ĐỪNG NÉM ẾCH MÀÀÀ!!",
                    _ => "Ứ Ừ CỨU TỚ VỚIIII!!"
                })
                : pet.Species == PetSpecies.Hazen
                    ? (_random.Next(3) switch
                    {
                        0 => "ÁÁÁ!! VỠ TRỨNG BÂY GIỜ!!",
                        1 => "ĐỪNG NÉM TRỨNG BẮC THẢO MÀ!!",
                        _ => "ỦA BAY ĐI ĐÂU ĐÂY TRỜI!!"
                    })
                    : "ÁÁÁ!! Bay đi đâu thế này!!";
            TriggerSpeech(pet.Id, yell, null, 2.2);
        }
    }

    private void TriggerWallSplat(PetEntity pet, PetRuntimeState rt, int side, double x, double y, double impactSpeed, bool isWindowWall = false)
    {
        var nextBounceCount = rt.WallBounceCount + 1;
        var preVy = rt.VelocityY;
        ResetThrowState(rt);
        rt.IsFalling = false;
        rt.IsWallSplatted = true;
        rt.WallSplatSide = side;
        rt.WallSplatElapsed = 0.0;
        rt.WallSplatImpactSpeed = impactSpeed;
        rt.WallBounceCount = nextBounceCount;
        rt.PreWallVelocityY = preVy;
        rt.IsWallRebound = IsElasticThrowSpecies(pet);
        // Keep full 0.16s face-smush on first wall slam; tighten compression slightly on rapid pinball ricochets!
        rt.WallSplatDuration = rt.IsWallRebound
            ? (nextBounceCount <= 1 ? 0.16 : Math.Clamp(0.125 - (nextBounceCount - 2) * 0.012, 0.075, 0.125))
            : Math.Clamp(0.85 + impactSpeed / 2200.0, 0.90, 1.55);
        // Encode whether this hit was on a window wall using WallSplatImpactSpeed? No, store exact velocity boost in WallBounceCount/flag cleanly:
        rt.ThrowLandingBlend = isWindowWall ? 1.0 : 0.0;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.ThrowSpinDegrees = 0;
        rt.ThrowSpinRateDegPerSec = 0;
        rt.DynamicTiltDegrees = 0;
        rt.HopOffsetY = 0;
        pet.PositionX = x;
        pet.PositionY = y;
        rt.AnimationState = PetAnimationState.Hurt;
        rt.FacingRight = side > 0;
        rt.ActiveQuirkEffect = pet.Species == PetSpecies.Pepe ? "tears" : "sparkle";
        rt.QuirkRemainingSeconds = Math.Max(rt.QuirkRemainingSeconds, rt.WallSplatDuration + 0.6);

        if (pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            var splatText = pet.Species == PetSpecies.Pepe
                ? (nextBounceCount switch
                {
                    1 => _random.Next(3) switch
                    {
                        0 => "BẸP!! Bật ngược rồi!!",
                        1 => "BỐP!! Bẹp dí cả mặt...",
                        _ => "Ối! Tường cứng quá!!"
                    },
                    2 => "Ơ dội ngược lại nữa kìa!!",
                    3 => "BÓNG BÀN À?? CHÓNG MẶT QUÁ!!",
                    _ => "XỈU... QUAY MÒNG MÒNG LUÔN RỒI!!"
                })
                : pet.Species == PetSpecies.Hazen
                    ? (nextBounceCount switch
                    {
                        1 => "BỘP!! Dội trứng rồi!!",
                        2 => "BẸP BẸP!! Lại văng qua bên kia!!",
                        3 => "TRỨNG CHỨ ĐÂU PHẢI BÓNG BÀN!!",
                        _ => "VỠ MẤT... DỪNG LẠI ĐIIII!!"
                    })
                    : "BẸP!! Dính tường rồi~";
            TriggerSpeech(pet.Id, splatText, null, 2.2);
        }
    }

    private void FinishHardThrowLanding(PetEntity pet, PetRuntimeState rt, double floorY)
    {
        pet.PositionY = floorY;
        ResetThrowState(rt);
        rt.IsFalling = false;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.DynamicTiltDegrees = 0;
        rt.SkipInitialLanding = false;

        if (pet.IsAlive)
        {
            var lockSec = pet.Species == PetSpecies.Pepe
                ? 2.4
                : pet.Species == PetSpecies.Hazen
                    ? 2.1
                    : HurtDurationSeconds;
            TriggerActionAnimation(pet.Id, PetAnimationState.Hurt, lockSec, PetFacingAngle.Front);
            if (pet.Species == PetSpecies.Pepe)
            {
                StartPepeActivityInternal(pet, rt, PepeActivity.FallRecover, lockSec);
            }
            else if (pet.Species == PetSpecies.Hazen)
            {
                StartHazenActivityInternal(pet, rt, HazenActivity.FallRecover, lockSec);
            }
            var ouchMsg = pet.Stage == GrowthStage.Egg
                ? "Á! Suýt vỡ vỏ rồi!"
                : pet.Species == PetSpecies.Pepe
                    ? "Ui da... quay cuồng cả đất trời..."
                    : pet.Species == PetSpecies.Hazen
                        ? "Hoa mắt... dập hết vỏ trứng rồi..."
                        : "Ui da! Đau quá~";
            TriggerSpeech(pet.Id, ouchMsg, null, 2.2);
        }
    }

    /// <summary>
    /// Checks whether the vertical edge of window <paramref name="w"/> is exposed at the pet's
    /// actual vertical band [impactY + 10, impactY + size - 10] (so two side-by-side windows
    /// forming a narrow corridor never mask each other's opposing walls!).
    /// </summary>
    private static bool IsThrowWallEdgeExposed(
        IReadOnlyList<WindowPlatformRect>? frames,
        WindowPlatformRect w,
        int edgeSide, // -1 = window's Left edge, +1 = window's Right edge
        double impactY,
        double size,
        WorkAreaRect area)
    {
        var edgeX = edgeSide < 0 ? w.Origin : w.Origin + w.Span;
        if (Math.Abs(edgeX - (edgeSide < 0 ? w.Left : w.Right)) > 1.0)
        {
            return false;
        }

        // Edge must lie strictly inside the work area so there is room to bounce off it
        if (edgeSide < 0 ? edgeX <= area.Left + 4.0 : edgeX >= area.Right - 4.0)
        {
            return false;
        }

        if (frames is null || frames.Count == 0)
        {
            return true;
        }

        var bandTop = impactY + Math.Min(14.0, size * 0.14);
        var bandBottom = impactY + size - Math.Min(14.0, size * 0.14);

        foreach (var front in frames)
        {
            if (SameFrame(w, front)) break;
            // Only occlude if the front window actually covers this vertical edge line at the pet's height
            if (front.Left <= edgeX + 2.0 && front.Right >= edgeX - 2.0 &&
                front.Top < bandBottom && front.Top + front.Height > bandTop)
            {
                return false;
            }
        }

        return true;
    }

    private readonly record struct WindowEdgeHit(
        int WallSplatSide,
        double ClampX,
        double ImpactY,
        double FractionT);

    /// <summary>
    /// Performs swept continuous collision detection along [prevX, targetX] against every open
    /// window's left &amp; right vertical edges and returns the earliest (closest) hit.
    /// </summary>
    private static bool TryFindClosestWindowEdgeCollision(
        IReadOnlyList<WindowPlatformRect>? frames,
        IReadOnlyList<WindowPlatformRect> openWindows,
        double prevX,
        double prevY,
        double targetX,
        double targetY,
        double vx,
        double size,
        WorkAreaRect workArea,
        double floorY,
        double maxX,
        out WindowEdgeHit closest)
    {
        closest = default;
        // Prefer full window frames (includes tall windows touching top of screen where pets cannot perch,
        // such as two side-by-side snapped Windows apps!) and fall back to openWindows if frames is null.
        var wallCandidates = frames is { Count: > 0 } ? frames : openWindows;
        if (wallCandidates.Count == 0 || Math.Abs(vx) < 40.0)
        {
            return false;
        }

        var dx = targetX - prevX;
        if (Math.Abs(dx) < 0.001)
        {
            return false;
        }

        bool found = false;
        double bestT = double.MaxValue;
        const double penetrationSlop = 26.0;

        foreach (var w in wallCandidates)
        {
            if ((w.OccluderOnly && !w.HasSolidWalls) || w.Height < 28.0) continue;

            if (vx > 0)
            {
                // Flying right into window's LEFT vertical edge
                if (prevX + size <= w.Left + penetrationSlop && targetX + size >= w.Left)
                {
                    var t = Math.Clamp((w.Left - (prevX + size)) / dx, 0.0, 1.0);
                    var hitY = Math.Clamp(prevY + (targetY - prevY) * t, workArea.Top, floorY);
                    if (hitY + size * 0.82 >= w.Top + 10.0 &&
                        hitY + size * 0.18 <= w.Top + w.Height - 10.0 &&
                        IsThrowWallEdgeExposed(frames, w, -1, hitY, size, workArea) &&
                        t < bestT)
                    {
                        bestT = t;
                        closest = new WindowEdgeHit(
                            WallSplatSide: 1,
                            ClampX: Math.Clamp(w.Left - size, workArea.Left, maxX),
                            ImpactY: hitY,
                            FractionT: t);
                        found = true;
                    }
                }
            }
            else
            {
                // Flying left into window's RIGHT vertical edge
                if (prevX >= w.Right - penetrationSlop && targetX <= w.Right)
                {
                    var t = Math.Clamp((w.Right - prevX) / dx, 0.0, 1.0);
                    var hitY = Math.Clamp(prevY + (targetY - prevY) * t, workArea.Top, floorY);
                    if (hitY + size * 0.82 >= w.Top + 10.0 &&
                        hitY + size * 0.18 <= w.Top + w.Height - 10.0 &&
                        IsThrowWallEdgeExposed(frames, w, 1, hitY, size, workArea) &&
                        t < bestT)
                    {
                        bestT = t;
                        closest = new WindowEdgeHit(
                            WallSplatSide: -1,
                            ClampX: Math.Clamp(w.Right, workArea.Left, maxX),
                            ImpactY: hitY,
                            FractionT: t);
                        found = true;
                    }
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Advances ballistic throw flight, wall-splat sticking &amp; elastic two-window ricochet, and floor skidding.
    /// Returns true if this state handled the pet's tick.
    /// </summary>
    private bool StepThrownPhysics(
        PetEntity pet,
        PetRuntimeState rt,
        double dt,
        WorkAreaRect workArea,
        double floorY,
        double maxX,
        IReadOnlyList<WindowPlatformRect>? frames,
        IReadOnlyList<WindowPlatformRect> openWindows)
    {
        var size = GetPetSize(pet);

        // Resolve compression before checking the floor, even for a low skid into a wall.
        if (rt.IsWallSplatted)
        {
            rt.WallSplatElapsed += dt;
            if (rt.IsWallRebound)
            {
                if (rt.WallSplatElapsed >= rt.WallSplatDuration)
                {
                    var direction = -rt.WallSplatSide;
                    var speed = rt.WallSplatImpactSpeed;
                    var bounceCount = Math.Max(1, rt.WallBounceCount);
                    var isHazen = pet.Species == PetSpecies.Hazen;
                    var fromWindowWall = rt.ThrowLandingBlend > 0.5;
                    rt.ThrowLandingBlend = 0;

                    rt.IsWallSplatted = false;
                    rt.IsThrown = rt.IsFalling = true;
                    rt.IsFloorSkidding = false;
                    rt.FallStartY = pet.PositionY;

                    // Elastic restitution: window-wall & multi-bounce ricochets stay lively for realistic
                    // ping-ponging between 2 windows, while an open-screen monitor-edge slam lands naturally.
                    var restitutionX = isHazen
                        ? (fromWindowWall || bounceCount >= 2 ? 0.81 : 0.68)
                        : (fromWindowWall || bounceCount >= 2 ? 0.77 : 0.53);
                    var maxReboundVx = isHazen ? 1260.0 : 1150.0;
                    var reboundVx = Math.Min(speed * restitutionX, maxReboundVx);
                    rt.VelocityX = direction * reboundVx;

                    if (bounceCount == 1)
                    {
                        rt.VelocityY = -Math.Clamp(speed * 0.16, 125.0, 330.0);
                    }
                    else
                    {
                        // Realistic gravity-coupled zigzag between 2 windows: absorb part of downward fall
                        // and apply a diminishing upward pop so the pet naturally descends over 3-6+ bounces!
                        var liftDecay = Math.Pow(0.84, bounceCount - 1);
                        var dampenedDown = Math.Clamp(rt.PreWallVelocityY * 0.24, -120.0, 140.0);
                        var wallKick = Math.Clamp(speed * (isHazen ? 0.16 : 0.14) * liftDecay, 55.0, 220.0);
                        rt.VelocityY = dampenedDown - wallKick;
                    }

                    rt.ThrowSpinRateDegPerSec = direction * Math.Clamp(reboundVx * (isHazen ? 0.42 : 0.34), 200.0, 620.0);
                    rt.FacingRight = direction > 0;
                    rt.AnimationState = PetAnimationState.Dragged;
                }
                return true;
            }
            var progress = Math.Clamp(rt.WallSplatElapsed / Math.Max(0.2, rt.WallSplatDuration), 0.0, 1.0);

            // Hold sticky on impact, then accelerate smoothly as gravity peels the pet downward
            double slideSpeed;
            if (progress < 0.36)
            {
                slideSpeed = 10.0 * (progress / 0.36);
            }
            else
            {
                var s = (progress - 0.36) / 0.64;
                slideSpeed = 16.0 + 245.0 * s * s;
            }

            pet.PositionY = Math.Min(floorY, pet.PositionY + slideSpeed * dt);
            pet.PositionX = Math.Clamp(pet.PositionX, workArea.Left, maxX);
            rt.AnimationState = PetAnimationState.Hurt;
            rt.HopOffsetY = 0;

            if (pet.PositionY >= floorY - 0.5)
            {
                FinishHardThrowLanding(pet, rt, floorY);
                return true;
            }

            if (rt.WallSplatElapsed >= rt.WallSplatDuration)
            {
                // Peel off the wall and tumble down to the floor — guarantee faceplant on floor impact!
                var peelSide = rt.WallSplatSide;
                ResetThrowState(rt);
                rt.IsFalling = true;
                rt.FallStartY = Math.Min(pet.PositionY, floorY - HurtFallThresholdPx - 12.0);
                rt.VelocityX = -peelSide * 95.0;
                rt.VelocityY = -25.0;
                rt.AnimationState = PetAnimationState.Dragged;
                rt.AiNextActionInSeconds = 1.0;
            }
            return true;
        }

        // 2. Skidding face-down across the floor after a fast low-angle throw
        if (rt.IsFloorSkidding)
        {
            var prevSkidX = pet.PositionX;
            pet.PositionY = floorY;
            var nextX = pet.PositionX + rt.VelocityX * dt;
            rt.VelocityX *= Math.Exp(-5.5 * dt);
            rt.AnimationState = PetAnimationState.Hurt;
            rt.HopOffsetY = 0;

            if (nextX <= workArea.Left && rt.VelocityX < -WallSplatMinSpeedPxPerSec)
            {
                TriggerWallSplat(pet, rt, -1, workArea.Left, floorY - 6.0, Math.Abs(rt.VelocityX));
                return true;
            }
            if (nextX >= maxX && rt.VelocityX > WallSplatMinSpeedPxPerSec)
            {
                TriggerWallSplat(pet, rt, 1, maxX, floorY - 6.0, Math.Abs(rt.VelocityX));
                return true;
            }

            // Skidding into the vertical side of an open window reaching floor level also rebounds!
            if (pet.IsAlive && pet.Stage != GrowthStage.Egg &&
                Math.Abs(rt.VelocityX) >= RicochetInitialMinSpeedPxPerSec &&
                TryFindClosestWindowEdgeCollision(
                    frames, openWindows, prevSkidX, floorY, nextX, floorY, rt.VelocityX, size, workArea, floorY, maxX, out var skidHit))
            {
                TriggerWallSplat(pet, rt, skidHit.WallSplatSide, skidHit.ClampX, floorY - 6.0, Math.Abs(rt.VelocityX), isWindowWall: true);
                return true;
            }

            pet.PositionX = Math.Clamp(nextX, workArea.Left, maxX);
            if (Math.Abs(rt.VelocityX) <= 30.0)
            {
                FinishHardThrowLanding(pet, rt, floorY);
            }
            return true;
        }

        // 3. Mid-air ballistic flight after being thrown!
        if (!rt.IsThrown)
        {
            return false;
        }

        rt.IsFlying = false;
        rt.HopOffsetY = 0;

        // Light aerodynamic drag lets a flick sail far across wide monitors
        rt.VelocityX *= Math.Exp(-0.26 * dt);
        // Keep sliding horizontally while the body compresses against the floor.
        var flightDt = dt;
        if (rt.FloorContactSeconds > 0)
        {
            pet.PositionY = floorY;
            flightDt = Math.Max(0, dt - rt.FloorContactSeconds);
            rt.FloorContactSeconds = Math.Max(0, rt.FloorContactSeconds - dt);
            if (rt.FloorContactSeconds == 0)
                rt.VelocityY = -rt.BounceLaunchSpeed;
        }

        var prevX = pet.PositionX;
        var prevY = pet.PositionY;
        var prevBottomY = pet.PositionY + size;
        var targetX = pet.PositionX + rt.VelocityX * dt;
        var targetY = pet.PositionY + (rt.VelocityY + 0.5 * GravityPxPerSec2 * flightDt) * flightDt;
        rt.VelocityY += GravityPxPerSec2 * flightDt;
        rt.ThrowLandingBlend = rt.VelocityY > 0
            ? Math.Clamp(1 - (floorY - targetY) / (0.14 * rt.VelocityY), 0, 1)
            : 0;

        rt.ThrowSpinDegrees = (rt.ThrowSpinDegrees + rt.ThrowSpinRateDegPerSec * dt) % 360.0;
        rt.DynamicTiltDegrees = rt.ThrowSpinDegrees;
        if (Math.Abs(rt.VelocityX) > 20.0)
        {
            rt.FacingRight = rt.VelocityX > 0;
        }
        rt.AnimationState = PetAnimationState.Dragged;

        // Ceiling bonk!
        if (targetY <= workArea.Top && rt.VelocityY < 0)
        {
            targetY = workArea.Top;
            var impact = Math.Abs(rt.VelocityY);
            rt.VelocityY = impact * 0.42;
            rt.VelocityX *= 0.88;
            rt.ThrowSpinRateDegPerSec *= -0.75;
            if (impact > 240.0 && pet.IsAlive && pet.Stage != GrowthStage.Egg)
            {
                TriggerSpeech(pet.Id, "BỐP! Đụng trần rồi!!", null, 1.8);
            }
        }

        // Underside of an open window bonk when thrown upward
        var undersideWindows = frames is { Count: > 0 } ? frames : openWindows;
        if (rt.VelocityY < -60.0 && undersideWindows.Count > 0 && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            var petCx = targetX + size * 0.5;
            foreach (var w in undersideWindows)
            {
                if ((w.OccluderOnly && !w.HasSolidWalls) || w.Width < size * 0.6) continue;
                var winBottom = w.Top + w.Height;
                if (petCx >= w.Left + 8.0 && petCx <= w.Right - 8.0 &&
                    prevY >= winBottom - 16.0 && targetY <= winBottom)
                {
                    targetY = winBottom;
                    rt.VelocityY = Math.Abs(rt.VelocityY) * 0.46;
                    rt.VelocityX *= 0.88;
                    rt.ThrowSpinRateDegPerSec *= -0.75;
                    TriggerSpeech(pet.Id, "CỘP! Đụng đáy cửa sổ!!", null, 1.6);
                    break;
                }
            }
        }

        var minWindowSplatSpeed = IsElasticThrowSpecies(pet)
            ? (rt.WallBounceCount > 0 ? RicochetChainMinSpeedPxPerSec : RicochetInitialMinSpeedPxPerSec)
            : WallSplatMinSpeedPxPerSec;

        // Swept collision against open window vertical edges (check before monitor edges so nearer windows win!)
        if ((frames is { Count: > 0 } || openWindows.Count > 0) && pet.IsAlive && pet.Stage != GrowthStage.Egg &&
            TryFindClosestWindowEdgeCollision(
                frames, openWindows, prevX, prevY, targetX, targetY, rt.VelocityX, size, workArea, floorY, maxX, out var winHit))
        {
            var impactX = Math.Abs(rt.VelocityX);
            if (impactX >= minWindowSplatSpeed)
            {
                TriggerWallSplat(pet, rt, winHit.WallSplatSide, winHit.ClampX, winHit.ImpactY, impactX, isWindowWall: true);
                return true;
            }

            // Gentle low-speed bounce off window side so pet never phases through a window edge
            targetX = winHit.ClampX;
            rt.VelocityX = -rt.VelocityX * 0.45;
            rt.ThrowSpinRateDegPerSec *= -0.6;
        }

        // Monitor edges (keep WallSplatMinSpeedPxPerSec after floor bounce so open-screen throws settle cleanly)
        var minMonitorSplatSpeed = (IsElasticThrowSpecies(pet) && rt.WallBounceCount > 0 && rt.ThrowBounces == 0)
            ? RicochetChainMinSpeedPxPerSec
            : WallSplatMinSpeedPxPerSec;
        if (targetX <= workArea.Left && rt.VelocityX < 0)
        {
            var impactX = Math.Abs(rt.VelocityX);
            if (impactX >= minMonitorSplatSpeed)
            {
                TriggerWallSplat(pet, rt, -1, workArea.Left, Math.Clamp(targetY, workArea.Top, floorY), impactX);
                return true;
            }
            targetX = workArea.Left;
            rt.VelocityX = impactX * 0.45;
        }
        else if (targetX >= maxX && rt.VelocityX > 0)
        {
            var impactX = Math.Abs(rt.VelocityX);
            if (impactX >= minMonitorSplatSpeed)
            {
                TriggerWallSplat(pet, rt, 1, maxX, Math.Clamp(targetY, workArea.Top, floorY), impactX);
                return true;
            }
            targetX = maxX;
            rt.VelocityX = -impactX * 0.45;
        }

        // Floor contact, progressively smaller rebounds, then a face-down skid.
        if (rt.FloorContactSeconds > 0)
        {
            pet.PositionX = Math.Clamp(targetX, workArea.Left, maxX);
            return true;
        }
        if (targetY >= floorY)
        {
            pet.PositionX = Math.Clamp(targetX, workArea.Left, maxX);
            pet.PositionY = floorY;

            var firstImpact = rt.ThrowBounces == 0;
            var hardHit = rt.VelocityY > 380 || Math.Abs(rt.VelocityX) > 360;
            var canRebound = IsElasticThrowSpecies(pet);
            if (canRebound && (firstImpact ? hardHit : rt.ThrowBounces < 3 && rt.BounceLaunchSpeed >= 190))
            {
                // A shallow fast throw also produces lift. Dampen from the last launch
                // speed so frame rounding at touchdown cannot add energy.
                rt.BounceLaunchSpeed = firstImpact
                    ? Math.Clamp(rt.VelocityY * 0.32 + Math.Abs(rt.VelocityX) * 0.075, 235, 420)
                    : rt.BounceLaunchSpeed * 0.56;
                rt.ThrowBounces++;
                rt.FloorContactSeconds = BounceContactDuration(rt.BounceLaunchSpeed);
                rt.IsWallRebound = false;
                rt.ThrowSpinDegrees = rt.ThrowSpinRateDegPerSec = rt.DynamicTiltDegrees = 0;
                rt.VelocityY = 0;
                rt.VelocityX *= firstImpact ? 0.58 : 0.72;
                if (firstImpact && pet.IsAlive)
                {
                    TriggerSpeech(
                        pet.Id,
                        pet.Species == PetSpecies.Hazen ? "BỘP! Trứng nảy tưng luôn!!" : "BỘP! Nảy tưng luôn!!",
                        null,
                        1.8);
                }
                return true;
            }

            if (firstImpact && hardHit)
            {
                rt.ThrowBounces = 1;
                rt.VelocityY = -Math.Clamp(rt.VelocityY * 0.36, 175.0, 440.0);
                rt.VelocityX *= 0.72;
                rt.ThrowSpinRateDegPerSec *= 0.65;
                if (pet.IsAlive && pet.Stage != GrowthStage.Egg)
                {
                    TriggerSpeech(pet.Id, "BỐP! Nảy tưng luôn!!", null, 1.8);
                }
                return true;
            }

            if (Math.Abs(rt.VelocityX) >= 150.0)
            {
                rt.IsThrown = false;
                rt.IsFalling = false;
                rt.IsFloorSkidding = true;
                rt.VelocityY = 0;
                rt.ThrowSpinDegrees = 0;
                rt.ThrowSpinRateDegPerSec = 0;
                rt.DynamicTiltDegrees = 0;
                rt.AnimationState = PetAnimationState.Hurt;
                if (pet.IsAlive && pet.Stage != GrowthStage.Egg)
                {
                    TriggerSpeech(pet.Id, "Kétttt... trượt dài luôn rồi!!", null, 1.8);
                }
                return true;
            }

            FinishHardThrowLanding(pet, rt, floorY);
            return true;
        }

        // Top ledge interaction with open windows while descending
        var newBottomY = targetY + size;
        if (rt.VelocityY > 0 && openWindows.Count > 0 && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            var petCx = targetX + size * 0.5;
            foreach (var win in openWindows)
            {
                if (win.OccluderOnly || win.Width < size * 0.9) continue;
                if (petCx >= win.Left + 8 && petCx <= win.Right - 8 &&
                    prevBottomY <= win.Top + 14.0 && newBottomY >= win.Top)
                {
                    // High-speed ricochet glances & bounces off the window top; slower descent crash-lands onto it!
                    if (Math.Abs(rt.VelocityX) >= 360.0 && rt.VelocityY > 140.0)
                    {
                        targetY = Math.Max(workArea.Top, win.Top - size);
                        rt.VelocityY = -Math.Clamp(rt.VelocityY * 0.46, 150.0, 380.0);
                        rt.VelocityX *= 0.84;
                        rt.ThrowSpinRateDegPerSec *= 0.82;
                        break;
                    }

                    if (Math.Abs(rt.VelocityX) < 360.0)
                    {
                        pet.PositionX = Math.Clamp(targetX, workArea.Left, maxX);
                        ResetThrowState(rt);
                        PerchPetOnWindow(pet, rt, win, workArea);
                        var lockSec = pet.Species == PetSpecies.Pepe ? 2.4 : pet.Species == PetSpecies.Hazen ? 2.1 : HurtDurationSeconds;
                        TriggerActionAnimation(pet.Id, PetAnimationState.Hurt, lockSec, PetFacingAngle.Front);
                        if (pet.Species == PetSpecies.Pepe)
                        {
                            StartPepeActivityInternal(pet, rt, PepeActivity.FallRecover, lockSec);
                        }
                        else if (pet.Species == PetSpecies.Hazen)
                        {
                            StartHazenActivityInternal(pet, rt, HazenActivity.FallRecover, lockSec);
                        }
                        TriggerSpeech(pet.Id, "Ui da! Đáp xuống cửa sổ luôn~", null, 2.2);
                        return true;
                    }
                }
            }
        }

        pet.PositionX = Math.Clamp(targetX, workArea.Left, maxX);
        pet.PositionY = Math.Clamp(targetY, workArea.Top, floorY);
        return true;
    }
}
