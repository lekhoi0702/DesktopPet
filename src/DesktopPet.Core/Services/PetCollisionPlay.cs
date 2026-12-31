using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed partial class DesktopWorldEngine
{
    public const double PetBodyHalfWidthFactor = 0.28;
    private const double DodgeLookaheadPx = 34.0;
    private readonly Dictionary<(Guid Low, Guid High), DateTimeOffset> _dodgeDecisionCooldowns = [];

    public static double GetBodyHalfWidth(PetEntity pet) =>
        GetPetSize(pet) * PetBodyHalfWidthFactor;

    public static double GetBodyContactDistance(PetEntity a, PetEntity b) =>
        GetBodyHalfWidth(a) + GetBodyHalfWidth(b);

    private static void ClearDodgeJump(PetRuntimeState rt)
    {
        rt.IsDodgeJumping = false;
        rt.DodgeJumpElapsed = 0.0;
        rt.DodgeJumpDuration = 0.0;
    }

    private static void ClearCollisionBump(PetRuntimeState rt)
    {
        rt.CollisionBumpRemainingSeconds = 0.0;
        rt.CollisionBumpVelocityX = 0.0;
    }

    private bool HasStackedRider(Guid petId, IReadOnlyList<PetEntity> pets)
    {
        for (int i = 0; i < pets.Count; i++)
        {
            if (_runtimes.TryGetValue(pets[i].Id, out var r) && r.StackedOnPetId == petId)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsSolidBodyCollidable(PetEntity pet, PetRuntimeState rt)
    {
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsInHouse || pet.IsOnSleepBed)
        {
            return false;
        }

        if (rt.IsDragging || rt.IsFalling || rt.IsThrown || rt.IsWallSplatted || rt.IsFloorSkidding ||
            rt.IsBathing || rt.OnRide || rt.StackedOnPetId.HasValue || rt.IsClimbingEdge ||
            rt.IsJumpClimbing || rt.IsFlying || rt.IsDodgeJumping || rt.PairSceneId.HasValue)
        {
            return false;
        }

        if (pet.Species == PetSpecies.Pepe &&
            rt.PepeAction is PepeActivity.ScreenWallClimb && rt.PepeScreenWallReachedEdge)
        {
            return false;
        }

        if (pet.Species == PetSpecies.Hazen &&
            rt.HazenAction is HazenActivity.ScreenWallClimb && rt.HazenScreenWallReachedEdge)
        {
            return false;
        }

        return true;
    }

    private static bool AreVerticallyOverlappingOnSameSurface(
        PetEntity a, PetRuntimeState rtA,
        PetEntity b, PetRuntimeState rtB)
    {
        if (rtA.IsPerchedOnWindow != rtB.IsPerchedOnWindow)
        {
            return false;
        }

        if (rtA.IsPerchedOnWindow)
        {
            if (rtA.Support is not { } sa || rtB.Support is not { } sb || !SameFrame(sa, sb))
            {
                return false;
            }
        }

        double sizeA = GetPetSize(a);
        double sizeB = GetPetSize(b);
        double topMax = Math.Max(a.PositionY, b.PositionY);
        double botMin = Math.Min(a.PositionY + sizeA, b.PositionY + sizeB);
        double overlap = botMin - topMax;
        return overlap >= Math.Min(sizeA, sizeB) * 0.45;
    }

    private static (double MinX, double MaxX) GetWalkableHorizontalBounds(
        PetEntity pet, PetRuntimeState rt, WorkAreaRect workArea)
    {
        double size = GetPetSize(pet);
        double screenMaxX = Math.Max(workArea.Left, workArea.Right - size);
        if (rt.IsPerchedOnWindow && rt.Support is { } w)
        {
            double minX = Math.Clamp(w.Left + 8.0, workArea.Left, screenMaxX);
            double maxX = Math.Clamp(w.Right - size - 8.0, minX, screenMaxX);
            return (minX, maxX);
        }

        return (workArea.Left, screenMaxX);
    }

    private bool AdvanceDodgeJump(
        PetEntity pet,
        PetRuntimeState rt,
        IReadOnlyList<WindowPlatformRect> openWindows,
        WorkAreaRect workArea,
        double floorY,
        double dt)
    {
        if (!rt.IsDodgeJumping)
        {
            return false;
        }

        if (!pet.IsAlive || pet.IsSick || pet.IsInHouse || pet.IsOnSleepBed ||
            rt.IsDragging || rt.IsBathing || rt.OnRide || rt.PairSceneId.HasValue)
        {
            ClearDodgeJump(rt);
            return false;
        }

        double size = GetPetSize(pet);
        if (rt.IsPerchedOnWindow)
        {
            var oldSupport = rt.Support;
            var tracked = TrackSupport(openWindows, pet, rt, size);
            if (!tracked.HasValue)
            {
                ClearDodgeJump(rt);
                LeaveWindow(pet, rt, floorY, soft: false);
                return true;
            }

            if (oldSupport.HasValue)
            {
                double winDx = TranslationX(oldSupport.Value, tracked.Value);
                double winDy = tracked.Value.Top - oldSupport.Value.Top;
                rt.DodgeJumpStartX += winDx;
                rt.DodgeJumpTargetX += winDx;
                rt.DodgeJumpStartY += winDy;
                rt.DodgeJumpTargetY += winDy;
            }
            rt.Support = tracked.Value;
            rt.PerchWindowLeft = tracked.Value.Left;
            rt.PerchWindowRight = tracked.Value.Right;
            rt.PerchWindowTop = tracked.Value.Top;
        }

        var (minX, maxX) = GetWalkableHorizontalBounds(pet, rt, workArea);
        rt.DodgeJumpElapsed += dt;
        double t = Math.Clamp(rt.DodgeJumpElapsed / Math.Max(0.15, rt.DodgeJumpDuration), 0.0, 1.0);
        // 0..0.12 crouch anticipation, 0.12..0.92 parabolic vault over friend, 0.92..1.0 cushioned touchdown
        double airT = Math.Clamp((t - 0.12) / 0.80, 0.0, 1.0);

        double nextX = rt.DodgeJumpStartX + (rt.DodgeJumpTargetX - rt.DodgeJumpStartX) * airT;
        double apexY = Math.Max(workArea.Top + 4.0, Math.Min(rt.DodgeJumpStartY, rt.DodgeJumpTargetY) - rt.DodgeJumpApexHeight);
        double ctrlY = 2.0 * apexY - 0.5 * (rt.DodgeJumpStartY + rt.DodgeJumpTargetY);
        double nextY = (1.0 - airT) * (1.0 - airT) * rt.DodgeJumpStartY
                     + 2.0 * (1.0 - airT) * airT * ctrlY
                     + airT * airT * rt.DodgeJumpTargetY;

        pet.PositionX = Math.Clamp(nextX, minX, maxX);
        pet.PositionY = Math.Clamp(nextY, workArea.Top, floorY);
        rt.HopOffsetY = 0.0;
        rt.FacingRight = rt.DodgeJumpTargetX >= rt.DodgeJumpStartX;
        rt.FacingAngle = PetFacingAngle.ThreeQuarterFront;
        rt.AnimationState = t is >= 0.18 and <= 0.84 ? PetAnimationState.Happy : PetAnimationState.Walk;

        if (t >= 1.0)
        {
            pet.PositionX = Math.Clamp(rt.DodgeJumpTargetX, minX, maxX);
            pet.PositionY = Math.Clamp(rt.DodgeJumpTargetY, workArea.Top, floorY);
            double dir = rt.FacingRight ? 1.0 : -1.0;
            ClearDodgeJump(rt);
            rt.CollisionCooldownSeconds = Math.Max(rt.CollisionCooldownSeconds, 0.50);
            double pace = LifeStageProfile.For(pet.Stage).Pace;
            rt.VelocityX = dir * WalkSpeedPxPerSec * 0.85 * pace;
            rt.TargetVelocityX = dir * WalkSpeedPxPerSec * 0.95 * pace;
            rt.VelocityY = 0.0;
            rt.TargetVelocityY = 0.0;
            rt.AnimationState = PetAnimationState.Walk;
            if (rt.AiNextActionInSeconds < 0.7)
            {
                rt.AiNextActionInSeconds = 0.9 + _random.NextDouble() * 0.8;
            }
        }

        return true;
    }

    private bool AdvanceCollisionBump(
        PetEntity pet,
        PetRuntimeState rt,
        IReadOnlyList<WindowPlatformRect> openWindows,
        WorkAreaRect workArea,
        double floorY,
        double dt)
    {
        if (rt.CollisionCooldownSeconds > 0)
        {
            rt.CollisionCooldownSeconds = Math.Max(0.0, rt.CollisionCooldownSeconds - dt);
        }

        if (rt.CollisionBumpRemainingSeconds <= 0)
        {
            return false;
        }

        if (!pet.IsAlive || pet.IsInHouse || pet.IsOnSleepBed ||
            rt.IsDragging || rt.IsFalling || rt.IsThrown || rt.IsWallSplatted ||
            rt.IsBathing || rt.OnRide || rt.PairSceneId.HasValue)
        {
            ClearCollisionBump(rt);
            return false;
        }

        double size = GetPetSize(pet);
        if (rt.IsPerchedOnWindow)
        {
            var tracked = TrackSupport(openWindows, pet, rt, size);
            if (!tracked.HasValue)
            {
                ClearCollisionBump(rt);
                LeaveWindow(pet, rt, floorY, soft: false);
                return true;
            }
            rt.Support = tracked.Value;
            rt.PerchWindowLeft = tracked.Value.Left;
            rt.PerchWindowRight = tracked.Value.Right;
            rt.PerchWindowTop = tracked.Value.Top;
            pet.PositionY = GetWindowPerchY(pet, tracked.Value.Top, workArea, floorY);
        }

        var (minX, maxX) = GetWalkableHorizontalBounds(pet, rt, workArea);
        rt.CollisionBumpRemainingSeconds = Math.Max(0.0, rt.CollisionBumpRemainingSeconds - dt);
        pet.PositionX = Math.Clamp(pet.PositionX + rt.CollisionBumpVelocityX * dt, minX, maxX);
        rt.CollisionBumpVelocityX *= Math.Exp(-7.5 * dt);
        rt.VelocityX = rt.CollisionBumpVelocityX;
        rt.VelocityY = 0.0;
        rt.DynamicTiltDegrees *= Math.Max(0.0, 1.0 - dt * 5.0);

        if (pet.Species is not (PetSpecies.Pepe or PetSpecies.Hazen))
        {
            double popPhase = Math.Clamp(rt.CollisionBumpRemainingSeconds / 0.38, 0.0, 1.0);
            rt.HopOffsetY = -Math.Sin(popPhase * Math.PI) * 7.5;
        }
        else
        {
            rt.HopOffsetY = 0.0;
        }

        if (rt.CollisionBumpRemainingSeconds <= 0)
        {
            rt.CollisionBumpVelocityX = 0.0;
            rt.HopOffsetY = 0.0;
            if (rt.AnimationState == PetAnimationState.Hurt)
            {
                rt.AnimationState = Math.Abs(rt.TargetVelocityX) > 4.0 ? PetAnimationState.Walk : PetAnimationState.Idle;
            }
        }

        return true;
    }

    public bool TryStartDodgeJump(
        PetEntity jumper,
        PetEntity obstacle,
        IReadOnlyList<PetEntity> allPets,
        WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(jumper);
        ArgumentNullException.ThrowIfNull(obstacle);
        ArgumentNullException.ThrowIfNull(allPets);

        var rtJ = GetOrCreateRuntime(jumper);
        var rtO = GetOrCreateRuntime(obstacle);
        if (!CanPetStartDodgeJump(jumper, rtJ, allPets))
        {
            return false;
        }

        double sizeJ = GetPetSize(jumper);
        double sizeO = GetPetSize(obstacle);
        double centerJ = jumper.PositionX + sizeJ / 2.0;
        double centerO = obstacle.PositionX + sizeO / 2.0;
        double dir = centerO >= centerJ ? 1.0 : -1.0;

        if (!TryComputeDodgeLandingX(jumper, rtJ, obstacle, dir, allPets, workArea, out double landingX))
        {
            return false;
        }

        double apexHeight = Math.Max(sizeO * 0.80, 74.0);
        double maxAvailableLift = jumper.PositionY - (workArea.Top + 4.0);
        if (maxAvailableLift < Math.Min(sizeO * 0.55, 52.0))
        {
            return false;
        }

        apexHeight = Math.Min(apexHeight, maxAvailableLift);
        double span = Math.Abs(landingX - jumper.PositionX);

        rtJ.IsDodgeJumping = true;
        rtJ.DodgeJumpStartX = jumper.PositionX;
        rtJ.DodgeJumpStartY = jumper.PositionY;
        rtJ.DodgeJumpTargetX = landingX;
        rtJ.DodgeJumpTargetY = jumper.PositionY;
        rtJ.DodgeJumpApexHeight = apexHeight;
        rtJ.DodgeJumpElapsed = 0.0;
        rtJ.DodgeJumpDuration = Math.Clamp(0.46 + span / 460.0, 0.50, 0.68);
        rtJ.FacingRight = dir > 0;
        rtJ.VelocityX = 0.0;
        rtJ.VelocityY = 0.0;
        rtJ.HopOffsetY = 0.0;
        rtJ.CollisionCooldownSeconds = 0.85;
        rtO.CollisionCooldownSeconds = Math.Max(rtO.CollisionCooldownSeconds, 0.35);

        if (rtJ.SpeechText is null && _random.NextDouble() < 0.35)
        {
            var line = _random.Next(3) switch
            {
                0 => "Hop! Nhảy né nhé~",
                1 => "Vèo qua đầu bạn luôn~",
                _ => "Nhảy qua cái nào!"
            };
            TriggerSpeech(jumper.Id, line, "sparkle", 1.8);
        }

        return true;
    }

    private bool CanPetStartDodgeJump(PetEntity pet, PetRuntimeState rt, IReadOnlyList<PetEntity> allPets)
    {
        if (!IsSolidBodyCollidable(pet, rt) || pet.IsSick ||
            pet.Stage is GrowthStage.Newborn or GrowthStage.Senior ||
            rt.AnimationState == PetAnimationState.Sleep ||
            rt.CollisionCooldownSeconds > 0 ||
            rt.CollisionBumpRemainingSeconds > 0 ||
            rt.ActionLockRemainingSeconds > 0 ||
            HasStackedRider(pet.Id, allPets))
        {
            return false;
        }

        if (pet.Species == PetSpecies.Pepe &&
            rt.PepeAction is not (PepeActivity.None or PepeActivity.Braking))
        {
            return false;
        }

        if (pet.Species == PetSpecies.Hazen &&
            rt.HazenAction is not (HazenActivity.None or HazenActivity.Braking))
        {
            return false;
        }

        return true;
    }

    private bool TryComputeDodgeLandingX(
        PetEntity jumper,
        PetRuntimeState rtJ,
        PetEntity obstacle,
        double dir,
        IReadOnlyList<PetEntity> allPets,
        WorkAreaRect workArea,
        out double landingX)
    {
        double sizeJ = GetPetSize(jumper);
        double sizeO = GetPetSize(obstacle);
        double centerO = obstacle.PositionX + sizeO / 2.0;
        double contactDist = GetBodyContactDistance(jumper, obstacle);
        double desiredCenterX = centerO + dir * (contactDist + 16.0);
        landingX = desiredCenterX - sizeJ / 2.0;

        var (minX, maxX) = GetWalkableHorizontalBounds(jumper, rtJ, workArea);
        if (landingX < minX || landingX > maxX)
        {
            return false;
        }

        double landCenterX = landingX + sizeJ / 2.0;
        // Make sure we don't jump over pet B just to land directly on top of pet C.
        for (int i = 0; i < allPets.Count; i++)
        {
            var other = allPets[i];
            if (other.Id == jumper.Id || other.Id == obstacle.Id) continue;
            var rtOther = GetOrCreateRuntime(other);
            if (!IsSolidBodyCollidable(other, rtOther)) continue;
            if (!AreVerticallyOverlappingOnSameSurface(jumper, rtJ, other, rtOther)) continue;

            double otherCenter = other.PositionX + GetPetSize(other) / 2.0;
            double reqGap = GetBodyContactDistance(jumper, other) + 4.0;
            if (Math.Abs(landCenterX - otherCenter) < reqGap)
            {
                return false;
            }
        }

        return true;
    }

    private bool CanPairInteractRightNow(PetEntity a, PetRuntimeState rtA, PetEntity b, PetRuntimeState rtB, DateTimeOffset now)
    {
        if (Ball.IsActive || Laser.IsActive || rtA.IsPerchedOnWindow || rtB.IsPerchedOnWindow ||
            a.IsSick || b.IsSick || rtA.DestinationWindow.HasValue || rtB.DestinationWindow.HasValue)
        {
            return false;
        }

        var key = PairKey(a.Id, b.Id);
        if (_pairCooldowns.TryGetValue(key, out var last) &&
            (now - last).TotalSeconds < PairInteractionCooldownSeconds)
        {
            return false;
        }

        return true;
    }

    private void ResolvePetCollisions(
        IReadOnlyList<PetEntity> pets,
        double dt,
        WorkAreaRect workArea,
        DateTimeOffset now,
        Dictionary<Guid, double> prevCenterXByPetId)
    {
        if (pets.Count < 2)
        {
            return;
        }

        // Pass 1: Proactive jump-dodge when closing in on another pet with room to vault over.
        for (int i = 0; i < pets.Count; i++)
        {
            var a = pets[i];
            var rtA = GetOrCreateRuntime(a);
            if (!IsSolidBodyCollidable(a, rtA)) continue;

            for (int j = i + 1; j < pets.Count; j++)
            {
                var b = pets[j];
                var rtB = GetOrCreateRuntime(b);
                if (!IsSolidBodyCollidable(b, rtB)) continue;
                if (!AreVerticallyOverlappingOnSameSurface(a, rtA, b, rtB)) continue;

                // Don't dodge prematurely if these two pets are eligible to trigger a meeting at <= 72 px.
                if (CanPairInteractRightNow(a, rtA, b, rtB, now)) continue;

                double centerA = a.PositionX + GetPetSize(a) / 2.0;
                double centerB = b.PositionX + GetPetSize(b) / 2.0;
                double dx = centerB - centerA;
                double absDx = Math.Abs(dx);
                double contactDist = GetBodyContactDistance(a, b);
                if (absDx > contactDist + DodgeLookaheadPx || absDx < contactDist * 0.65) continue;

                double dirAtoB = dx >= 0 ? 1.0 : -1.0;
                double closingSpeed = rtA.VelocityX * dirAtoB - rtB.VelocityX * dirAtoB;
                if (closingSpeed <= 18.0) continue;

                bool aMovingToward = rtA.VelocityX * dirAtoB > 16.0 && CanPetStartDodgeJump(a, rtA, pets);
                bool bMovingToward = rtB.VelocityX * (-dirAtoB) > 16.0 && CanPetStartDodgeJump(b, rtB, pets);
                if (!aMovingToward && !bMovingToward) continue;

                // Roll jump-dodge vs bump ONCE per approach so behavior is identical across 30/60/120 FPS.
                var decisionKey = PairKey(a.Id, b.Id);
                if (_dodgeDecisionCooldowns.TryGetValue(decisionKey, out var decidedAt) &&
                    (now - decidedAt).TotalSeconds < 1.1)
                {
                    continue;
                }
                _dodgeDecisionCooldowns[decisionKey] = now;

                bool purposeDriven = rtA.DestinationKind != PetDestinationKind.None ||
                                     rtB.DestinationKind != PetDestinationKind.None ||
                                     Ball.IsActive || Laser.IsActive;
                double dodgeChance = purposeDriven ? 0.85 : closingSpeed >= 135.0 ? 0.45 : 0.60;
                if (_random.NextDouble() >= dodgeChance) continue;

                bool jumped = false;
                if (aMovingToward && (!bMovingToward || Math.Abs(rtA.VelocityX) >= Math.Abs(rtB.VelocityX)))
                {
                    jumped = TryStartDodgeJump(a, b, pets, workArea);
                    if (!jumped && bMovingToward) jumped = TryStartDodgeJump(b, a, pets, workArea);
                }
                else if (bMovingToward)
                {
                    jumped = TryStartDodgeJump(b, a, pets, workArea);
                    if (!jumped && aMovingToward) jumped = TryStartDodgeJump(a, b, pets, workArea);
                }

                if (jumped) break;
            }
        }

        // Pass 2: Strict non-penetration, anti-tunneling, and elastic bump reactions (2 iterations for crowds).
        for (int iter = 0; iter < 2; iter++)
        {
            bool anyOverlap = false;
            for (int i = 0; i < pets.Count; i++)
            {
                var a = pets[i];
                var rtA = GetOrCreateRuntime(a);
                if (!IsSolidBodyCollidable(a, rtA)) continue;

                for (int j = i + 1; j < pets.Count; j++)
                {
                    var b = pets[j];
                    var rtB = GetOrCreateRuntime(b);
                    if (!IsSolidBodyCollidable(b, rtB)) continue;
                    if (!AreVerticallyOverlappingOnSameSurface(a, rtA, b, rtB)) continue;

                    double sizeA = GetPetSize(a);
                    double sizeB = GetPetSize(b);
                    double centerA = a.PositionX + sizeA / 2.0;
                    double centerB = b.PositionX + sizeB / 2.0;

                    // Anti-tunneling: preserve left/right ordering from before this tick's movement.
                    double prevB = 0.0;
                    bool hasPrev = prevCenterXByPetId.TryGetValue(a.Id, out double prevA) &&
                                   prevCenterXByPetId.TryGetValue(b.Id, out prevB);
                    bool aIsLeft;
                    if (hasPrev && Math.Abs(prevB - prevA) > 0.5)
                    {
                        aIsLeft = prevA < prevB;
                    }
                    else if (Math.Abs(centerB - centerA) > 0.5)
                    {
                        aIsLeft = centerA < centerB;
                    }
                    else
                    {
                        aIsLeft = a.Id.CompareTo(b.Id) < 0;
                    }

                    var left = aIsLeft ? a : b;
                    var right = aIsLeft ? b : a;
                    var rtL = aIsLeft ? rtA : rtB;
                    var rtR = aIsLeft ? rtB : rtA;
                    double sizeL = aIsLeft ? sizeA : sizeB;
                    double sizeR = aIsLeft ? sizeB : sizeA;
                    double centerL = aIsLeft ? centerA : centerB;
                    double centerR = aIsLeft ? centerB : centerA;

                    double contactDist = GetBodyContactDistance(left, right);
                    double gap = centerR - centerL;
                    if (gap >= contactDist) continue;

                    anyOverlap = true;
                    double overlap = contactDist - gap;
                    var (minL, maxL) = GetWalkableHorizontalBounds(left, rtL, workArea);
                    var (minR, maxR) = GetWalkableHorizontalBounds(right, rtR, workArea);

                    // Compute closing speed BEFORE separating velocities.
                    double effVxL = rtL.VelocityX;
                    double effVxR = rtR.VelocityX;
                    if (dt > 1e-6 && hasPrev)
                    {
                        double stepVxL = (centerL - (aIsLeft ? prevA : prevB)) / dt;
                        double stepVxR = (centerR - (aIsLeft ? prevB : prevA)) / dt;
                        if (Math.Abs(stepVxL) > Math.Abs(effVxL)) effVxL = stepVxL;
                        if (Math.Abs(stepVxR) > Math.Abs(effVxR)) effVxR = stepVxR;
                    }
                    double closingSpeed = effVxL - effVxR;

                    // Weight separation so stationary/sleeping pets stay steadier than the one walking into them,
                    // while capping sudden deep-overlap push (e.g. flyer landing on top) to prevent single-frame teleports.
                    bool leftMoving = Math.Abs(effVxL) > 10.0;
                    bool rightMoving = Math.Abs(effVxR) > 10.0;
                    double weightL = leftMoving == rightMoving ? 0.5 : leftMoving ? 0.8 : 0.2;
                    double weightR = 1.0 - weightL;
                    double maxPushPerPet = Math.Max(9.0, 520.0 * dt);

                    double pushL = Math.Min(overlap * weightL, maxPushPerPet);
                    double pushR = Math.Min(overlap * weightR, maxPushPerPet);
                    double nextLeftX = Math.Clamp(left.PositionX - pushL, minL, maxL);
                    double nextRightX = Math.Clamp(right.PositionX + pushR, minR, maxR);
                    left.PositionX = nextLeftX;
                    right.PositionX = nextRightX;

                    // If one pet was pinned against a wall/ledge edge, push the remaining overlap onto the other.
                    double resolvedGap = (right.PositionX + sizeR / 2.0) - (left.PositionX + sizeL / 2.0);
                    if (resolvedGap < contactDist - 0.05)
                    {
                        double rem = Math.Min(contactDist - resolvedGap, maxPushPerPet);
                        if (left.PositionX <= minL + 0.5)
                        {
                            right.PositionX = Math.Clamp(right.PositionX + rem, minR, maxR);
                        }
                        else if (right.PositionX >= maxR - 0.5)
                        {
                            left.PositionX = Math.Clamp(left.PositionX - rem, minL, maxL);
                        }
                    }

                    if (iter == 0)
                    {
                        ApplyBumpReaction(left, rtL, right, rtR, closingSpeed);
                    }
                }
            }

            if (!anyOverlap) break;
        }
    }

    private void ApplyBumpReaction(
        PetEntity left, PetRuntimeState rtL,
        PetEntity right, PetRuntimeState rtR,
        double closingSpeed)
    {
        bool canBump = closingSpeed > 18.0 &&
                       rtL.CollisionCooldownSeconds <= 0.0 &&
                       rtR.CollisionCooldownSeconds <= 0.0;

        if (canBump)
        {
            bool hardBump = closingSpeed >= 130.0;
            double recoil = Math.Clamp(closingSpeed * 0.65, 55.0, 150.0);
            double bumpDuration = hardBump ? 0.44 : 0.34;
            double leftTurnSpeed = WalkSpeedPxPerSec * 0.9 * LifeStageProfile.For(left.Stage).Pace;
            double rightTurnSpeed = WalkSpeedPxPerSec * 0.9 * LifeStageProfile.For(right.Stage).Pace;

            bool leftWasStationary = Math.Abs(rtL.VelocityX) < 12.0;
            bool rightWasStationary = Math.Abs(rtR.VelocityX) < 12.0;

            void TriggerSide(PetEntity pet, PetRuntimeState rt, double pushDir, bool wasStationary, double turnSpeed)
            {
                double sideRecoil = wasStationary ? recoil * 0.55 : recoil * 0.95;
                rt.CollisionBumpRemainingSeconds = bumpDuration;
                rt.CollisionBumpVelocityX = pushDir * sideRecoil;
                rt.CollisionCooldownSeconds = 0.85;
                rt.VelocityX = pushDir * sideRecoil;
                rt.FacingRight = pushDir < 0; // Look toward the friend you just bumped into!
                rt.DynamicTiltDegrees = pushDir * (hardBump ? 15.0 : 10.0);
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = Math.Max(rt.QuirkRemainingSeconds, 0.55);

                if (rt.DestinationKind == PetDestinationKind.None && rt.AnimationState != PetAnimationState.Sleep)
                {
                    rt.TargetVelocityX = pushDir * turnSpeed;
                    rt.AiNextActionInSeconds = Math.Max(rt.AiNextActionInSeconds, 1.1);
                }

                if (pet.Species is not (PetSpecies.Pepe or PetSpecies.Hazen) &&
                    rt.ActionLockRemainingSeconds <= 0 && rt.AnimationState != PetAnimationState.Sleep)
                {
                    rt.AnimationState = hardBump ? PetAnimationState.Hurt : PetAnimationState.Idle;
                }
            }

            TriggerSide(left, rtL, -1.0, leftWasStationary, leftTurnSpeed);
            TriggerSide(right, rtR, 1.0, rightWasStationary, rightTurnSpeed);

            // Occasional playful bump reaction bubble (one pet only, never spams).
            if (rtL.SpeechText is null && rtR.SpeechText is null && _random.NextDouble() < (hardBump ? 0.65 : 0.40))
            {
                var speaker = _random.Next(2) == 0 ? left : right;
                var line = hardBump
                    ? (_random.Next(3) switch
                    {
                        0 => "Bộp! Va vào nhau rồi!",
                        1 => "Ui da! Chạy chậm thôi~",
                        _ => "Á! Đụng nhau mất rồi!"
                    })
                    : (_random.Next(3) switch
                    {
                        0 => "Ối! Đụng bạn rồi~",
                        1 => "Xin lỗi nha!",
                        _ => "Ui da, né xíu nè~"
                    });
                TriggerSpeech(speaker.Id, line, null, 1.8);
            }
        }
        else
        {
            // Gentle solid stop / turn away if still touching without high closing speed.
            if (rtL.VelocityX > 0) rtL.VelocityX = 0;
            if (rtR.VelocityX < 0) rtR.VelocityX = 0;
            if (rtL.DestinationKind == PetDestinationKind.None && rtL.TargetVelocityX > 0)
            {
                rtL.TargetVelocityX = -Math.Abs(rtL.TargetVelocityX);
                rtL.FacingRight = false;
            }
            if (rtR.DestinationKind == PetDestinationKind.None && rtR.TargetVelocityX < 0)
            {
                rtR.TargetVelocityX = Math.Abs(rtR.TargetVelocityX);
                rtR.FacingRight = true;
            }
        }
    }
}
