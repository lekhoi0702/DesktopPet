namespace DesktopPet.Core.Models;

public readonly record struct WorkAreaRect(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
}

public readonly record struct WindowPlatformRect(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public long Id { get; init; }
    public long SampleMs { get; init; }
    public bool OccluderOnly { get; init; }
    public double? FrameLeft { get; init; }
    public double? FrameWidth { get; init; }
    public double Origin => FrameLeft ?? Left;
    public double Span => FrameWidth ?? Width;
}

public sealed class LaserPointerState
{
    public bool IsActive { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
}

public enum WindowGesture { None, Sit, Peek, Lounge, Slide, Balance, Yield, Chase, Climb }

public enum RidePose { None, Seated, Sliding, Landing }

public enum PetDestinationKind { None, WindowPerch, SleepBed, BathTub, House, GroundSleep }

public sealed class PetRuntimeState
{
    public int LadderFrame { get; set; }
    public RidePose Pose { get; set; }
    public double RideSquash { get; set; }
    public double RideTilt { get; set; }
    public double RideBounce { get; set; }
    public bool OnRide { get; set; }
    public bool UnderUmbrella { get; set; }
    public Guid? Playmate { get; set; }
    public int PlayDirection { get; set; }
    public double NuzzleSeconds { get; set; }
    public Guid PetId { get; init; }
    public double VelocityX { get; set; }
    public double VelocityY { get; set; }
    public bool FacingRight { get; set; } = true;
    public PetFacingAngle FacingAngle { get; set; } = PetFacingAngle.Front;
    public bool IsDragging { get; set; }
    public bool IsFalling { get; set; }
    public bool IsFlying { get; set; }
    public double FallStartY { get; set; }
    public PetAnimationState AnimationState { get; set; } = PetAnimationState.Idle;
    public int AnimationFrameIndex { get; set; }
    public double AnimationElapsedSeconds { get; set; }
    public double MotionPhaseRadians { get; set; }
    public double HopOffsetY { get; set; }
    public double DynamicTiltDegrees { get; set; }
    public double DragSmoothVelocityX { get; set; }
    public double BlinkTimerSeconds { get; set; } = 3.2;
    public bool IsBlinking { get; set; }
    public double? TargetX { get; set; }
    public double? TargetY { get; set; }
    public double TargetVelocityX { get; set; }
    public double TargetVelocityY { get; set; }
    public double AiNextActionInSeconds { get; set; } = 2.0;
    public double ActionLockRemainingSeconds { get; set; }
    public string? SpeechText { get; set; }
    public double SpeechRemainingSeconds { get; set; }
    public string? EmotionIcon { get; set; }
    public double EmotionRemainingSeconds { get; set; }
    public double StatusReminderCooldownSeconds { get; set; }

    // CR-020: Mochi Stack, Window Perching, Bubble Bath, Cozy Sleep Bed & Species Quirks
    public Guid? StackedOnPetId { get; set; }
    private bool _perched;
    public bool IsPerchedOnWindow
    {
        get => _perched;
        set
        {
            _perched = value;
            if (value) return;
            Support = null;
            PerchWindowLeft = PerchWindowTop = PerchWindowRight = null;
            Gesture = WindowGesture.None;
            GestureSeconds = BalanceSeconds = 0;
        }
    }
    public WindowPlatformRect? Support { get; set; }
    public WindowGesture Gesture { get; set; }
    public double GestureSeconds { get; set; }
    public double BalanceSeconds { get; set; }
    public double PerchAge { get; set; }
    public double DodgeCooldown { get; set; }
    public int ClimbSide { get; set; }
    public bool IsClimbingEdge => ClimbSide != 0;
    public double ClimbProgress { get; set; }
    public double WindowLean { get; set; }
    public double WindowBounce { get; set; }
    public bool SkipInitialLanding { get; set; }
    public double? PerchWindowLeft { get; set; }
    public double? PerchWindowRight { get; set; }
    public double? PerchWindowTop { get; set; }
    public double PerchRemainingSeconds { get; set; }
    public bool IsBathing { get; set; }
    public double BathRemainingSeconds { get; set; }
    public double SleepBedRemainingSeconds { get; set; }
    public string? ActiveQuirkEffect { get; set; }
    public double QuirkRemainingSeconds { get; set; }
    public double NextQuirkInSeconds { get; set; } = 16.0;

    // Smooth walk-to-destination state (prevents any autonomous teleportation!)
    public PetDestinationKind DestinationKind { get; set; }
    public double DestinationX { get; set; }
    public double DestinationY { get; set; }
    public WindowPlatformRect? DestinationWindow { get; set; }
    public double DestinationTimeoutSeconds { get; set; }
    public string? DestinationArrivalSpeech { get; set; }
    public string? DestinationArrivalQuirk { get; set; }
    public double DestinationSleepDuration { get; set; }

    // Parabolic jump-climb arc for ground pets leaping onto nearby windows / ledges
    public bool IsJumpClimbing { get; set; }
    public double JumpStartX { get; set; }
    public double JumpStartY { get; set; }
    public double JumpTargetX { get; set; }
    public double JumpTargetY { get; set; }
    public double JumpElapsedSeconds { get; set; }
    public double JumpDurationSeconds { get; set; }
}

public sealed class BallRuntimeState
{
    public bool IsActive { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double VelocityX { get; set; }
    public double VelocityY { get; set; }
    public double Radius { get; set; } = 10.0;
    public double RemainingSeconds { get; set; }
}

public sealed record AdoptResult(
    bool Succeeded,
    string Code,
    string Message,
    PetEntity? Pet = null,
    bool RequiresPerformanceWarning = false);

public sealed record ArchiveResult(
    bool Succeeded,
    string Code,
    string Message,
    MemorialRecord? Record = null);

public sealed record RemoveResult(
    bool Succeeded,
    string Code,
    string Message);

public sealed record RenameResult(
    bool Succeeded,
    string Code,
    string Message);

public sealed record WardrobeChangeResult(
    bool Succeeded,
    string Code,
    string Message,
    string AppliedOutfitId);

public sealed record CareActionResult(
    bool Succeeded,
    string Code,
    string Message,
    bool Evolved = false,
    GrowthStage? NewStage = null,
    string? SpeechBubble = null);

public sealed record WorldStepSummary(
    int PairInteractionsCount,
    Guid? BallCaughtByPetId,
    bool BallRewardGranted);








