using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed class PepeHazenPairSession
{
    public Guid SceneId { get; init; } = Guid.NewGuid();
    public PepeHazenSceneId Kind { get; init; }
    public required PetEntity Pepe { get; init; }
    public required PetEntity Hazen { get; init; }
    public bool PepeIsLeft { get; init; }
    public bool IsApproaching { get; set; }
    public double ApproachElapsed { get; set; }
    public double ApproachDuration { get; set; }
    public double SceneElapsed { get; set; }
    public double SceneDuration { get; init; }
    public double StagePepeStartX { get; init; }
    public double StageHazenStartX { get; init; }
    public double StagePepeX { get; set; }
    public double StageHazenX { get; set; }
    public WindowPlatformRect? WindowSupport { get; set; }
    public int ClimbSide { get; init; }
    public bool C11HandGrasped { get; set; }
    public bool C11BothOnLedge { get; set; }
    public double LastBallX { get; set; }
    public double BallAngleDegrees { get; set; }
    public int LastSpeechBeat { get; set; } = -1;

    public bool Contains(PetEntity pet) => pet.Id == Pepe.Id || pet.Id == Hazen.Id;
    public PetEntity PartnerOf(PetEntity pet) => pet.Id == Pepe.Id ? Hazen : Pepe;
}

public sealed partial class DesktopWorldEngine
{
    private readonly List<PepeHazenPairSession> _pairScenes = [];
    private readonly List<InteractPropRenderState> _activeInteractProps = [];
    private readonly List<PairImpactEffectState> _activePairEffects = [];
    private readonly Dictionary<(Guid Low, Guid High), PepeHazenSceneId> _lastPairScene = [];
    private readonly Dictionary<(Guid Low, Guid High), bool> _preferPepeNext = [];

    public IReadOnlyList<PepeHazenPairSession> ActivePepeHazenScenes => _pairScenes;
    public IReadOnlyList<InteractPropRenderState> ActiveInteractProps => _activeInteractProps;
    public IReadOnlyList<PairImpactEffectState> ActivePairEffects => _activePairEffects;

    public PepeHazenPairSession? GetPairScene(Guid petId)
    {
        for (int i = 0; i < _pairScenes.Count; i++)
        {
            var s = _pairScenes[i];
            if (s.Pepe.Id == petId || s.Hazen.Id == petId)
            {
                return s;
            }
        }
        return null;
    }

    public bool IsInPairScene(Guid petId) => GetPairScene(petId) is not null;

    public static bool IsPepeHazenPair(PetEntity a, PetEntity b) =>
        (PepePoseResolver.UsesDetailedSheet(a) && HazenPoseResolver.UsesDetailedSheet(b)) ||
        (HazenPoseResolver.UsesDetailedSheet(a) && PepePoseResolver.UsesDetailedSheet(b));

    private static (Guid Low, Guid High) PairKey(Guid a, Guid b) =>
        a.CompareTo(b) < 0 ? (a, b) : (b, a);

    public static double GetSceneDuration(PepeHazenSceneId kind) => kind switch
    {
        PepeHazenSceneId.C01DoubleMissWave => 2.6,
        PepeHazenSceneId.C02LowHighFive => 3.1,
        PepeHazenSceneId.C03TryNotToLaugh => 4.0,
        PepeHazenSceneId.C04ReversePeekaboo => 3.4,
        PepeHazenSceneId.C05OffbeatJump => 4.0,
        PepeHazenSceneId.C06PokeAndRun => 4.6,
        PepeHazenSceneId.C07NutmegBall => 4.3,
        PepeHazenSceneId.C08ShareLastCookie => 4.6,
        PepeHazenSceneId.C09SitSuyTogether => 5.5,
        PepeHazenSceneId.C10HelpUpFromTrip => 3.8,
        PepeHazenSceneId.C11LedgePullUp => 4.4,
        PepeHazenSceneId.C12ContagiousYawn => 9.4,
        PepeHazenSceneId.BriefWave => 1.6,
        PepeHazenSceneId.C13FistBumpTooHard => 1.775,
        PepeHazenSceneId.C14SecretWhisper => 2.53,
        PepeHazenSceneId.C15DiscoDance => 2.79,
        PepeHazenSceneId.C16SurpriseFlower => 2.97,
        PepeHazenSceneId.C17BigSneeze => 2.37,
        PepeHazenSceneId.C18SillyPhoto => 2.63,
        PepeHazenSceneId.C19DesktopDuel => 6.62,
        _ => 2.6
    };

    public void InterruptPairScene(PetEntity pet, WorkAreaRect workArea, IReadOnlyList<WindowPlatformRect>? openWindows = null)
    {
        var session = GetPairScene(pet.Id);
        if (session is null)
        {
            return;
        }

        var partner = session.PartnerOf(pet);
        EndPairSession(session, completed: false, interruptedBy: pet, workArea, openWindows);
        _ = partner;
    }

    public bool TriggerPepeHazenScene(
        PetEntity pepe,
        PetEntity hazen,
        PepeHazenSceneId kind,
        WorkAreaRect workArea,
        WindowPlatformRect? window = null,
        int climbSide = -1)
    {
        ArgumentNullException.ThrowIfNull(pepe);
        ArgumentNullException.ThrowIfNull(hazen);

        if (kind == PepeHazenSceneId.None ||
            !PepePoseResolver.UsesDetailedSheet(pepe) ||
            !HazenPoseResolver.UsesDetailedSheet(hazen) ||
            !pepe.IsAlive || !hazen.IsAlive ||
            pepe.IsSick || hazen.IsSick ||
            pepe.IsInHouse || hazen.IsInHouse ||
            pepe.IsOnSleepBed || hazen.IsOnSleepBed ||
            IsInPairScene(pepe.Id) || IsInPairScene(hazen.Id))
        {
            return false;
        }

        var rtP = GetOrCreateRuntime(pepe);
        var rtH = GetOrCreateRuntime(hazen);
        if (rtP.IsDragging || rtH.IsDragging ||
            rtP.IsBathing || rtH.IsBathing ||
            rtP.OnRide || rtH.OnRide ||
            rtP.StackedOnPetId.HasValue || rtH.StackedOnPetId.HasValue)
        {
            return false;
        }

        if (kind == PepeHazenSceneId.C11LedgePullUp && !window.HasValue)
        {
            return false;
        }

        return StartPairSession(pepe, hazen, kind, _clock.UtcNow, workArea, window, climbSide, grantReward: false);
    }

    private void AdvancePepeHazenPairScenes(
        IReadOnlyList<PetEntity> pets,
        double dt,
        WorkAreaRect workArea,
        IReadOnlyList<WindowPlatformRect>? frames)
    {
        _activeInteractProps.Clear();
        _activePairEffects.Clear();
        if (_pairScenes.Count == 0)
        {
            return;
        }

        for (int i = _pairScenes.Count - 1; i >= 0; i--)
        {
            var s = _pairScenes[i];
            var rtP = GetOrCreateRuntime(s.Pepe);
            var rtH = GetOrCreateRuntime(s.Hazen);
            IReadOnlyList<WindowPlatformRect> ledges = s.Kind == PepeHazenSceneId.C11LedgePullUp && frames is { Count: > 0 }
                ? FreeLedges(frames, s.Pepe, pets, workArea)
                : [];

            bool missingPet = !pets.Contains(s.Pepe) || !pets.Contains(s.Hazen);
            bool invalidState = !s.Pepe.IsAlive || !s.Hazen.IsAlive ||
                s.Pepe.IsSick || s.Hazen.IsSick ||
                s.Pepe.IsInHouse || s.Hazen.IsInHouse ||
                s.Pepe.IsOnSleepBed || s.Hazen.IsOnSleepBed ||
                rtP.IsDragging || rtH.IsDragging ||
                rtP.IsBathing || rtH.IsBathing ||
                rtP.OnRide || rtH.OnRide ||
                rtP.StackedOnPetId.HasValue || rtH.StackedOnPetId.HasValue ||
                Laser.IsActive ||
                (s.Kind == PepeHazenSceneId.C07NutmegBall && Ball.IsActive) ||
                Ball.IsActive;

            if (missingPet || invalidState)
            {
                PetEntity? triggerPet = rtP.IsDragging || !s.Pepe.IsAlive || s.Pepe.IsSick || s.Pepe.IsInHouse || s.Pepe.IsOnSleepBed || rtP.IsBathing || rtP.OnRide
                    ? s.Pepe
                    : s.Hazen;
                EndPairSession(s, completed: false, interruptedBy: triggerPet, workArea, ledges);
                continue;
            }

            // FR-07: Track window support every tick for C11; move together or fall if support disappears.
            if (s.Kind == PepeHazenSceneId.C11LedgePullUp)
            {
                if (!TrackC11WindowSupport(s, ledges, frames, workArea))
                {
                    EndPairSession(s, completed: false, interruptedBy: null, workArea, ledges);
                    continue;
                }
            }

            if (s.IsApproaching)
            {
                s.ApproachElapsed += dt;
                double u = s.ApproachDuration > 0.001
                    ? Math.Clamp(s.ApproachElapsed / s.ApproachDuration, 0.0, 1.0)
                    : 1.0;

                double prevPX = s.Pepe.PositionX;
                double prevHX = s.Hazen.PositionX;
                s.Pepe.PositionX = s.StagePepeStartX + (s.StagePepeX - s.StagePepeStartX) * u;
                s.Hazen.PositionX = s.StageHazenStartX + (s.StageHazenX - s.StageHazenStartX) * u;

                double sizeP = GetPetSize(s.Pepe);
                double sizeH = GetPetSize(s.Hazen);
                s.Pepe.PositionY = Math.Max(workArea.Top, workArea.Bottom - sizeP);
                s.Hazen.PositionY = Math.Max(workArea.Top, workArea.Bottom - sizeH);

                UpdateApproachVisuals(s.Pepe, rtP, prevPX, dt, s.PepeIsLeft, isPepe: true);
                UpdateApproachVisuals(s.Hazen, rtH, prevHX, dt, !s.PepeIsLeft, isPepe: false);

                if (u >= 1.0)
                {
                    s.IsApproaching = false;
                    s.SceneElapsed = 0.0;
                    ResetPairPoseFields(rtP);
                    ResetPairPoseFields(rtH);
                    rtP.AnimationState = PetAnimationState.Idle;
                    rtH.AnimationState = PetAnimationState.Idle;
                    rtP.FacingRight = s.PepeIsLeft;
                    rtH.FacingRight = !s.PepeIsLeft;
                    ApplySceneChoreography(s, rtP, rtH, workArea, 0.0);
                }
                continue;
            }

            s.SceneElapsed += dt;
            if (s.SceneElapsed >= s.SceneDuration)
            {
                EndPairSession(s, completed: true, interruptedBy: null, workArea, ledges);
                continue;
            }

            ApplySceneChoreography(s, rtP, rtH, workArea, dt);
        }
    }

    private static void UpdateApproachVisuals(
        PetEntity pet,
        PetRuntimeState rt,
        double prevX,
        double dt,
        bool partnerDirectionRight,
        bool isPepe)
    {
        double dx = pet.PositionX - prevX;
        double speed = dt > 1e-6 ? Math.Abs(dx) / dt : 0.0;
        ResetPairPoseFields(rt);

        if (speed > 4.0)
        {
            rt.VelocityX = dx / Math.Max(1e-6, dt);
            rt.FacingRight = dx > 0;
            rt.AnimationState = PetAnimationState.Walk;
            if (isPepe)
            {
                rt.PepeWalkElapsed += dt;
                rt.PepeWalkPhase = (rt.PepeWalkPhase + Math.Max(dt * 6.5, Math.Abs(dx) / 24.0)) % 6.0;
            }
            else
            {
                rt.HazenWalkElapsed += dt;
                const double nominalPhasePerSec = 2.0 / HazenPoseResolver.WalkCycleSeconds;
                var scale = Math.Clamp(speed / WalkSpeedPxPerSec, 0.65, 2.0);
                rt.HazenWalkPhase = (rt.HazenWalkPhase + dt * nominalPhasePerSec * scale) % 2.0;
            }
        }
        else
        {
            rt.VelocityX = 0;
            rt.FacingRight = partnerDirectionRight;
            rt.AnimationState = PetAnimationState.Idle;
        }
        rt.VelocityY = 0;
        rt.HopOffsetY = 0;
    }

    private bool TrackC11WindowSupport(
        PepeHazenPairSession s,
        IReadOnlyList<WindowPlatformRect> ledges,
        IReadOnlyList<WindowPlatformRect>? frames,
        WorkAreaRect workArea)
    {
        if (s.WindowSupport is not { } oldWin)
        {
            return false;
        }

        WindowPlatformRect? matched = null;
        foreach (var w in ledges)
        {
            if (SameFrame(w, oldWin))
            {
                matched = w;
                break;
            }
        }

        if (!matched.HasValue)
        {
            return false;
        }

        var nextWin = matched.Value;
        double sizeP = GetPetSize(s.Pepe);
        double sizeH = GetPetSize(s.Hazen);

        if (nextWin.Width < sizeP + sizeH + 20.0)
        {
            return false;
        }

        if (!s.C11BothOnLedge && frames is not null &&
            !SideClear(frames, nextWin, s.ClimbSide, nextWin.Top + sizeH, sizeH, workArea))
        {
            return false;
        }

        double dx = TranslationX(oldWin, nextWin);
        double dy = nextWin.Top - oldWin.Top;
        double seconds = Math.Clamp((nextWin.SampleMs - oldWin.SampleMs) / 1000.0, 0.032, 0.15);
        double moveDist = Math.Sqrt(dx * dx + dy * dy);
        if (oldWin.Id != 0 && moveDist > Math.Max(sizeP * 0.9, seconds * 2100))
        {
            return false;
        }

        s.Pepe.PositionX = Math.Clamp(s.Pepe.PositionX + dx, nextWin.Left + 8.0, nextWin.Right - sizeP - 8.0);
        s.Pepe.PositionY = Math.Clamp(s.Pepe.PositionY + dy, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - sizeP));
        s.Hazen.PositionX = Math.Clamp(s.Hazen.PositionX + dx, workArea.Left, Math.Max(workArea.Left, workArea.Right - sizeH));
        s.Hazen.PositionY = Math.Clamp(s.Hazen.PositionY + dy, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - sizeH));
        s.StagePepeX = Math.Clamp(s.StagePepeX + dx, nextWin.Left + 8.0, nextWin.Right - sizeP - 8.0);
        s.StageHazenX = Math.Clamp(s.StageHazenX + dx, workArea.Left, Math.Max(workArea.Left, workArea.Right - sizeH));
        s.WindowSupport = nextWin;
        return true;
    }

    private void EndPairSession(
        PepeHazenPairSession session,
        bool completed,
        PetEntity? interruptedBy,
        WorkAreaRect workArea,
        IReadOnlyList<WindowPlatformRect>? openWindows)
    {
        _pairScenes.Remove(session);
        _activeInteractProps.RemoveAll(p => p.SceneId == session.SceneId);
        _activePairEffects.RemoveAll(e => e.SceneId == session.SceneId);

        var rtP = GetOrCreateRuntime(session.Pepe);
        var rtH = GetOrCreateRuntime(session.Hazen);

        ClearPairRuntimeState(rtP);
        ClearPairRuntimeState(rtH);

        // FR-05 & FR-06: Clear scene speech & props immediately on interrupt/end.
        ClearSpeechAndEmotion(rtP);
        ClearSpeechAndEmotion(rtH);

        void ReleasePet(PetEntity pet, PetEntity partner, PetRuntimeState rt, bool wasC11Hazen)
        {
            var size = GetPetSize(pet);
            var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
            rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
            rt.ActionLockRemainingSeconds = 0;

            if (rt.IsDragging || rt.IsBathing || rt.OnRide || pet.IsInHouse || pet.IsOnSleepBed || !pet.IsAlive || pet.IsSick)
            {
                return;
            }

            if (session.Kind == PepeHazenSceneId.C11LedgePullUp && session.WindowSupport is { } win)
            {
                WindowPlatformRect? fresh = null;
                if (openWindows is not null)
                {
                    foreach (var w in openWindows)
                    {
                        if (SameFrame(w, win)) { fresh = w; break; }
                    }
                }

                if (wasC11Hazen && !session.C11BothOnLedge)
                {
                    // FR-07: If Hazen was still climbing/holding before reaching the top, re-latch if clear or fall.
                    if (fresh.HasValue && openWindows is not null &&
                        SideClear(openWindows, fresh.Value, session.ClimbSide, pet.PositionY, size, workArea) &&
                        (session.SceneElapsed < 1.1 || pet.PositionY <= fresh.Value.Top + size * 0.5))
                    {
                        GrabEdge(pet, rt, fresh.Value, session.ClimbSide, workArea);
                    }
                    else
                    {
                        rt.IsPerchedOnWindow = false;
                        rt.IsFalling = true;
                        rt.FallStartY = pet.PositionY;
                        rt.AnimationState = PetAnimationState.Dragged;
                    }
                    return;
                }

                if (fresh.HasValue)
                {
                    var minX = fresh.Value.Left + 8.0;
                    var maxX = fresh.Value.Right - size - 8.0;
                    if (pet.PositionX >= minX - 18.0 && pet.PositionX <= maxX + 18.0 && fresh.Value.Width >= size + 16.0)
                    {
                        pet.PositionX = Math.Clamp(pet.PositionX, minX, maxX);
                        PerchPetOnWindow(pet, rt, fresh.Value, workArea);
                        return;
                    }
                }

                rt.IsPerchedOnWindow = false;
                rt.IsFalling = pet.PositionY < floorY - 1.0;
                rt.FallStartY = pet.PositionY;
                rt.AnimationState = rt.IsFalling ? PetAnimationState.Dragged : PetAnimationState.Idle;
                return;
            }

            if (pet.PositionY < floorY - 1.5)
            {
                rt.IsFalling = true;
                rt.FallStartY = pet.PositionY;
                rt.AnimationState = PetAnimationState.Idle;
                return;
            }

            pet.PositionY = floorY;
            rt.AnimationState = PetAnimationState.Idle;
            if (!completed && interruptedBy is not null && interruptedBy.Id != pet.Id)
            {
                // FR-06: Remaining partner glances toward interrupted friend for up to 0.4s before resuming.
                rt.FacingRight = partner.PositionX >= pet.PositionX;
                rt.PairGlanceAfterInterruptSeconds = 0.4;
                rt.AiNextActionInSeconds = 0.4;
            }
            else
            {
                rt.AiNextActionInSeconds = 0.6 + _random.NextDouble() * 0.8;
            }
        }

        ReleasePet(session.Pepe, session.Hazen, rtP, wasC11Hazen: false);
        ReleasePet(session.Hazen, session.Pepe, rtH, wasC11Hazen: true);
    }

    private static void ClearPairRuntimeState(PetRuntimeState rt)
    {
        rt.PairSceneId = null;
        rt.PairSceneKind = PepeHazenSceneId.None;
        ResetPairPoseFields(rt);
    }

    private static void ResetPairPoseFields(PetRuntimeState rt)
    {
        rt.PairInteractSprite = null;
        rt.PairFlipHorizontal = null;
        rt.PairOffsetXRatio = 0.0;
        rt.PairOffsetYRatio = 0.0;
        rt.PairTiltDegrees = 0.0;
        rt.PairScaleX = 1.0;
        rt.PairScaleY = 1.0;
        rt.PairHideShadow = false;
        rt.PairUseOverhangClip = false;
        rt.PairWindowTop = null;
        rt.PairPepePoseOverride = null;
        rt.PairHazenPoseOverride = null;
    }

    private static void ClearSpeechAndEmotion(PetRuntimeState rt)
    {
        rt.SpeechText = null;
        rt.SpeechRemainingSeconds = 0.0;
        rt.EmotionIcon = null;
        rt.EmotionRemainingSeconds = 0.0;
    }

    private int TryStartPepeHazenSpecialScenes(
        IReadOnlyList<PetEntity> pets,
        DateTimeOffset now,
        WorkAreaRect workArea,
        IReadOnlyList<WindowPlatformRect>? frames,
        IReadOnlyList<WindowPlatformRect> ledges)
    {
        int started = 0;

        for (int i = 0; i < pets.Count; i++)
        {
            var hazen = pets[i];
            if (!HazenPoseResolver.UsesDetailedSheet(hazen) || hazen.IsSick || hazen.IsInHouse || IsInPairScene(hazen.Id))
            {
                continue;
            }
            if (hazen.Stage is GrowthStage.Newborn or GrowthStage.Senior)
            {
                continue;
            }

            var rtH = GetOrCreateRuntime(hazen);
            if (rtH.IsDragging || rtH.IsBathing || rtH.OnRide || hazen.IsOnSleepBed || rtH.StackedOnPetId.HasValue)
            {
                continue;
            }

            var sizeH = GetPetSize(hazen);

            // Priority 1: C11 — Hazen climbing near top corner of a window where Pepe is perched.
            if (rtH.IsClimbingEdge && rtH.DestinationWindow is { } climbWin && rtH.HazenMantleProgress <= 0.001 &&
                hazen.PositionY <= climbWin.Top + sizeH * 0.50 && hazen.PositionY >= climbWin.Top - sizeH * 0.25)
            {
                var side = rtH.ClimbSide;
                foreach (var pepe in pets)
                {
                    if (!PepePoseResolver.UsesDetailedSheet(pepe) || pepe.IsSick || pepe.IsInHouse || IsInPairScene(pepe.Id))
                    {
                        continue;
                    }
                    if (pepe.Stage is GrowthStage.Newborn or GrowthStage.Senior)
                    {
                        continue;
                    }

                    var rtP = GetOrCreateRuntime(pepe);
                    if (!rtP.IsPerchedOnWindow || rtP.Support is not { } support || !SameFrame(support, climbWin) ||
                        rtP.IsDragging || rtP.ActionLockRemainingSeconds > 0 || rtP.DestinationWindow.HasValue)
                    {
                        continue;
                    }

                    var sizeP = GetPetSize(pepe);
                    if (support.Width < sizeP + sizeH + 24.0)
                    {
                        continue;
                    }

                    bool withinReach = side < 0
                        ? pepe.PositionX <= support.Left + sizeP * 1.6
                        : pepe.PositionX >= support.Right - sizeP * 2.6;
                    if (!withinReach)
                    {
                        continue;
                    }

                    if (frames is not null && !SideClear(frames, support, side, climbWin.Top + sizeH, sizeH, workArea))
                    {
                        continue;
                    }

                    var key = PairKey(pepe.Id, hazen.Id);
                    if (_pairCooldowns.TryGetValue(key, out var last) &&
                        (now - last).TotalSeconds < PairInteractionCooldownSeconds)
                    {
                        continue;
                    }

                    if (StartPairSession(pepe, hazen, PepeHazenSceneId.C11LedgePullUp, now, workArea, support, side, grantReward: true))
                    {
                        started++;
                        break;
                    }
                }
                continue;
            }

            // Priority 2: C10 — Hazen flat on floor in FallRecover or Trip post-impact while Pepe is nearby.
            bool hazenFlatOnFloor = !rtH.IsPerchedOnWindow && !rtH.IsFalling && !rtH.IsThrown && !rtH.IsWallSplatted &&
                ((rtH.HazenAction == HazenActivity.FallRecover && rtH.HazenActionElapsed <= 0.65) ||
                 (rtH.HazenAction == HazenActivity.Trip &&
                  rtH.HazenActionDuration > 0.1 &&
                  rtH.HazenActionElapsed / rtH.HazenActionDuration is >= 0.25 and <= 0.50));

            if (hazenFlatOnFloor)
            {
                var floorYH = Math.Max(workArea.Top, workArea.Bottom - sizeH);
                if (hazen.PositionY < floorYH - 8.0) continue;
                var hazenCx = hazen.PositionX + sizeH / 2.0;

                foreach (var pepe in pets)
                {
                    if (pepe.Id == hazen.Id || !PepePoseResolver.UsesDetailedSheet(pepe)) continue;
                    if (!IsEligibleFloorPartner(pepe, out var rtP, workArea)) continue;
                    if (pepe.Stage is GrowthStage.Newborn or GrowthStage.Senior) continue;
                    if (rtP.PepeAction is not (PepeActivity.None or PepeActivity.Braking)) continue;

                    var sizeP = GetPetSize(pepe);
                    var pepeCx = pepe.PositionX + sizeP / 2.0;
                    if (Math.Abs(pepeCx - hazenCx) > 120.0) continue;

                    var key = PairKey(pepe.Id, hazen.Id);
                    if (_pairCooldowns.TryGetValue(key, out var last) &&
                        (now - last).TotalSeconds < PairInteractionCooldownSeconds)
                    {
                        continue;
                    }

                    if (StartPairSession(pepe, hazen, PepeHazenSceneId.C10HelpUpFromTrip, now, workArea, null, 0, grantReward: true))
                    {
                        started++;
                        break;
                    }
                }
            }
        }

        _ = ledges;
        return started;
    }

    private bool IsEligibleFloorPartner(PetEntity pet, out PetRuntimeState rt, WorkAreaRect workArea)
    {
        rt = GetOrCreateRuntime(pet);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick || pet.IsInHouse || pet.IsOnSleepBed)
        {
            return false;
        }
        if (IsInPairScene(pet.Id) || rt.IsPerchedOnWindow || rt.DestinationWindow.HasValue ||
            rt.IsDragging || rt.IsFalling || rt.IsThrown || rt.IsWallSplatted || rt.IsFloorSkidding ||
            rt.IsBathing || rt.OnRide || rt.StackedOnPetId.HasValue || rt.IsClimbingEdge || rt.IsJumpClimbing ||
            rt.DestinationKind != PetDestinationKind.None)
        {
            return false;
        }

        var size = GetPetSize(pet);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        return pet.PositionY >= floorY - 12.0;
    }

    private bool CanJoinPepeHazenFloorMeeting(PetEntity pet, PetRuntimeState rt, WorkAreaRect workArea, bool allowPepeSad)
    {
        if (!IsEligibleFloorPartner(pet, out _, workArea))
        {
            return false;
        }

        if (pet.Species == PetSpecies.Pepe)
        {
            if (rt.PepeAction is PepeActivity.None or PepeActivity.Braking)
            {
                return rt.ActionLockRemainingSeconds <= 0 || rt.PepeAction == PepeActivity.Braking;
            }
            if (allowPepeSad && rt.PepeAction is PepeActivity.MirrorSuy or PepeActivity.CryMood or PepeActivity.SulkMood or PepeActivity.SitRest)
            {
                return true;
            }
            return false;
        }

        if (pet.Species == PetSpecies.Hazen)
        {
            if (rt.HazenAction is HazenActivity.None or HazenActivity.Braking)
            {
                return rt.ActionLockRemainingSeconds <= 0 || rt.HazenAction == HazenActivity.Braking;
            }
            return false;
        }

        return false;
    }

    private bool TryStartPepeHazenFloorScene(PetEntity a, PetEntity b, DateTimeOffset now, WorkAreaRect workArea)
    {
        var pepe = a.Species == PetSpecies.Pepe ? a : b;
        var hazen = a.Species == PetSpecies.Hazen ? a : b;
        var rtP = GetOrCreateRuntime(pepe);
        var rtH = GetOrCreateRuntime(hazen);

        if (!CanJoinPepeHazenFloorMeeting(pepe, rtP, workArea, allowPepeSad: true) ||
            !CanJoinPepeHazenFloorMeeting(hazen, rtH, workArea, allowPepeSad: false))
        {
            return false;
        }

        double sizeP = GetPetSize(pepe);
        double sizeH = GetPetSize(hazen);
        if (workArea.Width < sizeP + sizeH)
        {
            // BR-02: Not enough room on floor to begin -> do not start or reward.
            return false;
        }

        bool pepeIsLeft = (pepe.PositionX + sizeP / 2.0) <= (hazen.PositionX + sizeH / 2.0);
        bool familiar = pepe.FriendId == hazen.Id && hazen.FriendId == pepe.Id && pepe.Meetings >= 1 && hazen.Meetings >= 1;
        var scene = SelectFloorScene(pepe, rtP, hazen, rtH, pepeIsLeft, familiar, workArea);
        return StartPairSession(pepe, hazen, scene, now, workArea, null, 0, grantReward: true);
    }

    private PepeHazenSceneId SelectFloorScene(
        PetEntity pepe,
        PetRuntimeState rtP,
        PetEntity hazen,
        PetRuntimeState rtH,
        bool pepeIsLeft,
        bool familiar,
        WorkAreaRect workArea)
    {
        var key = PairKey(pepe.Id, hazen.Id);
        _lastPairScene.TryGetValue(key, out var lastScene);

        double sizeP = GetPetSize(pepe);
        double sizeH = GetPetSize(hazen);
        double maxSize = Math.Max(sizeP, sizeH);
        double floorY = Math.Max(workArea.Top, workArea.Bottom - maxSize);

        // Priority 3 (after C11 & C10): C09 when Pepe is already sad (never manufacture sadness).
        bool pepeSad = rtP.PepeAction is PepeActivity.MirrorSuy or PepeActivity.CryMood or PepeActivity.SulkMood or PepeActivity.SitRest ||
                       rtP.ActiveQuirkEffect == "tears" ||
                       pepe.Happiness < 55.0;
        if (pepeSad && lastScene != PepeHazenSceneId.C09SitSuyTogether && workArea.Width >= sizeP + sizeH + 8.0)
        {
            return PepeHazenSceneId.C09SitSuyTogether;
        }

        // First meeting between this Pepe and Hazen -> C01.
        if (!familiar)
        {
            return workArea.Width >= sizeP + sizeH + 8.0
                ? PepeHazenSceneId.C01DoubleMissWave
                : PepeHazenSceneId.BriefWave;
        }

        bool gentleOnly = pepe.Stage is GrowthStage.Newborn or GrowthStage.Senior ||
                          hazen.Stage is GrowthStage.Newborn or GrowthStage.Senior;
        bool sleepy = Sky.Night ||
                      Temperament.Of(pepe.Id) == "Thích ngủ" ||
                      Temperament.Of(hazen.Id) == "Thích ngủ" ||
                      rtP.AnimationState == PetAnimationState.Sleep ||
                      rtH.AnimationState == PetAnimationState.Sleep;

        if (sleepy && lastScene != PepeHazenSceneId.C12ContagiousYawn)
        {
            return PepeHazenSceneId.C12ContagiousYawn;
        }

        var eligible = new List<PepeHazenSceneId>();
        void AddIfFits(PepeHazenSceneId candidate)
        {
            if (DoesFloorSceneFit(candidate, pepe, hazen, pepeIsLeft, sizeP, sizeH, floorY, workArea))
            {
                eligible.Add(candidate);
            }
        }

        if (gentleOnly)
        {
            AddIfFits(PepeHazenSceneId.C03TryNotToLaugh);
            AddIfFits(PepeHazenSceneId.C08ShareLastCookie);
            AddIfFits(PepeHazenSceneId.C01DoubleMissWave);
            if (pepeSad) AddIfFits(PepeHazenSceneId.C09SitSuyTogether);
            AddIfFits(PepeHazenSceneId.C12ContagiousYawn);
        }
        else
        {
            AddIfFits(PepeHazenSceneId.C02LowHighFive);
            AddIfFits(PepeHazenSceneId.C03TryNotToLaugh);
            AddIfFits(PepeHazenSceneId.C04ReversePeekaboo);
            AddIfFits(PepeHazenSceneId.C05OffbeatJump);
            AddIfFits(PepeHazenSceneId.C06PokeAndRun);
            AddIfFits(PepeHazenSceneId.C07NutmegBall);
            AddIfFits(PepeHazenSceneId.C08ShareLastCookie);
            AddIfFits(PepeHazenSceneId.C13FistBumpTooHard);
            AddIfFits(PepeHazenSceneId.C14SecretWhisper);
            AddIfFits(PepeHazenSceneId.C15DiscoDance);
            AddIfFits(PepeHazenSceneId.C16SurpriseFlower);
            AddIfFits(PepeHazenSceneId.C17BigSneeze);
            AddIfFits(PepeHazenSceneId.C18SillyPhoto);
            AddIfFits(PepeHazenSceneId.C19DesktopDuel);
            if (pepeSad) AddIfFits(PepeHazenSceneId.C09SitSuyTogether);
            if (sleepy) AddIfFits(PepeHazenSceneId.C12ContagiousYawn);
        }

        if (eligible.Count == 0)
        {
            return PepeHazenSceneId.BriefWave;
        }

        var filtered = eligible.Count > 1
            ? eligible.Where(c => c != lastScene).ToList()
            : eligible;

        // FR-04: Prioritize temperament of alternating partner.
        _preferPepeNext.TryGetValue(key, out bool preferPepe);
        _preferPepeNext[key] = !preferPepe;
        string activeTrait = Temperament.Of(preferPepe ? pepe.Id : hazen.Id);
        PepeHazenSceneId[] preferredOrder = activeTrait switch
        {
            "Tinh nghịch" => [PepeHazenSceneId.C04ReversePeekaboo, PepeHazenSceneId.C06PokeAndRun, PepeHazenSceneId.C18SillyPhoto, PepeHazenSceneId.C19DesktopDuel],
            "Tò mò" => [PepeHazenSceneId.C07NutmegBall, PepeHazenSceneId.C14SecretWhisper, PepeHazenSceneId.C17BigSneeze],
            "Thân thiện" => [PepeHazenSceneId.C02LowHighFive, PepeHazenSceneId.C08ShareLastCookie, PepeHazenSceneId.C13FistBumpTooHard, PepeHazenSceneId.C15DiscoDance, PepeHazenSceneId.C16SurpriseFlower],
            "Thích ngủ" => [PepeHazenSceneId.C12ContagiousYawn],
            "Nhút nhát" => [PepeHazenSceneId.C01DoubleMissWave, PepeHazenSceneId.C03TryNotToLaugh, PepeHazenSceneId.C14SecretWhisper, PepeHazenSceneId.C16SurpriseFlower],
            _ => []
        };

        var traitMatches = filtered.Where(preferredOrder.Contains).ToList();
        if (traitMatches.Count > 0)
        {
            return traitMatches[_random.Next(traitMatches.Count)];
        }

        return filtered[_random.Next(filtered.Count)];
    }

    private bool DoesFloorSceneFit(
        PepeHazenSceneId kind,
        PetEntity pepe,
        PetEntity hazen,
        bool pepeIsLeft,
        double sizeP,
        double sizeH,
        double floorY,
        WorkAreaRect area)
    {
        double maxSize = Math.Max(sizeP, sizeH);
        switch (kind)
        {
            case PepeHazenSceneId.C01DoubleMissWave:
            case PepeHazenSceneId.C03TryNotToLaugh:
            case PepeHazenSceneId.C09SitSuyTogether:
            case PepeHazenSceneId.C12ContagiousYawn:
                return area.Width >= sizeP + sizeH + 8.0;

            case PepeHazenSceneId.C02LowHighFive:
            case PepeHazenSceneId.C08ShareLastCookie:
                return area.Width >= sizeP + sizeH + 16.0;

            case PepeHazenSceneId.C04ReversePeekaboo:
                return area.Width >= sizeP + sizeH + 36.0;

            case PepeHazenSceneId.C05OffbeatJump:
                return area.Width >= sizeP + sizeH + 16.0 && (floorY - area.Top) >= maxSize * 0.55;

            case PepeHazenSceneId.C06PokeAndRun:
            {
                // Needs >= 3 * maxSize clear path behind Hazen.
                double requiredRunway = 3.0 * maxSize;
                if (area.Width < sizeP + sizeH + requiredRunway) return false;
                var (_, stageH) = ComputeFloorStagePositions(kind, pepe, hazen, pepeIsLeft, sizeP, sizeH, area);
                double behindHazen = pepeIsLeft
                    ? area.Right - (stageH + sizeH)
                    : stageH - area.Left;
                return behindHazen >= requiredRunway - 2.0;
            }

            case PepeHazenSceneId.C07NutmegBall:
                return !Ball.IsActive && area.Width >= sizeP + sizeH + 64.0;

            case PepeHazenSceneId.C13FistBumpTooHard:
            case PepeHazenSceneId.C14SecretWhisper:
            case PepeHazenSceneId.C16SurpriseFlower:
                return area.Width >= sizeP + sizeH + 16.0;

            case PepeHazenSceneId.C15DiscoDance:
            case PepeHazenSceneId.C17BigSneeze:
            case PepeHazenSceneId.C18SillyPhoto:
                return area.Width >= sizeP + sizeH + 30.0;

            case PepeHazenSceneId.C19DesktopDuel:
                return area.Width >= sizeP + sizeH + 90.0 && (floorY - area.Top) >= maxSize * 0.45;

            default:
                return area.Width >= sizeP + sizeH;
        }
    }

    private static (double StagePepeX, double StageHazenX) ComputeFloorStagePositions(
        PepeHazenSceneId kind,
        PetEntity pepe,
        PetEntity hazen,
        bool pepeIsLeft,
        double sizeP,
        double sizeH,
        WorkAreaRect area)
    {
        double kAvg = (sizeP + sizeH) / 512.0;
        double centerGap = kind switch
        {
            PepeHazenSceneId.C02LowHighFive => 90.1,
            PepeHazenSceneId.C06PokeAndRun => 96.0,
            PepeHazenSceneId.C07NutmegBall => 132.0,
            PepeHazenSceneId.C08ShareLastCookie => 104.0,
            PepeHazenSceneId.C09SitSuyTogether => 100.0,
            PepeHazenSceneId.C10HelpUpFromTrip => 102.0,
            PepeHazenSceneId.C12ContagiousYawn => 100.0,
            PepeHazenSceneId.C13FistBumpTooHard => 181.0 * kAvg,
            PepeHazenSceneId.C14SecretWhisper => 187.0 * kAvg,
            PepeHazenSceneId.C15DiscoDance => 222.0 * kAvg,
            PepeHazenSceneId.C16SurpriseFlower => 187.0 * kAvg,
            PepeHazenSceneId.C17BigSneeze => 192.0 * kAvg,
            PepeHazenSceneId.C18SillyPhoto => 233.0 * kAvg,
            PepeHazenSceneId.C19DesktopDuel => 205.0 * kAvg,
            _ => 112.0
        };

        double envelopeGap = kind switch
        {
            PepeHazenSceneId.C13FistBumpTooHard => 202.0 * kAvg,
            PepeHazenSceneId.C15DiscoDance => 235.0 * kAvg,
            PepeHazenSceneId.C17BigSneeze => 232.0 * kAvg,
            PepeHazenSceneId.C18SillyPhoto => 240.0 * kAvg,
            PepeHazenSceneId.C19DesktopDuel => 295.0 * kAvg,
            _ => centerGap
        };

        double pepeCx = pepe.PositionX + sizeP / 2.0;
        double hazenCx = hazen.PositionX + sizeH / 2.0;
        double midX = (pepeCx + hazenCx) / 2.0;

        double leftHalf = (pepeIsLeft ? sizeP : sizeH) / 2.0;
        double rightHalf = (pepeIsLeft ? sizeH : sizeP) / 2.0;
        double minMid = area.Left + leftHalf + envelopeGap / 2.0;
        double maxMid = area.Right - rightHalf - envelopeGap / 2.0;

        if (kind == PepeHazenSceneId.C07NutmegBall)
        {
            // Keep >= 72px behind Hazen so the ball has room to roll through Hazen's legs.
            if (pepeIsLeft) maxMid = Math.Min(maxMid, area.Right - sizeH / 2.0 - 72.0 - centerGap / 2.0);
            else minMid = Math.Max(minMid, area.Left + sizeH / 2.0 + 72.0 + centerGap / 2.0);
        }
        else if (kind == PepeHazenSceneId.C04ReversePeekaboo)
        {
            // Keep >= 24px behind Pepe for startled step-back.
            if (pepeIsLeft) minMid = Math.Max(minMid, area.Left + sizeP / 2.0 + 24.0 + centerGap / 2.0);
            else maxMid = Math.Min(maxMid, area.Right - sizeP / 2.0 - 24.0 - centerGap / 2.0);
        }
        else if (kind == PepeHazenSceneId.C06PokeAndRun)
        {
            double runway = 3.0 * Math.Max(sizeP, sizeH);
            if (pepeIsLeft) maxMid = Math.Min(maxMid, area.Right - sizeH / 2.0 - runway - centerGap / 2.0);
            else minMid = Math.Max(minMid, area.Left + sizeH / 2.0 + runway + centerGap / 2.0);
        }

        if (minMid <= maxMid)
        {
            midX = Math.Clamp(midX, minMid, maxMid);
        }
        else
        {
            midX = Math.Clamp(midX, area.Left + leftHalf + centerGap / 2.0, area.Right - rightHalf - centerGap / 2.0);
        }

        double targetPepeCx = pepeIsLeft ? midX - centerGap / 2.0 : midX + centerGap / 2.0;
        double targetHazenCx = pepeIsLeft ? midX + centerGap / 2.0 : midX - centerGap / 2.0;

        double stagePepeX = Math.Clamp(targetPepeCx - sizeP / 2.0, area.Left, Math.Max(area.Left, area.Right - sizeP));
        double stageHazenX = Math.Clamp(targetHazenCx - sizeH / 2.0, area.Left, Math.Max(area.Left, area.Right - sizeH));
        return (stagePepeX, stageHazenX);
    }

    private bool StartPairSession(
        PetEntity pepe,
        PetEntity hazen,
        PepeHazenSceneId kind,
        DateTimeOffset now,
        WorkAreaRect workArea,
        WindowPlatformRect? window,
        int climbSide,
        bool grantReward)
    {
        var rtP = GetOrCreateRuntime(pepe);
        var rtH = GetOrCreateRuntime(hazen);
        double sizeP = GetPetSize(pepe);
        double sizeH = GetPetSize(hazen);

        bool pepeIsLeft;
        double stagePepeX;
        double stageHazenX;
        double approachDuration;

        if (kind == PepeHazenSceneId.C11LedgePullUp && window is { } w)
        {
            pepeIsLeft = climbSide > 0;
            stagePepeX = climbSide < 0 ? w.Left + 8.0 : w.Right - sizeP - 8.0;
            stageHazenX = climbSide < 0
                ? Math.Max(workArea.Left, w.Left - sizeH * 0.62)
                : Math.Min(Math.Max(workArea.Left, workArea.Right - sizeH), w.Right - sizeH * 0.38);

            // Snap Pepe to the ledge corner (only a few px if already within reach) and position Hazen on the corner.
            pepe.PositionX = Math.Clamp(stagePepeX, w.Left + 8.0, w.Right - sizeP - 8.0);
            pepe.PositionY = GetWindowPerchY(pepe, w.Top, workArea, Math.Max(workArea.Top, workArea.Bottom - sizeP));
            hazen.PositionX = stageHazenX;
            hazen.PositionY = Math.Clamp(w.Top - sizeH * 0.14, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - sizeH));
            approachDuration = 0.0;
        }
        else if (kind == PepeHazenSceneId.C10HelpUpFromTrip)
        {
            pepeIsLeft = (pepe.PositionX + sizeP / 2.0) <= (hazen.PositionX + sizeH / 2.0);
            stageHazenX = hazen.PositionX;
            double dir = pepeIsLeft ? 1.0 : -1.0;
            stagePepeX = Math.Clamp(stageHazenX + (sizeH - sizeP) / 2.0 - dir * 102.0, workArea.Left, Math.Max(workArea.Left, workArea.Right - sizeP));
            approachDuration = 0.0;
        }
        else
        {
            pepeIsLeft = (pepe.PositionX + sizeP / 2.0) <= (hazen.PositionX + sizeH / 2.0);
            (stagePepeX, stageHazenX) = ComputeFloorStagePositions(kind, pepe, hazen, pepeIsLeft, sizeP, sizeH, workArea);
            double maxMove = Math.Max(Math.Abs(stagePepeX - pepe.PositionX), Math.Abs(stageHazenX - hazen.PositionX));
            approachDuration = maxMove <= 3.0 ? 0.0 : Math.Clamp(maxMove / 150.0, 0.15, 0.6);
        }

        // Clean any active single-pet destinations/activities before entering pair scene.
        ClearDestination(rtP);
        ClearDestination(rtH);
        ClearDodgeJump(rtP);
        ClearDodgeJump(rtH);
        ClearCollisionBump(rtP);
        ClearCollisionBump(rtH);
        ClearPepeActivity(rtP);
        ClearHazenActivity(rtH);
        ClearSpeechAndEmotion(rtP);
        ClearSpeechAndEmotion(rtH);
        rtP.IsPerchedOnWindow = false;
        rtH.IsPerchedOnWindow = false;
        rtP.IsFalling = false;
        rtH.IsFalling = false;
        rtP.ActionLockRemainingSeconds = 0;
        rtH.ActionLockRemainingSeconds = 0;
        rtP.ActiveQuirkEffect = null;
        rtP.QuirkRemainingSeconds = 0;
        rtH.ActiveQuirkEffect = null;
        rtH.QuirkRemainingSeconds = 0;
        rtP.VelocityX = rtP.VelocityY = rtP.TargetVelocityX = rtP.TargetVelocityY = rtP.HopOffsetY = 0;
        rtH.VelocityX = rtH.VelocityY = rtH.TargetVelocityX = rtH.TargetVelocityY = rtH.HopOffsetY = 0;

        if (grantReward)
        {
            var key = PairKey(pepe.Id, hazen.Id);
            _pairCooldowns[key] = now;
            _lastPairScene[key] = kind;
            pepe.Meetings = pepe.FriendId == hazen.Id ? pepe.Meetings + 1 : 1;
            pepe.FriendId = hazen.Id;
            hazen.Meetings = hazen.FriendId == pepe.Id ? hazen.Meetings + 1 : 1;
            hazen.FriendId = pepe.Id;
            pepe.Happiness = Math.Clamp(pepe.Happiness + 3.0, 0.0, 100.0);
            hazen.Happiness = Math.Clamp(hazen.Happiness + 3.0, 0.0, 100.0);
        }

        var session = new PepeHazenPairSession
        {
            Kind = kind,
            Pepe = pepe,
            Hazen = hazen,
            PepeIsLeft = pepeIsLeft,
            IsApproaching = approachDuration > 0.001,
            ApproachElapsed = 0.0,
            ApproachDuration = approachDuration,
            SceneElapsed = 0.0,
            SceneDuration = GetSceneDuration(kind),
            StagePepeStartX = pepe.PositionX,
            StageHazenStartX = hazen.PositionX,
            StagePepeX = stagePepeX,
            StageHazenX = stageHazenX,
            WindowSupport = window,
            ClimbSide = climbSide
        };

        rtP.PairSceneId = session.SceneId;
        rtP.PairSceneKind = kind;
        rtH.PairSceneId = session.SceneId;
        rtH.PairSceneKind = kind;
        rtP.FacingRight = pepeIsLeft;
        rtH.FacingRight = !pepeIsLeft;

        _pairScenes.Add(session);
        if (!session.IsApproaching)
        {
            ApplySceneChoreography(session, rtP, rtH, workArea, 0.0);
        }
        else
        {
            UpdateApproachVisuals(pepe, rtP, pepe.PositionX, 0.0, pepeIsLeft, isPepe: true);
            UpdateApproachVisuals(hazen, rtH, hazen.PositionX, 0.0, !pepeIsLeft, isPepe: false);
        }
        return true;
    }

    private void ApplySceneChoreography(
        PepeHazenPairSession s,
        PetRuntimeState rtP,
        PetRuntimeState rtH,
        WorkAreaRect area,
        double dt)
    {
        double t = s.SceneElapsed;
        double sizeP = GetPetSize(s.Pepe);
        double sizeH = GetPetSize(s.Hazen);
        double floorYP = Math.Max(area.Top, area.Bottom - sizeP);
        double floorYH = Math.Max(area.Top, area.Bottom - sizeH);
        double maxXP = Math.Max(area.Left, area.Right - sizeP);
        double maxXH = Math.Max(area.Left, area.Right - sizeH);
        double dir = s.PepeIsLeft ? 1.0 : -1.0; // Direction from Pepe toward Hazen
        bool interactFlip = !s.PepeIsLeft;       // False when Pepe is left & Hazen is right

        ResetPairPoseFields(rtP);
        ResetPairPoseFields(rtH);
        rtP.AnimationState = PetAnimationState.Idle;
        rtH.AnimationState = PetAnimationState.Idle;
        rtP.FacingRight = s.PepeIsLeft;
        rtH.FacingRight = !s.PepeIsLeft;

        if (s.Kind != PepeHazenSceneId.C11LedgePullUp)
        {
            s.Pepe.PositionY = floorYP;
            s.Hazen.PositionY = floorYH;
        }

        switch (s.Kind)
        {
            case PepeHazenSceneId.C01DoubleMissWave:
                ChoreographC01(s, rtP, rtH, t, dir, interactFlip, maxXP, maxXH);
                break;
            case PepeHazenSceneId.C02LowHighFive:
                ChoreographC02(s, rtP, rtH, t, dir, interactFlip);
                break;
            case PepeHazenSceneId.C03TryNotToLaugh:
                ChoreographC03(s, rtP, rtH, t, interactFlip);
                break;
            case PepeHazenSceneId.C04ReversePeekaboo:
                ChoreographC04(s, rtP, rtH, t, dir, interactFlip, area.Left, maxXP, maxXH);
                break;
            case PepeHazenSceneId.C05OffbeatJump:
                ChoreographC05(s, rtP, rtH, t, dir, interactFlip, floorYP, floorYH, sizeP, sizeH, area.Top);
                break;
            case PepeHazenSceneId.C06PokeAndRun:
                ChoreographC06(s, rtP, rtH, t, dt, dir, interactFlip, sizeP, sizeH, area.Left, maxXP, maxXH);
                break;
            case PepeHazenSceneId.C07NutmegBall:
                ChoreographC07(s, rtP, rtH, t, dir, interactFlip, sizeP, sizeH, floorYH, area);
                break;
            case PepeHazenSceneId.C08ShareLastCookie:
                ChoreographC08(s, rtP, rtH, t, dir, interactFlip, sizeP, sizeH, floorYP, floorYH);
                break;
            case PepeHazenSceneId.C09SitSuyTogether:
                ChoreographC09(s, rtP, rtH, t, dir, interactFlip, area.Left, maxXH);
                break;
            case PepeHazenSceneId.C10HelpUpFromTrip:
                ChoreographC10(s, rtP, rtH, t, dir, interactFlip, sizeH, floorYH, area.Left, maxXP);
                break;
            case PepeHazenSceneId.C11LedgePullUp:
                ChoreographC11(s, rtP, rtH, t, dir, interactFlip, sizeP, sizeH, area);
                break;
            case PepeHazenSceneId.C12ContagiousYawn:
                ChoreographC12(s, rtP, rtH, t, dir, interactFlip, area.Left, maxXH);
                break;
            case PepeHazenSceneId.BriefWave:
                rtP.PairInteractSprite = t < 1.0 ? "c01_wave_mid" : null;
                rtP.PairFlipHorizontal = interactFlip;
                rtP.PairPepePoseOverride = t >= 1.0 ? new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft) : null;
                rtH.PairInteractSprite = t < 1.0 ? "c01_wave_mid" : null;
                rtH.PairFlipHorizontal = interactFlip;
                rtH.PairHazenPoseOverride = t >= 1.0 ? new HazenPoseSpec(HazenPose.Smirk, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 1) : null;
                break;
            case PepeHazenSceneId.C13FistBumpTooHard:
            case PepeHazenSceneId.C14SecretWhisper:
            case PepeHazenSceneId.C15DiscoDance:
            case PepeHazenSceneId.C16SurpriseFlower:
            case PepeHazenSceneId.C17BigSneeze:
            case PepeHazenSceneId.C18SillyPhoto:
            case PepeHazenSceneId.C19DesktopDuel:
                ChoreographTimelineScene(s, rtP, rtH, t, dir, interactFlip, sizeP, sizeH, floorYP, floorYH, area);
                break;
        }
    }

    private void TriggerPairSpeech(PepeHazenPairSession s, int beatId, PetEntity speaker, string text, double duration = 1.6)
    {
        if (s.LastSpeechBeat == beatId) return;
        s.LastSpeechBeat = beatId;
        var partner = s.PartnerOf(speaker);
        ClearSpeechAndEmotion(GetOrCreateRuntime(partner));
        TriggerSpeech(speaker.Id, text, null, Math.Clamp(duration, 1.5, 2.0));
    }

    private void ChoreographC01(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double maxXP, double maxXH)
    {
        if (t < 0.4)
        {
            // 0–0.4s: Pepe stops and glances; Hazen takes one short step then looks up.
            rtP.PairInteractSprite = "c01_glance";
            rtP.PairFlipHorizontal = flip;
            double stepU = Math.Clamp(t / 0.25, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 8.0 * stepU, 0.0, maxXH);
            rtH.PairInteractSprite = "c01_glance";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 0.9)
        {
            // 0.4–0.9s: Pepe raises hand to cheek and waves twice; Hazen is looking down at feet.
            rtP.PairInteractSprite = "c01_wave_mid";
            rtP.PairFlipHorizontal = flip;
            rtP.PairTiltDegrees = Math.Sin((t - 0.4) * Math.PI * 4.0) * 3.0;
            rtH.PairInteractSprite = "c01_glance";
            rtH.PairFlipHorizontal = flip;
            TriggerPairSpeech(s, 1, s.Pepe, "Chào cậu!", 1.5);
        }
        else if (t < 1.4)
        {
            // 0.9–1.4s: Pepe lowers hand awkwardly; Hazen just raises hand to wave back.
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            rtH.PairInteractSprite = "c01_wave_mid";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.8)
        {
            // 1.4–1.8s: Pepe looks up keeping hand halfway; Hazen pauses hand high, ears perked.
            rtP.PairInteractSprite = "c01_wave_mid";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c01_wave_mid";
            rtH.PairFlipHorizontal = flip;
            rtH.PairScaleY = 1.03;
        }
        else
        {
            // 1.8–2.6s: Both wave in sync, then yield/step gently toward open side.
            double yieldU = Math.Clamp((t - 2.1) / 0.5, 0.0, 1.0);
            s.Pepe.PositionX = Math.Clamp(s.StagePepeX - dir * 10.0 * yieldU, 0.0, maxXP);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX + dir * 14.0 * yieldU, 0.0, maxXH);
            rtP.PairInteractSprite = "c01_wave_mid";
            rtP.PairFlipHorizontal = flip;
            rtP.PairTiltDegrees = Math.Sin((t - 1.8) * Math.PI * 3.0) * 2.5;
            rtH.PairInteractSprite = "c01_wave_mid";
            rtH.PairFlipHorizontal = flip;
            rtH.PairTiltDegrees = Math.Sin((t - 1.8) * Math.PI * 3.0) * 2.5;
        }
    }

    private void ChoreographC02(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip)
    {
        s.Pepe.PositionX = s.StagePepeX;
        s.Hazen.PositionX = s.StageHazenX;

        if (t < 0.5)
        {
            rtP.PairInteractSprite = "c02_palm_high";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c02_look_hand";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.0)
        {
            rtP.PairInteractSprite = "c02_palm_high";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c02_tiptoe_reach";
            rtH.PairFlipHorizontal = flip;
            rtH.PairOffsetYRatio = -0.025 * Math.Sin(Math.Clamp((t - 0.5) / 0.5, 0.0, 1.0) * Math.PI);
            TriggerPairSpeech(s, 1, s.Pepe, "Thấp nữa hả?", 1.5);
        }
        else if (t < 1.6)
        {
            // Keep silent before slap contact; Pepe kneels, Hazen winds up elbow.
            if (t >= 1.50)
            {
                ClearSpeechAndEmotion(rtP);
                ClearSpeechAndEmotion(rtH);
            }
            rtP.PairInteractSprite = "c02_kneel_palm";
            rtP.PairFlipHorizontal = flip;
            if (t < 1.3)
            {
                rtH.PairInteractSprite = "c02_tiptoe_reach";
                rtH.PairFlipHorizontal = flip;
            }
            else
            {
                double windU = Math.Clamp((t - 1.3) / 0.3, 0.0, 1.0);
                rtH.PairInteractSprite = "c02_slap_palm";
                rtH.PairFlipHorizontal = flip;
                rtH.PairOffsetXRatio = dir * 0.04 * (1.0 - windU);
            }
        }
        else if (t < 1.72)
        {
            // 1.6–1.72s (0.12s): Exact palm-to-palm contact at calibrated spacing, silent.
            ClearSpeechAndEmotion(rtP);
            ClearSpeechAndEmotion(rtH);
            rtP.PairInteractSprite = "c02_kneel_palm";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c02_slap_palm";
            rtH.PairFlipHorizontal = flip;
            rtH.PairScaleX = 0.97;
            rtH.PairScaleY = 1.03;
        }
        else if (t < 2.2)
        {
            rtP.PairInteractSprite = "c02_rub_wrist";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetXRatio = -dir * 0.02;
            rtH.PairInteractSprite = "c02_look_hand";
            rtH.PairFlipHorizontal = flip;
        }
        else
        {
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 9, s.PepeIsLeft);
            rtH.PairHazenPoseOverride = t < 2.5
                ? new HazenPoseSpec(HazenPose.Smirk, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 1)
                : new HazenPoseSpec(HazenPose.PetBliss, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 9);
        }
    }

    private static void ChoreographC03(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, bool flip)
    {
        if (t < 0.6)
        {
            rtP.PairInteractSprite = "c03_arms_crossed_dart";
            rtP.PairFlipHorizontal = flip;
            if (t < 0.2)
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Front, !s.PepeIsLeft, Sheet: HazenSheet.Walk, Frame: 1);
            }
            else
            {
                rtH.PairInteractSprite = "c03_peek_hold";
                rtH.PairFlipHorizontal = flip;
            }
        }
        else if (t < 1.4)
        {
            rtP.PairInteractSprite = "c03_arms_crossed_dart";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c03_ear_pop_hold";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.9)
        {
            rtP.PairInteractSprite = "c03_arms_crossed_dart";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c03_ear_pop_hold";
            rtH.PairFlipHorizontal = flip;
            rtH.PairScaleY = 1.0 + 0.025 * Math.Sin((t - 1.4) * Math.PI * 6.0);
        }
        else if (t < 2.5)
        {
            rtP.PairInteractSprite = "c03_mouth_twitch";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetXRatio = Math.Sin((t - 1.9) * Math.PI * 10.0) * 0.01;
            rtH.PairInteractSprite = "c03_peek_hold";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 3.1)
        {
            // Pepe bursts out laughing first!
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 2, s.PepeIsLeft);
            rtP.PairOffsetYRatio = -0.02 * Math.Abs(Math.Sin((t - 2.5) * Math.PI * 4.0));
            rtH.PairHazenPoseOverride = t < 2.75
                ? new HazenPoseSpec(HazenPose.Shock, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 5)
                : new HazenPoseSpec(HazenPose.Laugh, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 2);
        }
        else
        {
            rtP.PairPepePoseOverride = t < 3.55
                ? new PepePoseSpec(PepeSheet.Play, 9, s.PepeIsLeft)
                : new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            rtH.PairHazenPoseOverride = t < 3.65
                ? new HazenPoseSpec(HazenPose.Laugh, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 2)
                : new HazenPoseSpec(HazenPose.ExhaustedSit, !s.PepeIsLeft, Sheet: HazenSheet.Rest, Frame: 5);
        }
    }

    private static void ChoreographC04(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double minX, double maxXP, double maxXH)
    {
        if (t < 0.5)
        {
            rtP.PairInteractSprite = "c04_cover_both";
            rtP.PairFlipHorizontal = flip;
            double u = Math.Clamp(t / 0.5, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 12.0 * u, minX, maxXH);
            rtH.PairInteractSprite = "c04_sneak_smirk";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.1)
        {
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Play, 8, s.PepeIsLeft);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 12.0, minX, maxXH);
            rtH.PairInteractSprite = "c04_sneak_smirk";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.6)
        {
            rtP.PairInteractSprite = "c04_cover_both";
            rtP.PairFlipHorizontal = flip;
            double u = Math.Clamp((t - 1.1) / 0.4, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * (12.0 + 18.0 * u), minX, maxXH);
            // Hazen scares 0.1s earlier (at 1.5s)!
            rtH.PairInteractSprite = t >= 1.5 ? "c04_boo_scare" : "c04_sneak_smirk";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.9)
        {
            rtP.PairInteractSprite = t < 1.65 ? "c04_cover_both" : "c04_startled_back";
            rtP.PairFlipHorizontal = flip;
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 30.0, minX, maxXH);
            rtH.PairInteractSprite = "c04_boo_scare";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.4)
        {
            double stepBack = Math.Clamp((t - 1.9) / 0.3, 0.0, 1.0);
            s.Pepe.PositionX = Math.Clamp(s.StagePepeX - dir * 22.0 * stepBack, minX, maxXP);
            rtP.PairInteractSprite = "c04_startled_back";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c04_boo_scare";
            rtH.PairFlipHorizontal = flip;
        }
        else
        {
            s.Pepe.PositionX = Math.Clamp(s.StagePepeX - dir * 22.0, minX, maxXP);
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            rtH.PairHazenPoseOverride = t < 2.7
                ? new HazenPoseSpec(HazenPose.Wave, !s.PepeIsLeft, Sheet: HazenSheet.Touch, Frame: 7)
                : new HazenPoseSpec(HazenPose.Laugh, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 2);
        }
    }

    private static void ChoreographC05(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double floorYP, double floorYH, double sizeP, double sizeH, double topY)
    {
        if (t < 0.6)
        {
            if (t < 0.4)
            {
                rtP.PairInteractSprite = "c05_count_two";
                rtP.PairFlipHorizontal = flip;
            }
            else
            {
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Jump, 2, s.PepeIsLeft);
            }
            rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Front, !s.PepeIsLeft, Sheet: HazenSheet.Walk, Frame: 1);
            rtH.PairTiltDegrees = Math.Sin(t * Math.PI * 3.33) * 3.0;
        }
        else if (t < 1.2)
        {
            // Pepe jumps while Hazen waits, then crouches at 0.9s.
            double u = (t - 0.6) / 0.6;
            double lift = Math.Min(sizeP * 0.45, Math.Max(16.0, floorYP - topY)) * Math.Sin(u * Math.PI);
            s.Pepe.PositionY = Math.Max(topY, floorYP - lift);
            rtP.PairHideShadow = true;
            if (u < 0.25)
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Jump, 4, s.PepeIsLeft, HideShadow: true);
            else if (u < 0.75)
            {
                rtP.PairInteractSprite = "c05_jump_look_down";
                rtP.PairFlipHorizontal = flip;
            }
            else
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Jump, 7, s.PepeIsLeft, HideShadow: true);

            rtH.PairHazenPoseOverride = t < 0.9
                ? new HazenPoseSpec(HazenPose.Front, !s.PepeIsLeft, Sheet: HazenSheet.Walk, Frame: 1)
                : new HazenPoseSpec(HazenPose.JumpUp, !s.PepeIsLeft, Sheet: HazenSheet.Jump, Frame: 2);
        }
        else if (t < 1.8)
        {
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 5, s.PepeIsLeft);
            // Hazen hops low right as Pepe lands.
            double u = (t - 1.2) / 0.6;
            double lift = Math.Min(sizeH * 0.28, Math.Max(12.0, floorYH - topY)) * Math.Sin(u * Math.PI);
            s.Hazen.PositionY = Math.Max(topY, floorYH - lift);
            rtH.PairHideShadow = true;
            if (u < 0.60)
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.JumpUp, !s.PepeIsLeft, Sheet: HazenSheet.Jump, Frame: 4, HideShadow: true);
            else
            {
                rtH.PairInteractSprite = "c05_ear_bounce_bow";
                rtH.PairFlipHorizontal = flip;
            }
        }
        else if (t < 2.5)
        {
            if (t < 2.15)
            {
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            }
            else
            {
                rtP.PairInteractSprite = "c07_foot_trap";
                rtP.PairFlipHorizontal = flip;
            }
            rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Smirk, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 1);
        }
        else if (t < 3.2)
        {
            // Second jump: both take off TOGETHER at 2.7s! Hazen lands 0.08s earlier (at 3.12s).
            if (t < 2.7)
            {
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Jump, 2, s.PepeIsLeft);
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.JumpUp, !s.PepeIsLeft, Sheet: HazenSheet.Jump, Frame: 2);
            }
            else
            {
                double uP = Math.Clamp((t - 2.7) / 0.5, 0.0, 1.0);
                double liftP = Math.Min(sizeP * 0.34, Math.Max(14.0, floorYP - topY)) * Math.Sin(uP * Math.PI);
                s.Pepe.PositionY = Math.Max(topY, floorYP - liftP);
                rtP.PairHideShadow = true;
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Jump, uP < 0.45 ? 4 : uP < 0.8 ? 6 : 7, s.PepeIsLeft, HideShadow: true);

                if (t < 3.12)
                {
                    double uH = Math.Clamp((t - 2.7) / 0.42, 0.0, 1.0);
                    double liftH = Math.Min(sizeH * 0.28, Math.Max(12.0, floorYH - topY)) * Math.Sin(uH * Math.PI);
                    s.Hazen.PositionY = Math.Max(topY, floorYH - liftH);
                    rtH.PairHideShadow = true;
                    rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.JumpUp, !s.PepeIsLeft, Sheet: HazenSheet.Jump, Frame: uH < 0.5 ? 4 : 6, HideShadow: true);
                }
                else
                {
                    rtH.PairInteractSprite = "c05_ear_bounce_bow";
                    rtH.PairFlipHorizontal = flip;
                }
            }
        }
        else
        {
            rtP.PairInteractSprite = "c05_thumbs_up";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c05_ear_bounce_bow";
            rtH.PairFlipHorizontal = flip;
            if (t >= 3.55)
            {
                rtH.PairTiltDegrees = -dir * 6.0 * Math.Sin(Math.Clamp((t - 3.55) / 0.45, 0.0, 1.0) * Math.PI);
            }
        }
    }

    private static void ChoreographC06(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dt, double dir, bool flip, double sizeP, double sizeH,
        double minX, double maxXP, double maxXH)
    {
        double minGapCenters = 88.0;

        if (t < 0.5)
        {
            s.Pepe.PositionX = s.StagePepeX;
            s.Hazen.PositionX = s.StageHazenX;
            rtP.PairInteractSprite = "c01_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = t is >= 0.2 and < 0.4 ? "c06_poke_sleeve" : "c04_sneak_smirk";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.0)
        {
            s.Pepe.PositionX = s.StagePepeX;
            double runU = Math.Clamp((t - 0.5) / 0.5, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX + dir * 95.0 * runU, minX, maxXH);
            rtP.PairInteractSprite = "c06_look_sleeve";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c06_run_glance_back";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.2)
        {
            double u = Math.Clamp((t - 1.0) / 1.2, 0.0, 1.0);
            // Hazen runs ahead then slows down for Pepe to catch up (total +205px from stage).
            double hazenProgress = 95.0 + 110.0 * (1.0 - (1.0 - u) * (1.0 - u));
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX + dir * hazenProgress, minX, maxXH);
            double hazenCx = s.Hazen.PositionX + sizeH / 2.0;

            double desiredPepeX = s.StagePepeX + dir * 195.0 * u;
            // AC-03: Never allow Pepe to pass through Hazen!
            if (dir > 0)
            {
                double maxAllowedPepeX = hazenCx - minGapCenters - sizeP / 2.0;
                desiredPepeX = Math.Min(desiredPepeX, maxAllowedPepeX);
            }
            else
            {
                double minAllowedPepeX = hazenCx + minGapCenters - sizeP / 2.0;
                desiredPepeX = Math.Max(desiredPepeX, minAllowedPepeX);
            }
            s.Pepe.PositionX = Math.Clamp(desiredPepeX, minX, maxXP);

            rtP.PepeWalkPhase = (rtP.PepeWalkPhase + dt * 9.0) % 6.0;
            int stride = 3 + ((int)Math.Floor(rtP.PepeWalkPhase) % 6);
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Walk, stride, s.PepeIsLeft);
            rtH.PairInteractSprite = "c06_run_glance_back";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.6)
        {
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX + dir * 205.0, minX, maxXH);
            double hazenCx = s.Hazen.PositionX + sizeH / 2.0;
            double tapPepeX = dir > 0
                ? Math.Min(s.StagePepeX + dir * 198.0, hazenCx - minGapCenters - sizeP / 2.0)
                : Math.Max(s.StagePepeX + dir * 198.0, hazenCx + minGapCenters - sizeP / 2.0);
            s.Pepe.PositionX = Math.Clamp(tapPepeX, minX, maxXP);
            rtP.PairInteractSprite = "c06_brake_tap";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c06_brake_ears_forward";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 3.1)
        {
            double backU = Math.Clamp((t - 2.6) / 0.5, 0.0, 1.0);
            double hazenX = Math.Clamp(s.StageHazenX + dir * 205.0, minX, maxXH);
            s.Hazen.PositionX = hazenX;
            double hazenCx = hazenX + sizeH / 2.0;
            double basePepeX = dir > 0
                ? Math.Min(s.StagePepeX + dir * 198.0, hazenCx - minGapCenters - sizeP / 2.0)
                : Math.Max(s.StagePepeX + dir * 198.0, hazenCx + minGapCenters - sizeP / 2.0);
            s.Pepe.PositionX = Math.Clamp(basePepeX - dir * 35.0 * backU, minX, maxXP);

            rtP.PairInteractSprite = "c06_brake_turn";
            rtP.PairFlipHorizontal = flip;
            rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Pout, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 4);
        }
        else
        {
            double chaseU = Math.Clamp((t - 3.1) / 0.9, 0.0, 1.0);
            double hazenStart = Math.Clamp(s.StageHazenX + dir * 205.0, minX, maxXH);
            double hazenEnd = s.StageHazenX + dir * 45.0;
            double pepeStart = Math.Clamp(s.StagePepeX + dir * 163.0, minX, maxXP);
            double pepeEnd = s.StagePepeX + dir * 20.0;

            s.Pepe.PositionX = Math.Clamp(pepeStart + (pepeEnd - pepeStart) * chaseU, minX, maxXP);
            double desiredHazenX = hazenStart + (hazenEnd - hazenStart) * chaseU;
            double pepeCx = s.Pepe.PositionX + sizeP / 2.0;
            if (dir > 0)
                desiredHazenX = Math.Max(desiredHazenX, pepeCx + minGapCenters - sizeH / 2.0);
            else
                desiredHazenX = Math.Min(desiredHazenX, pepeCx - minGapCenters - sizeH / 2.0);
            s.Hazen.PositionX = Math.Clamp(desiredHazenX, minX, maxXH);

            if (t < 4.0)
            {
                rtP.PepeWalkPhase = (rtP.PepeWalkPhase + dt * 9.0) % 6.0;
                int strideP = 3 + ((int)Math.Floor(rtP.PepeWalkPhase) % 6);
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Walk, strideP, !s.PepeIsLeft);
                rtH.HazenWalkPhase = (rtH.HazenWalkPhase + dt * (2.0 / HazenPoseResolver.WalkCycleSeconds) * 1.4) % 2.0;
                int wf = ((int)Math.Floor(rtH.HazenWalkPhase * 6.0) % HazenPoseResolver.WalkFrameCount);
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.WalkA, !s.PepeIsLeft, WalkFrame: wf, Sheet: HazenSheet.Walk, Frame: 4);
            }
            else
            {
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Laugh, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 2);
            }
        }
    }

    private void ChoreographC07(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double sizeP, double sizeH, double floorYH, WorkAreaRect area)
    {
        double pepeCx = s.StagePepeX + sizeP / 2.0;
        double hazenCx = s.StageHazenX + sizeH / 2.0;
        double ballRadius = 11.0;
        double floorBottom = floorYH + sizeH;
        double ballStartX = pepeCx + dir * 46.0;
        double ballPassX = hazenCx + dir * 70.0;
        double ballReturnX = pepeCx + dir * 34.0;
        double ballX = ballStartX;
        double ballY = floorBottom - ballRadius - 1.0;
        bool showBall = true;

        if (t < 0.6)
        {
            s.Pepe.PositionX = s.StagePepeX;
            s.Hazen.PositionX = s.StageHazenX;
            rtP.PairInteractSprite = "c07_push_ball";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c07_wide_stance";
            rtH.PairFlipHorizontal = flip;
            ballX = ballStartX;
        }
        else if (t < 1.3)
        {
            double u = (t - 0.6) / 0.7;
            double nutmegX = hazenCx + dir * 34.0;
            ballX = ballStartX + (nutmegX - ballStartX) * u;
            rtP.PairInteractSprite = t < 0.9 ? "c07_push_ball" : "c01_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c07_wide_stance";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.8)
        {
            double u = (t - 1.3) / 0.5;
            double nutmegX = hazenCx + dir * 34.0;
            ballX = nutmegX + (ballPassX - nutmegX) * (1.0 - (1.0 - u) * (1.0 - u));
            rtP.PairInteractSprite = "c04_startled_back";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c07_nutmeg_look";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.6)
        {
            double stepU = Math.Clamp((t - 1.8) / 0.55, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX + dir * 24.0 * stepU, area.Left, Math.Max(area.Left, area.Right - sizeH));
            ballX = ballPassX;
            rtP.PairInteractSprite = "c07_point_down";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c07_heel_pass";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 3.5)
        {
            double backU = Math.Clamp((t - 2.6) / 0.35, 0.0, 1.0);
            s.Pepe.PositionX = Math.Clamp(s.StagePepeX - dir * 12.0 * backU, area.Left, Math.Max(area.Left, area.Right - sizeP));
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX + dir * 24.0, area.Left, Math.Max(area.Left, area.Right - sizeH));
            double rollU = Math.Clamp((t - 2.65) / 0.65, 0.0, 1.0);
            ballX = ballPassX + (ballReturnX - ballPassX) * rollU;
            rtP.PairInteractSprite = t < 2.95 ? "c01_glance" : "c07_foot_trap";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = t < 3.1 ? "c07_heel_pass" : "c01_glance";
            rtH.PairFlipHorizontal = flip;
        }
        else
        {
            ballX = ballReturnX;
            if (t < 3.72)
            {
                double liftU = (t - 3.5) / 0.22;
                ballX = ballReturnX - dir * 28.0 * liftU;
                ballY = (floorBottom - ballRadius - 1.0) - 38.0 * liftU;
            }
            else
            {
                showBall = false;
            }
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            rtH.PairHazenPoseOverride = t < 3.95
                ? new HazenPoseSpec(HazenPose.Laugh, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 2)
                : new HazenPoseSpec(HazenPose.Front, !s.PepeIsLeft, Sheet: HazenSheet.Walk, Frame: 1);
            if (t < 3.95)
            {
                rtH.PairOffsetYRatio = -0.025 * Math.Abs(Math.Sin((t - 3.5) * Math.PI * 4.5));
            }
        }

        if (showBall)
        {
            if (s.LastBallX != 0)
            {
                s.BallAngleDegrees = (s.BallAngleDegrees + (ballX - s.LastBallX) * 5.0) % 360.0;
            }
            s.LastBallX = ballX;
            _activeInteractProps.Add(new InteractPropRenderState(
                s.SceneId, InteractPropKind.Ball, ballX, ballY, ballRadius * 2.0, s.BallAngleDegrees));
        }
    }

    private void ChoreographC08(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double sizeP, double sizeH, double floorYP, double floorYH)
    {
        double pepeCx = s.StagePepeX + sizeP / 2.0;
        double hazenCx = s.StageHazenX + sizeH / 2.0;
        double midX = (pepeCx + hazenCx) / 2.0;
        double handYP = floorYP + sizeP * 0.58;
        double handYH = floorYH + sizeH * 0.58;

        if (t < 0.7)
        {
            rtP.PairInteractSprite = "c01_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c08_wave_hungry";
            rtH.PairFlipHorizontal = flip;
            _activeInteractProps.Add(new InteractPropRenderState(
                s.SceneId, InteractPropKind.CookieWhole, pepeCx + dir * 24.0, floorYP + sizeP * 0.48, 22.0));
        }
        else if (t < 1.4)
        {
            // c08_break_pose already renders the cookie being broken in Pepe's hands.
            rtP.PairInteractSprite = "c08_break_pose";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c08_wave_hungry";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.0)
        {
            // Handoff: CookieHalfBig moves smoothly from Pepe's outstretched hand to Hazen's two hands.
            rtP.PairInteractSprite = "c08_offer_pose";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c08_receive_both_hands";
            rtH.PairFlipHorizontal = flip;

            double u = Math.Clamp((t - 1.4) / 0.40, 0.0, 1.0);
            double startX = pepeCx + dir * 36.0;
            double endX = hazenCx - dir * 30.0;
            double bigX = startX + (endX - startX) * u;
            double bigY = handYP + (handYH - handYP) * u;
            _activeInteractProps.Add(new InteractPropRenderState(
                s.SceneId, InteractPropKind.CookieHalfBig, bigX, bigY, 21.0));
            _activeInteractProps.Add(new InteractPropRenderState(
                s.SceneId, InteractPropKind.CookieHalfSmall, pepeCx - dir * 8.0, handYP + 4.0, 19.0));
        }
        else if (t < 2.7)
        {
            // Clink cookies together once around 2.3s (silent during touch!).
            rtP.PairInteractSprite = "c08_offer_pose";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c08_receive_both_hands";
            rtH.PairFlipHorizontal = flip;
            if (t >= 2.2 && t <= 2.45)
            {
                ClearSpeechAndEmotion(rtP);
                ClearSpeechAndEmotion(rtH);
            }
            double pulse = Math.Sin(Math.Clamp((t - 2.0) / 0.7, 0.0, 1.0) * Math.PI);
            double bigX = (hazenCx - dir * 30.0) + (midX + dir * 6.0 - (hazenCx - dir * 30.0)) * pulse;
            double smallX = (pepeCx + dir * 24.0) + (midX - dir * 6.0 - (pepeCx + dir * 24.0)) * pulse;
            _activeInteractProps.Add(new InteractPropRenderState(
                s.SceneId, InteractPropKind.CookieHalfBig, bigX, handYH - 4.0, 21.0));
            _activeInteractProps.Add(new InteractPropRenderState(
                s.SceneId, InteractPropKind.CookieHalfSmall, smallX, handYP - 4.0, 19.0));
        }
        else if (t < 3.7)
        {
            rtP.PairInteractSprite = "c08_eat_cheek";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = t < 2.95 ? "c08_receive_both_hands" : "c08_munch_happy";
            rtH.PairFlipHorizontal = flip;
            if (t < 2.95)
            {
                _activeInteractProps.Add(new InteractPropRenderState(
                    s.SceneId, InteractPropKind.CookieHalfBig, hazenCx - dir * 18.0, floorYH + sizeH * 0.45, 20.0));
            }
        }
        else
        {
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            if (t < 4.0)
            {
                rtH.PairInteractSprite = "c08_munch_happy";
                rtH.PairFlipHorizontal = flip;
            }
            else
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.PetBliss, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 9);
            }
        }
    }

    private void ChoreographC09(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double minX, double maxXH)
    {
        if (t < 0.8)
        {
            rtP.PairInteractSprite = "c09_sit_hug_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c09_sit_calm_look";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.6)
        {
            rtP.PairInteractSprite = "c09_sit_hug_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c09_sit_calm_look";
            rtH.PairFlipHorizontal = flip;
            TriggerPairSpeech(s, 1, s.Hazen, "Tớ ngồi đây nhé.", 1.5);
        }
        else if (t < 2.5)
        {
            // Hazen extends hanky from the side (drawn in c09_sit_offer_hanky.png).
            rtP.PairInteractSprite = "c09_sit_reach_hanky";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c09_sit_offer_hanky";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 3.5)
        {
            ClearSpeechAndEmotion(rtP);
            ClearSpeechAndEmotion(rtH);
            // Pepe dabs eye with hanky (drawn in c09_sit_dab_eye.png); Hazen scoots closer shoulder-to-shoulder.
            double scootU = Math.Clamp((t - 2.5) / 0.45, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 12.0 * scootU, minX, maxXH);
            rtP.PairInteractSprite = "c09_sit_dab_eye";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c09_sit_shoulder_comfort";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 4.5)
        {
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 12.0, minX, maxXH);
            rtP.PairInteractSprite = "c09_sit_lean_calm";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c09_sit_shoulder_comfort";
            rtH.PairFlipHorizontal = flip;
        }
        else
        {
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 12.0, minX, maxXH);
            if (t < 5.0)
            {
                rtP.PairInteractSprite = "c09_sit_lean_calm";
                rtP.PairFlipHorizontal = flip;
                double foldU = (t - 4.5) / 0.5;
                double sizeP = GetPetSize(s.Pepe);
                double floorYP = s.Pepe.PositionY;
                _activeInteractProps.Add(new InteractPropRenderState(
                    s.SceneId, InteractPropKind.Hanky,
                    s.Pepe.PositionX + sizeP * 0.5 + dir * 20.0 * (1.0 - foldU),
                    floorYP + sizeP * (0.68 + 0.14 * foldU),
                    20.0 * (1.0 - 0.35 * foldU)));
            }
            else
            {
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            }

            if (t < 5.1)
            {
                rtH.PairInteractSprite = "c09_sit_calm_look";
                rtH.PairFlipHorizontal = flip;
            }
            else
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Front, !s.PepeIsLeft, Sheet: HazenSheet.Walk, Frame: 1);
            }
        }
    }

    private static void ChoreographC10(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double sizeH, double floorYH, double minX, double maxXP)
    {
        if (t < 0.5)
        {
            if (t < 0.18)
            {
                rtP.PairInteractSprite = "c04_startled_back";
                rtP.PairFlipHorizontal = flip;
            }
            else
            {
                double u = Math.Clamp((t - 0.18) / 0.32, 0.0, 1.0);
                s.Pepe.PositionX = Math.Clamp(s.StagePepeStartX + (s.StagePepeX - s.StagePepeStartX) * u, minX, maxXP);
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Walk, u < 0.5 ? 3 : 6, s.PepeIsLeft);
            }
            rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.FallFlat, !s.PepeIsLeft, Sheet: HazenSheet.Fall, Frame: 4);
        }
        else if (t < 1.1)
        {
            s.Pepe.PositionX = s.StagePepeX;
            rtP.PairInteractSprite = "c10_kneel_offer_hand";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c10_prop_push_up";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.5)
        {
            rtP.PairInteractSprite = "c10_kneel_offer_hand";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c10_grasp_stand";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.3)
        {
            double pullU = Math.Clamp((t - 1.5) / 0.8, 0.0, 1.0);
            s.Pepe.PositionX = Math.Clamp(s.StagePepeX - dir * 8.0 * pullU, minX, maxXP);
            rtP.PairInteractSprite = "c10_pull_up_brace";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c10_grasp_stand";
            rtH.PairFlipHorizontal = flip;
            rtH.PairOffsetYRatio = 0.04 * (1.0 - pullU);
        }
        else if (t < 2.9)
        {
            s.Pepe.PositionX = Math.Clamp(s.StagePepeX - dir * 8.0, minX, maxXP);
            s.Hazen.PositionY = floorYH;
            rtP.PairInteractSprite = "c01_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c10_dust_belly";
            rtH.PairFlipHorizontal = flip;
            rtH.PairTiltDegrees = Math.Sin((t - 2.3) * Math.PI * 6.0) * 3.0;
        }
        else
        {
            _ = sizeH;
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Mood, 1, s.PepeIsLeft);
            rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Wave, !s.PepeIsLeft, Sheet: HazenSheet.Touch, Frame: 7);
        }
    }

    private void ChoreographC11(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double sizeP, double sizeH, WorkAreaRect area)
    {
        if (s.WindowSupport is not { } w) return;

        double floorYP = Math.Max(area.Top, area.Bottom - sizeP);
        double floorYH = Math.Max(area.Top, area.Bottom - sizeH);
        double perchYP = GetWindowPerchY(s.Pepe, w.Top, area, floorYP);
        double perchYH = GetWindowPerchY(s.Hazen, w.Top, area, floorYH);
        double cornerPepeX = s.ClimbSide < 0 ? w.Left + 8.0 : w.Right - sizeP - 8.0;
        double outsideHazenX = s.ClimbSide < 0
            ? Math.Max(area.Left, w.Left - sizeH * 0.62)
            : Math.Min(Math.Max(area.Left, area.Right - sizeH), w.Right - sizeH * 0.38);
        double ledgeHazenX = s.ClimbSide < 0 ? w.Left + 8.0 : w.Right - sizeH - 8.0;
        double insidePepeX = Math.Clamp(cornerPepeX - dir * 32.0, w.Left + 8.0, w.Right - sizeP - 8.0);
        double pulledPepeX = Math.Clamp(cornerPepeX - dir * 56.0, w.Left + 8.0, w.Right - sizeP - 8.0);

        s.C11HandGrasped = t >= 1.1;
        s.C11BothOnLedge = t >= 2.3;

        rtP.PairWindowTop = w.Top;
        rtH.PairWindowTop = w.Top;
        rtP.PairUseOverhangClip = true;
        rtH.PairUseOverhangClip = true;
        rtP.PairHideShadow = true;
        rtH.PairHideShadow = true;

        if (t < 0.5)
        {
            s.Pepe.PositionX = cornerPepeX;
            s.Pepe.PositionY = perchYP;
            s.Hazen.PositionX = outsideHazenX;
            s.Hazen.PositionY = Math.Clamp(w.Top - sizeH * 0.14, area.Top, floorYH);
            rtP.PairInteractSprite = "c11_ledge_peer_down";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetYRatio = 0.04;
            rtH.PairInteractSprite = "c11_ledge_one_hand_reach";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.1)
        {
            s.Pepe.PositionX = cornerPepeX;
            s.Pepe.PositionY = perchYP;
            s.Hazen.PositionX = outsideHazenX;
            s.Hazen.PositionY = Math.Clamp(w.Top - sizeH * 0.12, area.Top, floorYH);
            rtP.PairInteractSprite = "c11_ledge_reach_down";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetYRatio = 0.215;
            rtH.PairInteractSprite = "c11_ledge_one_hand_reach";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.4)
        {
            ClearSpeechAndEmotion(rtP);
            ClearSpeechAndEmotion(rtH);
            double u = (t - 1.1) / 0.3;
            s.Pepe.PositionX = cornerPepeX;
            s.Pepe.PositionY = perchYP;
            s.Hazen.PositionX = outsideHazenX + (ledgeHazenX - outsideHazenX) * (0.20 * u);
            s.Hazen.PositionY = Math.Clamp((w.Top - sizeH * 0.12) + (perchYH - (w.Top - sizeH * 0.12)) * (0.35 * u), area.Top, floorYH);
            rtP.PairInteractSprite = "c11_ledge_pull_strain";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetYRatio = 0.051;
            rtH.PairInteractSprite = "c11_ledge_pull_knee";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 2.3)
        {
            double u = (t - 1.4) / 0.9;
            s.Pepe.PositionX = cornerPepeX + (insidePepeX - cornerPepeX) * u;
            s.Pepe.PositionY = perchYP;
            s.Hazen.PositionX = outsideHazenX + (ledgeHazenX - outsideHazenX) * (0.20 + 0.80 * u);
            s.Hazen.PositionY = Math.Clamp((w.Top - sizeH * 0.12) + (perchYH - (w.Top - sizeH * 0.12)) * (0.35 + 0.65 * u), area.Top, floorYH);
            rtP.PairInteractSprite = "c11_ledge_pull_strain";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetYRatio = 0.051;
            rtH.PairInteractSprite = "c11_ledge_pull_knee";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 3.1)
        {
            double u = (t - 2.3) / 0.8;
            s.Pepe.PositionX = insidePepeX + (pulledPepeX - insidePepeX) * u;
            s.Pepe.PositionY = perchYP;
            s.Hazen.PositionX = Math.Clamp(ledgeHazenX + (pulledPepeX + dir * 82.0 - ledgeHazenX) * u, w.Left + 8.0, w.Right - sizeH - 8.0);
            s.Hazen.PositionY = perchYH;
            rtP.PairInteractSprite = "c11_ledge_sit_rub_arm";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetYRatio = 0.148;
            if (t < 2.7)
            {
                rtH.PairInteractSprite = "c11_ledge_pull_knee";
                rtH.PairFlipHorizontal = flip;
            }
            else
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(
                    HazenPose.SitLedge, !s.PepeIsLeft, OffsetYRatio: HazenPoseResolver.WindowSitOffsetYRatio,
                    HideShadow: true, Sheet: HazenSheet.Climb, Frame: 7);
            }
        }
        else
        {
            s.Pepe.PositionX = pulledPepeX;
            s.Pepe.PositionY = perchYP;
            s.Hazen.PositionX = Math.Clamp(pulledPepeX + dir * 82.0, w.Left + 8.0, w.Right - sizeH - 8.0);
            s.Hazen.PositionY = perchYH;
            rtP.PairInteractSprite = "c11_ledge_sit_rub_arm";
            rtP.PairFlipHorizontal = flip;
            rtP.PairOffsetYRatio = 0.148;
            rtH.PairInteractSprite = "c11_ledge_massage_shoulder";
            rtH.PairFlipHorizontal = flip;
            rtH.PairOffsetYRatio = 0.0;
        }
    }

    private void ChoreographC12(
        PepeHazenPairSession s, PetRuntimeState rtP, PetRuntimeState rtH,
        double t, double dir, bool flip, double minX, double maxXH)
    {
        if (t < 0.8)
        {
            rtP.PairInteractSprite = "c01_glance";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c12_yawn_cover";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 1.6)
        {
            rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Rest, 6, s.PepeIsLeft);
            if (t < 1.1)
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Smirk, !s.PepeIsLeft, Sheet: HazenSheet.Mood, Frame: 1);
            }
            else
            {
                rtH.PairInteractSprite = "c09_sit_calm_look";
                rtH.PairFlipHorizontal = flip;
            }
        }
        else if (t < 2.5)
        {
            double scootU = Math.Clamp((t - 2.0) / 0.5, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 14.0 * scootU, minX, maxXH);
            rtP.PairInteractSprite = "c12_sit_drowsy_nod";
            rtP.PairFlipHorizontal = flip;
            rtP.PairTiltDegrees = dir * 4.0 * Math.Sin(Math.Clamp((t - 1.6) / 0.6, 0.0, 1.0) * Math.PI);
            rtH.PairInteractSprite = "c12_sit_lean_sleep";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 3.2)
        {
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 14.0, minX, maxXH);
            rtP.PairInteractSprite = "c12_sit_lean_sleep";
            rtP.PairFlipHorizontal = flip;
            rtH.PairInteractSprite = "c12_sit_lean_sleep";
            rtH.PairFlipHorizontal = flip;
        }
        else if (t < 8.2)
        {
            // Sleeping side-by-side: breathing half-beat out of phase, silent per FR-05.
            ClearSpeechAndEmotion(rtP);
            ClearSpeechAndEmotion(rtH);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 14.0, minX, maxXH);
            rtP.AnimationState = PetAnimationState.Sleep;
            rtH.AnimationState = PetAnimationState.Sleep;
            double bP = Math.Sin((t - 3.2) * 1.5);
            double bH = Math.Sin((t - 3.2) * 1.5 + Math.PI);
            rtP.PairInteractSprite = "c12_sit_lean_sleep";
            rtP.PairFlipHorizontal = flip;
            rtP.PairScaleX = 1.0 + 0.022 * bP;
            rtP.PairScaleY = 1.0 - 0.022 * bP;
            rtH.PairInteractSprite = "c12_sit_lean_sleep";
            rtH.PairFlipHorizontal = flip;
            rtH.PairScaleX = 1.0 + 0.022 * bH;
            rtH.PairScaleY = 1.0 - 0.022 * bH;
        }
        else
        {
            double departU = Math.Clamp((t - 8.2) / 0.5, 0.0, 1.0);
            s.Hazen.PositionX = Math.Clamp(s.StageHazenX - dir * 14.0 * (1.0 - departU), minX, maxXH);
            if (t < 8.6)
            {
                rtP.PairInteractSprite = "c12_sit_drowsy_nod";
                rtP.PairFlipHorizontal = flip;
            }
            else
            {
                rtP.PairPepePoseOverride = new PepePoseSpec(PepeSheet.Rest, 9, s.PepeIsLeft);
            }

            if (t < 8.7)
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Laugh, !s.PepeIsLeft, Sheet: HazenSheet.Rest, Frame: 9);
            }
            else
            {
                rtH.PairHazenPoseOverride = new HazenPoseSpec(HazenPose.Front, !s.PepeIsLeft, Sheet: HazenSheet.Walk, Frame: 1);
            }
        }
    }

    private readonly record struct PairTimelineBeat(
        double StartSec,
        double DurationSec,
        string PepeSprite,
        string HazenSprite,
        double Gap,
        double PepeY,
        double HazenY,
        double RampSec = 0.0);

    private static readonly PairTimelineBeat[] C13Beats =
    [
        new(0.000, 0.500, "c13_fist_01", "c13_fist_01", 181, 0, 0, 0.00),
        new(0.500, 0.100, "c13_fist_01", "c13_fist_01", 181, 0, 14, 0.10),
        new(0.600, 0.175, "c13_fist_02", "c13_fist_02", 181, 0, 27, 0.03),
        new(0.775, 0.120, "c13_fist_03", "c13_fist_02", 191, 0, 14, 0.10),
        new(0.895, 0.880, "c13_fist_03", "c13_fist_03", 202, 0, 0, 0.18)
    ];

    private static readonly PairTimelineBeat[] C14Beats =
    [
        new(0.000, 0.660, "c14_secret_01", "c14_secret_01", 187, 0, 0, 0.00),
        new(0.660, 0.750, "c14_secret_02", "c14_secret_02", 165, 0, 0, 0.20),
        new(1.410, 0.230, "c14_secret_02", "c14_secret_03", 176, 0, 0, 0.12),
        new(1.640, 0.890, "c14_secret_03", "c14_secret_03", 179, 0, 0, 0.14)
    ];

    private static readonly PairTimelineBeat[] C15Beats =
    [
        new(0.000, 0.310, "c15_dance_01", "c15_dance_01", 222, 0, 0, 0.00),
        new(0.310, 0.310, "c15_dance_02", "c15_dance_02", 198, 0, 0, 0.14),
        new(0.620, 0.310, "c15_dance_03", "c15_dance_03", 235, 0, 0, 0.14),
        new(0.930, 0.310, "c15_dance_02", "c15_dance_02", 198, 0, 0, 0.14),
        new(1.240, 0.310, "c15_dance_01", "c15_dance_01", 222, 0, 0, 0.14),
        new(1.550, 0.310, "c15_dance_02", "c15_dance_02", 198, 0, 0, 0.14),
        new(1.860, 0.310, "c15_dance_03", "c15_dance_03", 235, 0, 0, 0.14),
        new(2.170, 0.310, "c15_dance_02", "c15_dance_02", 198, 0, 0, 0.14),
        new(2.480, 0.310, "c15_dance_03", "c15_dance_03", 235, 0, 0, 0.14)
    ];

    private static readonly PairTimelineBeat[] C16Beats =
    [
        new(0.000, 0.720, "c16_flower_01", "c16_flower_01", 187, 0, 0, 0.00),
        new(0.720, 0.200, "c16_flower_02", "c16_flower_01", 184, 0, 0, 0.12),
        new(0.920, 0.850, "c16_flower_02", "c16_flower_02", 184, 0, 0, 0.00),
        new(1.770, 1.200, "c16_flower_03", "c16_flower_03", 182, 0, 0, 0.12)
    ];

    private static readonly PairTimelineBeat[] C17Beats =
    [
        new(0.000, 0.800, "c17_sneeze_01", "c17_sneeze_01", 192, 0, 0, 0.00),
        new(0.800, 0.090, "c17_sneeze_02", "c17_sneeze_01", 197, 0, 0, 0.06),
        new(0.890, 0.170, "c17_sneeze_02", "c17_sneeze_02", 222, 0, 16, 0.14),
        new(1.060, 0.260, "c17_sneeze_02", "c17_sneeze_02", 232, 0, 0, 0.18),
        new(1.320, 1.050, "c17_sneeze_03", "c17_sneeze_03", 201, 0, 0, 0.26)
    ];

    private static readonly PairTimelineBeat[] C18Beats =
    [
        new(0.000, 0.710, "c18_photo_01", "c18_photo_01", 233, 0, 0, 0.00),
        new(0.710, 0.600, "c18_photo_02", "c18_photo_02", 240, 0, 0, 0.16),
        new(1.310, 0.220, "c18_photo_02", "c18_photo_03", 240, 0, 0, 0.00),
        new(1.530, 1.100, "c18_photo_03", "c18_photo_03", 225, 0, 0, 0.20)
    ];

    private static readonly PairTimelineBeat[] C19Beats =
    [
        new(0.000, 0.650, "c19_duel_01", "c19_duel_01", 205, 0, 0, 0.00),   // 0: Lườm nhau
        new(0.650, 0.390, "c19_duel_02", "c19_duel_02", 192, 0, 0, 0.14),   // 1: Thủ thế
        new(1.040, 0.215, "c19_duel_03", "c19_duel_03", 210, 0, 0, 0.12),   // 2: Lấy đà
        new(1.255, 0.120, "c19_duel_04", "c19_duel_04", 180, 0, 0, 0.028),  // 3: Đỡ đấm (snap + hold!)
        new(1.375, 0.140, "c19_duel_04", "c19_duel_04", 208, 0, 0, 0.12),   // 4: Bật nhẹ sau đỡ đấm
        new(1.515, 0.230, "c19_duel_05", "c19_duel_05", 204, 0, 0, 0.10),   // 5: Hazen phản công
        new(1.745, 0.160, "c19_duel_06", "c19_duel_06", 203, 0, 0, 0.05),   // 6: Né đòn cao
        new(1.905, 0.125, "c19_duel_07", "c19_duel_07", 185, 0, 0, 0.025),  // 7: Đấm thấp (snap + hit burst!)
        new(2.030, 0.210, "c19_duel_08", "c19_duel_08", 245, 12, 0, 0.18),  // 8: Bật lùi
        new(2.240, 0.310, "c19_duel_09", "c19_duel_09", 237, 0, 0, 0.12),   // 9: Nén chân
        new(2.550, 0.150, "c19_duel_10", "c19_duel_10", 228, 32, 0, 0.14),  // 10: Bật nhảy
        new(2.700, 0.140, "c19_duel_11", "c19_duel_11", 194, 50, 0, 0.028), // 11: Đỡ đá bay (snap + hold!)
        new(2.840, 0.115, "c19_duel_11", "c19_duel_12", 246, 35, 26, 0.11), // 12: Nẩy ra
        new(2.955, 0.175, "c19_duel_12", "c19_duel_12", 280, 0, 44, 0.16),  // 13: Tiếp đất
        new(3.130, 0.170, "c19_duel_12", "c19_duel_12", 295, 0, 12, 0.16),  // 14: Hazen rơi xuống
        new(3.300, 0.280, "c19_duel_02", "c19_duel_02", 264, 0, 0, 0.18),   // 15: Hồi thủ thế
        new(3.580, 0.400, "c19_duel_13", "c19_duel_13", 247, 0, 0, 0.16),   // 16: Dồn lực
        new(3.980, 0.210, "c19_duel_14", "c19_duel_14", 233, 0, 0, 0.024),  // 17: Đối quyền (210ms hold + clash!)
        new(4.190, 0.160, "c19_duel_08", "c19_duel_12", 288, 23, 28, 0.15), // 18: Văng ra
        new(4.350, 0.900, "c19_duel_15", "c19_duel_15", 294, 0, 0, 0.10),   // 19: Choáng
        new(5.250, 0.470, "c19_duel_16", "c19_duel_16", 240, 0, 0, 0.28),   // 20: Làm hòa
        new(5.720, 0.900, "c19_duel_16", "c19_duel_16", 192, 0, 0, 0.22)    // 21: Bắt tay
    ];

    private void ChoreographTimelineScene(
        PepeHazenPairSession s,
        PetRuntimeState rtP,
        PetRuntimeState rtH,
        double t,
        double dir,
        bool flip,
        double sizeP,
        double sizeH,
        double floorYP,
        double floorYH,
        WorkAreaRect area)
    {
        var beats = s.Kind switch
        {
            PepeHazenSceneId.C13FistBumpTooHard => C13Beats,
            PepeHazenSceneId.C14SecretWhisper => C14Beats,
            PepeHazenSceneId.C15DiscoDance => C15Beats,
            PepeHazenSceneId.C16SurpriseFlower => C16Beats,
            PepeHazenSceneId.C17BigSneeze => C17Beats,
            PepeHazenSceneId.C18SillyPhoto => C18Beats,
            PepeHazenSceneId.C19DesktopDuel => C19Beats,
            _ => C13Beats
        };

        int beatIdx = 0;
        for (int i = beats.Length - 1; i >= 0; i--)
        {
            if (t >= beats[i].StartSec)
            {
                beatIdx = i;
                break;
            }
        }

        var b = beats[beatIdx];
        double beatElapsed = Math.Max(0.0, t - b.StartSec);

        double gap = b.Gap;
        double py = b.PepeY;
        double hy = b.HazenY;
        if (beatIdx > 0 && b.RampSec > 0.001)
        {
            var prev = beats[beatIdx - 1];
            double rawU = Math.Clamp(beatElapsed / b.RampSec, 0.0, 1.0);
            // Smooth ease-out curve for crisp snappy punches and natural knockback arcs.
            double u = 1.0 - (1.0 - rawU) * (1.0 - rawU);
            gap = prev.Gap + (b.Gap - prev.Gap) * u;
            py = prev.PepeY + (b.PepeY - prev.PepeY) * u;
            hy = prev.HazenY + (b.HazenY - prev.HazenY) * u;
        }

        double kAvg = (sizeP + sizeH) / 512.0;
        double kP = sizeP / 256.0;
        double kH = sizeH / 256.0;
        double gapPx = gap * kAvg;

        double stageMidX = ((s.StagePepeX + sizeP / 2.0) + (s.StageHazenX + sizeH / 2.0)) / 2.0;
        double maxXP = Math.Max(area.Left, area.Right - sizeP);
        double maxXH = Math.Max(area.Left, area.Right - sizeH);

        double pepeCx = stageMidX - dir * (gapPx / 2.0);
        double hazenCx = stageMidX + dir * (gapPx / 2.0);

        s.Pepe.PositionX = Math.Clamp(pepeCx - sizeP / 2.0, area.Left, maxXP);
        s.Hazen.PositionX = Math.Clamp(hazenCx - sizeH / 2.0, area.Left, maxXH);
        s.Pepe.PositionY = Math.Max(area.Top, floorYP - py * kP);
        s.Hazen.PositionY = Math.Max(area.Top, floorYH - hy * kH);

        rtP.PairInteractSprite = b.PepeSprite;
        rtP.PairFlipHorizontal = flip;
        rtH.PairInteractSprite = b.HazenSprite;
        rtH.PairFlipHorizontal = flip;
        rtP.PairHideShadow = py > 8.0;
        rtH.PairHideShadow = hy > 8.0;

        double actualPepeCx = s.Pepe.PositionX + sizeP / 2.0;
        double actualHazenCx = s.Hazen.PositionX + sizeH / 2.0;
        double midX = (actualPepeCx + actualHazenCx) / 2.0;
        double floorBottom = Math.Min(area.Bottom, floorYP + sizeP);

        ApplyTimelineSceneDetailsAndImpactFx(
            s, rtP, rtH, beatIdx, beatElapsed, t, dir, kAvg, kP, kH,
            actualPepeCx, actualHazenCx, midX, floorBottom);
    }

    private void ApplyTimelineSceneDetailsAndImpactFx(
        PepeHazenPairSession s,
        PetRuntimeState rtP,
        PetRuntimeState rtH,
        int beatIdx,
        double beatElapsed,
        double t,
        double dir,
        double kAvg,
        double kP,
        double kH,
        double pepeCx,
        double hazenCx,
        double midX,
        double floorBottom)
    {
        switch (s.Kind)
        {
            case PepeHazenSceneId.C13FistBumpTooHard:
            {
                if (beatIdx == 2)
                {
                    double impactProgress = Math.Clamp(beatElapsed / 0.175, 0.0, 1.0);
                    double shock = Math.Sin(impactProgress * Math.PI);
                    rtP.PairScaleX = 1.0 - 0.04 * shock;
                    rtP.PairScaleY = 1.0 + 0.04 * shock;
                    rtH.PairScaleX = 1.0 - 0.05 * shock;
                    rtH.PairScaleY = 1.0 + 0.05 * shock;
                    _activePairEffects.Add(new PairImpactEffectState(
                        s.SceneId, PairImpactKind.FistSpark,
                        midX + dir * 2.0 * kAvg, floorBottom - 128.0 * kAvg,
                        impactProgress, Intensity: 0.95, Direction: dir));
                }
                else if (beatIdx >= 3)
                {
                    double shakeDecay = Math.Exp(-(t - 0.775) * 4.5);
                    rtP.PairOffsetXRatio = -dir * 0.012 * Math.Sin((t - 0.775) * 38.0) * shakeDecay;
                    rtH.PairOffsetXRatio = dir * 0.014 * Math.Sin((t - 0.775) * 40.0) * shakeDecay;
                    if (beatIdx == 4) TriggerPairSpeech(s, 1, s.Pepe, "Áu! Đau tay quá!", 1.5);
                }
                break;
            }

            case PepeHazenSceneId.C14SecretWhisper:
            {
                if (beatIdx == 1)
                {
                    TriggerPairSpeech(s, 1, s.Pepe, "Suỵt... nghe nè!", 1.5);
                }
                else if (beatIdx == 2)
                {
                    ClearSpeechAndEmotion(rtP);
                    double pop = Math.Sin(Math.Clamp(beatElapsed / 0.23, 0.0, 1.0) * Math.PI);
                    rtH.PairScaleX = 1.0 - 0.06 * pop;
                    rtH.PairScaleY = 1.0 + 0.07 * pop;
                    rtH.PairTiltDegrees = dir * 5.0 * pop;
                }
                break;
            }

            case PepeHazenSceneId.C15DiscoDance:
            {
                double groove = Math.Sin(t * Math.PI * 3.22);
                rtP.PairTiltDegrees = groove * 3.2;
                rtH.PairTiltDegrees = -groove * 3.2;
                if (beatIdx is 2 or 6 or 8)
                {
                    double hop = Math.Sin(Math.Clamp(beatElapsed / 0.31, 0.0, 1.0) * Math.PI);
                    rtP.PairOffsetYRatio = -0.028 * hop;
                    rtH.PairOffsetYRatio = -0.028 * hop;
                }
                rtP.ActiveQuirkEffect = "sparkle";
                rtH.ActiveQuirkEffect = "sparkle";
                break;
            }

            case PepeHazenSceneId.C16SurpriseFlower:
            {
                if (beatIdx == 3 && beatElapsed < 0.85)
                {
                    rtH.EmotionIcon = "heart";
                    rtH.EmotionRemainingSeconds = 0.4;
                }
                break;
            }

            case PepeHazenSceneId.C17BigSneeze:
            {
                if (beatIdx == 0 && t >= 0.45)
                {
                    double build = (t - 0.45) / 0.35;
                    rtP.PairTiltDegrees = -dir * 5.5 * build;
                    rtP.PairOffsetXRatio = Math.Sin(t * 48.0) * 0.008 * build;
                }
                else if (beatIdx is 2 or 3)
                {
                    double gustProgress = Math.Clamp((t - 0.89) / 0.43, 0.0, 1.0);
                    rtH.PairTiltDegrees = dir * 9.0 * Math.Sin(gustProgress * Math.PI);
                    _activePairEffects.Add(new PairImpactEffectState(
                        s.SceneId, PairImpactKind.WindGust,
                        midX + dir * 10.0 * kAvg, floorBottom - 108.0 * kAvg,
                        gustProgress, Intensity: 1.05, Direction: dir));
                    if (beatIdx == 3)
                    {
                        double dustProgress = Math.Clamp(beatElapsed / 0.26, 0.0, 1.0);
                        _activePairEffects.Add(new PairImpactEffectState(
                            s.SceneId, PairImpactKind.DustPuff,
                            hazenCx, floorBottom - 4.0 * kH,
                            dustProgress, Intensity: 0.8, Direction: dir));
                    }
                }
                break;
            }

            case PepeHazenSceneId.C18SillyPhoto:
            {
                if (beatIdx == 2)
                {
                    double flashProgress = Math.Clamp(beatElapsed / 0.22, 0.0, 1.0);
                    _activePairEffects.Add(new PairImpactEffectState(
                        s.SceneId, PairImpactKind.CameraFlash,
                        pepeCx + dir * 48.0 * kP, floorBottom - 144.0 * kP,
                        flashProgress, Intensity: 1.15, Direction: dir));
                }
                break;
            }

            case PepeHazenSceneId.C19DesktopDuel:
            {
                ChoreographC19CombatEffects(
                    s, rtP, rtH, beatIdx, beatElapsed, t, dir, kAvg, kP, kH,
                    pepeCx, hazenCx, midX, floorBottom);
                break;
            }
        }
    }

    private void ChoreographC19CombatEffects(
        PepeHazenPairSession s,
        PetRuntimeState rtP,
        PetRuntimeState rtH,
        int beatIdx,
        double beatElapsed,
        double t,
        double dir,
        double kAvg,
        double kP,
        double kH,
        double pepeCx,
        double hazenCx,
        double midX,
        double floorBottom)
    {
        switch (beatIdx)
        {
            case 2: // Lấy đà
            {
                double dustP = Math.Clamp(beatElapsed / 0.215, 0.0, 1.0);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    pepeCx - dir * 32.0 * kP, floorBottom - 4.0 * kP,
                    dustP, Intensity: 0.85, Direction: -dir));
                break;
            }

            case 3: // Đỡ đấm (Hazen blocks Pepe's punch)
            {
                double p = Math.Clamp(beatElapsed / 0.12, 0.0, 1.0);
                double hitShake = Math.Sin(beatElapsed * 150.0) * (1.0 - p);
                rtP.PairOffsetXRatio = -dir * 0.012 * hitShake;
                rtH.PairOffsetXRatio = dir * 0.016 * hitShake;
                rtH.PairScaleX = 0.94 + 0.06 * p;
                rtH.PairScaleY = 1.06 - 0.06 * p;
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.BlockShockwave,
                    midX + dir * 10.0 * kAvg, floorBottom - 120.0 * kAvg,
                    p, Intensity: 1.0, Direction: dir, Label: "KENG!"));
                break;
            }

            case 6: // Né đòn cao (Hazen swings above ducking Pepe)
            {
                double p = Math.Clamp(beatElapsed / 0.16, 0.0, 1.0);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.WindGust,
                    pepeCx + dir * 4.0 * kP, floorBottom - 142.0 * kP,
                    p, Intensity: 0.85, Direction: -dir));
                break;
            }

            case 7: // Đấm thấp (Hazen lands low hit on Pepe)
            {
                double p = Math.Clamp(beatElapsed / 0.125, 0.0, 1.0);
                double hitShake = Math.Sin(beatElapsed * 165.0) * (1.0 - p);
                rtP.PairOffsetXRatio = -dir * 0.022 * hitShake;
                rtP.PairScaleX = 0.91 + 0.09 * p;
                rtP.PairScaleY = 1.09 - 0.09 * p;
                rtP.PairTiltDegrees = -dir * 7.5 * (1.0 - p * 0.5);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.HitBurst,
                    midX - dir * 12.0 * kAvg, floorBottom - 78.0 * kAvg,
                    p, Intensity: 1.15, Direction: -dir, Label: "BỐP!"));
                break;
            }

            case 8: // Bật lùi
            {
                double p = Math.Clamp(beatElapsed / 0.21, 0.0, 1.0);
                rtP.PairTiltDegrees = -dir * 8.0 * (1.0 - p);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    pepeCx + dir * 20.0 * kP, floorBottom - 4.0 * kP,
                    p, Intensity: 0.95, Direction: dir));
                break;
            }

            case 10: // Bật nhảy
            {
                double p = Math.Clamp(beatElapsed / 0.15, 0.0, 1.0);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    pepeCx, floorBottom - 4.0 * kP,
                    p, Intensity: 0.9, Direction: -dir));
                break;
            }

            case 11: // Đỡ đá bay
            {
                double p = Math.Clamp(beatElapsed / 0.14, 0.0, 1.0);
                double hitShake = Math.Sin(beatElapsed * 160.0) * (1.0 - p);
                rtP.PairOffsetXRatio = -dir * 0.015 * hitShake;
                rtH.PairOffsetXRatio = dir * 0.022 * hitShake;
                rtH.PairScaleX = 0.92 + 0.08 * p;
                rtH.PairScaleY = 1.08 - 0.08 * p;
                rtH.PairTiltDegrees = dir * 6.0 * (1.0 - p * 0.4);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.BlockShockwave,
                    midX + dir * 8.0 * kAvg, floorBottom - 138.0 * kAvg,
                    p, Intensity: 1.28, Direction: dir, Label: "RẦM!"));
                break;
            }

            case 13: // Pepe tiếp đất
            {
                double p = Math.Clamp(beatElapsed / 0.175, 0.0, 1.0);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    pepeCx, floorBottom - 4.0 * kP,
                    p, Intensity: 0.85, Direction: -dir));
                break;
            }

            case 15: // Hazen hồi thủ thế sau khi tiếp đất
            {
                double p = Math.Clamp(beatElapsed / 0.24, 0.0, 1.0);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    hazenCx, floorBottom - 4.0 * kH,
                    p, Intensity: 0.9, Direction: dir));
                break;
            }

            case 16: // Dồn lực
            {
                double charge = Math.Clamp(beatElapsed / 0.40, 0.0, 1.0);
                double quiver = Math.Sin(t * 72.0) * 0.009 * charge;
                rtP.PairOffsetXRatio = quiver;
                rtH.PairOffsetXRatio = -quiver;
                rtP.PairScaleX = 1.0 + 0.035 * charge;
                rtP.PairScaleY = 1.0 - 0.045 * charge;
                rtH.PairScaleX = 1.0 + 0.035 * charge;
                rtH.PairScaleY = 1.0 - 0.045 * charge;
                rtP.ActiveQuirkEffect = "sparkle";
                rtH.ActiveQuirkEffect = "sparkle";
                break;
            }

            case 17: // Đối quyền (210ms dramatic hit-stop + clash explosion!)
            {
                double p = Math.Clamp(beatElapsed / 0.21, 0.0, 1.0);
                double tremor = Math.Sin(beatElapsed * 175.0) * (1.0 - 0.35 * p);
                double squash = Math.Sin(Math.Min(1.0, p * 1.4) * Math.PI);
                rtP.PairOffsetXRatio = -dir * 0.022 * tremor;
                rtH.PairOffsetXRatio = dir * 0.022 * tremor;
                rtP.PairOffsetYRatio = 0.009 * Math.Cos(beatElapsed * 150.0) * (1.0 - p);
                rtH.PairOffsetYRatio = -0.009 * Math.Cos(beatElapsed * 150.0) * (1.0 - p);
                rtP.PairScaleX = 1.0 - 0.07 * squash;
                rtP.PairScaleY = 1.0 + 0.07 * squash;
                rtH.PairScaleX = 1.0 - 0.07 * squash;
                rtH.PairScaleY = 1.0 + 0.07 * squash;
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.ClashExplosion,
                    midX, floorBottom - 114.0 * kAvg,
                    p, Intensity: 1.55, Direction: dir, Label: "ẦM!!"));
                break;
            }

            case 18: // Văng ra
            {
                double p = Math.Clamp(beatElapsed / 0.16, 0.0, 1.0);
                rtP.PairTiltDegrees = -dir * 10.0 * (1.0 - p * 0.3);
                rtH.PairTiltDegrees = dir * 10.0 * (1.0 - p * 0.3);
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    pepeCx + dir * 14.0 * kP, floorBottom - 4.0 * kP,
                    p, Intensity: 1.0, Direction: -dir));
                _activePairEffects.Add(new PairImpactEffectState(
                    s.SceneId, PairImpactKind.DustPuff,
                    hazenCx - dir * 14.0 * kH, floorBottom - 4.0 * kH,
                    p, Intensity: 1.0, Direction: dir));
                break;
            }

            case 19: // Choáng
            {
                if (beatElapsed < 0.25)
                {
                    double landP = beatElapsed / 0.25;
                    _activePairEffects.Add(new PairImpactEffectState(
                        s.SceneId, PairImpactKind.DustPuff,
                        pepeCx, floorBottom - 4.0 * kP,
                        landP, Intensity: 0.9, Direction: -dir));
                    _activePairEffects.Add(new PairImpactEffectState(
                        s.SceneId, PairImpactKind.DustPuff,
                        hazenCx, floorBottom - 4.0 * kH,
                        landP, Intensity: 0.9, Direction: dir));
                }
                double sway = Math.Sin(beatElapsed * 6.5) * Math.Exp(-beatElapsed * 1.4);
                rtP.PairTiltDegrees = sway * 4.5;
                rtH.PairTiltDegrees = -sway * 5.0;
                break;
            }

            case 21: // Bắt tay làm hòa
            {
                if (beatElapsed is >= 0.20 and <= 0.75)
                {
                    rtP.EmotionIcon = "heart";
                    rtP.EmotionRemainingSeconds = 0.35;
                }
                break;
            }
        }
    }
}
