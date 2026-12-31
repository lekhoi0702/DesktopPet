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
    public bool HasSolidWalls { get; init; }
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

public enum PepeHazenSceneId
{
    None = 0,
    C01DoubleMissWave = 1,
    C02LowHighFive = 2,
    C03TryNotToLaugh = 3,
    C04ReversePeekaboo = 4,
    C05OffbeatJump = 5,
    C06PokeAndRun = 6,
    C07NutmegBall = 7,
    C08ShareLastCookie = 8,
    C09SitSuyTogether = 9,
    C10HelpUpFromTrip = 10,
    C11LedgePullUp = 11,
    C12ContagiousYawn = 12,
    BriefWave = 13,
    C13FistBumpTooHard = 14,
    C14SecretWhisper = 15,
    C15DiscoDance = 16,
    C16SurpriseFlower = 17,
    C17BigSneeze = 18,
    C18SillyPhoto = 19,
    C19DesktopDuel = 20
}

public enum PairImpactKind
{
    None = 0,
    BlockShockwave = 1,
    HitBurst = 2,
    ClashExplosion = 3,
    DustPuff = 4,
    FistSpark = 5,
    CameraFlash = 6,
    WindGust = 7
}

public readonly record struct PairImpactEffectState(
    Guid SceneId,
    PairImpactKind Kind,
    double CenterX,
    double CenterY,
    double Progress,
    double Intensity = 1.0,
    double Direction = 1.0,
    string? Label = null);

public enum InteractPropKind
{
    None = 0,
    Ball = 1,
    CookieWhole = 2,
    CookieHalfBig = 3,
    CookieHalfSmall = 4,
    Hanky = 5
}

public readonly record struct InteractPropRenderState(
    Guid SceneId,
    InteractPropKind Kind,
    double CenterX,
    double CenterY,
    double Size,
    double RotationDegrees = 0.0);

public enum PepeSheet
{
    Walk = 0,
    Wall = 1,
    Climb = 2,
    Jump = 3,
    Fall = 4,
    Rest = 5,
    Mood = 6,
    Touch = 7,
    Play = 8,
    Splat = 9
}

public enum PepeActivity
{
    None = 0,
    Trip = 1,
    FallRecover = 2,
    WallSlip = 3,
    Mantle = 4,
    SitRest = 5,
    WakeStretch = 6,
    MirrorSuy = 7,
    BallPlay = 8,
    PetHappy = 9,
    GreetWave = 10,
    SulkMood = 11,
    TongueHunt = 12,
    SnackBreak = 13,
    LandingCelebrate = 14,
    Braking = 15,
    HeadScratch = 16,
    LaughMood = 17,
    CryMood = 18,
    FrogLeap = 19,
    ScreenWallClimb = 20,
    ThrownAir = 21,
    WallSplat = 22,
    FloorSkid = 23
}

public readonly record struct PepePoseSpec(
    PepeSheet Sheet,
    int Frame,
    bool FlipHorizontal,
    double OffsetXRatio = 0.0,
    double OffsetYRatio = 0.0,
    double ExtraTiltDegrees = 0.0,
    double ShadowScaleX = 1.0,
    bool HideShadow = false,
    bool UseBreathing = false,
    double ScaleXOverride = 1.0,
    double ScaleYOverride = 1.0);

public enum HazenPose
{
    Front = 0,
    ThreeQuarter = 1,
    Side = 2,
    Back = 3,
    Smirk = 4,
    Cry = 5,
    Pout = 6,
    Drool = 7,
    Laugh = 8,
    Angry = 9,
    Shock = 10,
    ExhaustedSit = 11,
    WalkA = 12,
    WalkB = 13,
    Run = 14,
    Dragged = 15,
    FallAir = 16,
    SplatWall = 17,
    FallFlat = 18,
    SitLedge = 19,
    Sleep = 20,
    Eat = 21,
    ClimbA = 22,
    ClimbB = 23,
    JumpUp = 24,
    Wave = 25,
    PetBliss = 26
}

public enum HazenSheet
{
    Walk = 0,
    Wall = 1,
    Climb = 2,
    Jump = 3,
    Fall = 4,
    Rest = 5,
    Mood = 6,
    Touch = 7,
    Play = 8,
    Splat = 9
}

public enum HazenActivity
{
    None = 0,
    SmirkMood = 1,
    CryMood = 2,
    PoutMood = 3,
    DroolDaze = 4,
    LaughMood = 5,
    AngryMood = 6,
    ShockMood = 7,
    ExhaustedSit = 8,
    GreetWave = 9,
    PetBliss = 10,
    FallRecover = 11,
    Trip = 12,
    WallSlip = 13,
    Mantle = 14,
    SitRest = 15,
    WakeStretch = 16,
    MirrorSuy = 17,
    BallPlay = 18,
    TongueHunt = 19,
    SnackBreak = 20,
    LandingCelebrate = 21,
    Braking = 22,
    HeadScratch = 23,
    FrogLeap = 24,
    ScreenWallClimb = 25
}

public readonly record struct HazenPoseSpec(
    HazenPose Pose,
    bool FlipHorizontal,
    double OffsetXRatio = 0.0,
    double OffsetYRatio = 0.0,
    double ExtraTiltDegrees = 0.0,
    double ShadowScaleX = 1.0,
    bool HideShadow = false,
    bool UseBreathing = false,
    double ScaleXOverride = 1.0,
    double ScaleYOverride = 1.0,
    int? WalkFrame = null,
    HazenSheet Sheet = HazenSheet.Walk,
    int Frame = 1);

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

    // Detailed Pepe (Ếch Suy) 90-pose motion state
    public PepeActivity PepeAction { get; set; }
    public double PepeActionElapsed { get; set; }
    public double PepeActionDuration { get; set; }
    public double PepeActionCooldown { get; set; } = 1.5;
    public double PepeWalkElapsed { get; set; }
    public double PepeWalkPhase { get; set; }
    public bool PepeWasWalking { get; set; }
    public double PepeDragElapsed { get; set; }
    public double PepeSleepElapsed { get; set; }
    public bool PepeWasSleeping { get; set; }
    public int PepeLastClimbSide { get; set; }
    public double PepeMantleProgress { get; set; }
    public int PepeLastSlipCycle { get; set; }
    public bool PepeWalkingToWallEdge { get; set; }
    public int PepeTargetWallSide { get; set; }
    public double PepeLeapStartX { get; set; }
    public double PepeLeapStartY { get; set; }
    public double PepeLeapTargetX { get; set; }
    public double PepeLeapTargetY { get; set; }
    public double PepeLeapApexHeight { get; set; }
    public int PepeScreenWallSide { get; set; }
    public double PepeScreenWallTargetY { get; set; }
    public bool PepeScreenWallReachedEdge { get; set; }
    public double PepeScreenWallClimbTime { get; set; }
    public double PepeCursorCooldown { get; set; }

    // Detailed Hazen (Trứng Bắc Thảo xanh) 90-pose + 12-walk motion & expression state
    public HazenActivity HazenAction { get; set; }
    public double HazenActionElapsed { get; set; }
    public double HazenActionDuration { get; set; }
    public double HazenActionCooldown { get; set; } = 1.8;
    public double HazenWalkElapsed { get; set; }
    public double HazenWalkPhase { get; set; }
    public bool HazenWasWalking { get; set; }
    public double HazenDragElapsed { get; set; }
    public double HazenSleepElapsed { get; set; }
    public bool HazenWasSleeping { get; set; }
    public int HazenLastClimbSide { get; set; }
    public double HazenMantleProgress { get; set; }
    public int HazenLastSlipCycle { get; set; }
    public bool HazenWalkingToWallEdge { get; set; }
    public int HazenTargetWallSide { get; set; }
    public double HazenLeapStartX { get; set; }
    public double HazenLeapStartY { get; set; }
    public double HazenLeapTargetX { get; set; }
    public double HazenLeapTargetY { get; set; }
    public double HazenLeapApexHeight { get; set; }
    public int HazenScreenWallSide { get; set; }
    public double HazenScreenWallTargetY { get; set; }
    public bool HazenScreenWallReachedEdge { get; set; }
    public double HazenScreenWallClimbTime { get; set; }
    public double HazenCursorCooldown { get; set; }

    // Realistic drag-throw ballistics, wall-splat sticking, two-window ricochet, and floor skid
    public bool IsThrown { get; set; }
    public double ThrowSpinDegrees { get; set; }
    public double ThrowSpinRateDegPerSec { get; set; }
    public int ThrowBounces { get; set; }
    public double FloorContactSeconds { get; set; }
    public double BounceLaunchSpeed { get; set; }
    public double ThrowLandingBlend { get; set; }
    public bool IsWallRebound { get; set; }
    public bool IsWallSplatted { get; set; }
    public int WallSplatSide { get; set; } // -1 = left wall, +1 = right wall
    public double WallSplatElapsed { get; set; }
    public double WallSplatDuration { get; set; }
    public double WallSplatImpactSpeed { get; set; }
    public int WallBounceCount { get; set; }
    public double PreWallVelocityY { get; set; }
    public bool IsFloorSkidding { get; set; }
    public readonly Queue<(double X, double Y, long TickMs)> DragTrail = new(8);

    // Detailed Pepe & Hazen 12-scene pair choreography state
    public Guid? PairSceneId { get; set; }
    public PepeHazenSceneId PairSceneKind { get; set; }
    public string? PairInteractSprite { get; set; }
    public bool? PairFlipHorizontal { get; set; }
    public double PairOffsetXRatio { get; set; }
    public double PairOffsetYRatio { get; set; }
    public double PairTiltDegrees { get; set; }
    public double PairScaleX { get; set; } = 1.0;
    public double PairScaleY { get; set; } = 1.0;
    public bool PairHideShadow { get; set; }
    public bool PairUseOverhangClip { get; set; }
    public double? PairWindowTop { get; set; }
    public PepePoseSpec? PairPepePoseOverride { get; set; }
    public HazenPoseSpec? PairHazenPoseOverride { get; set; }
    public double PairGlanceAfterInterruptSeconds { get; set; }

    // Solid-body pet collision, bump recoil, and jump-dodge (vaulting over peers)
    public bool IsDodgeJumping { get; set; }
    public double DodgeJumpStartX { get; set; }
    public double DodgeJumpStartY { get; set; }
    public double DodgeJumpTargetX { get; set; }
    public double DodgeJumpTargetY { get; set; }
    public double DodgeJumpApexHeight { get; set; }
    public double DodgeJumpElapsed { get; set; }
    public double DodgeJumpDuration { get; set; }
    public double CollisionBumpRemainingSeconds { get; set; }
    public double CollisionBumpVelocityX { get; set; }
    public double CollisionCooldownSeconds { get; set; }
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








