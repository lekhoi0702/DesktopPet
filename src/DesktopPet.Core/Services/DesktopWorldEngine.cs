using DesktopPet.Core.Abstractions;
using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed partial class DesktopWorldEngine
{
    public const double PairInteractionDistancePx = 72.0;
    public const double PairInteractionCooldownSeconds = 30.0;
    public const double GravityPxPerSec2 = 1200.0;
    public const double WalkSpeedPxPerSec = 64.0;
    public const double ChaseSpeedPxPerSec = 160.0;
    public const double StatusReminderCooldownSeconds = 45.0;
    public const double HurtFallThresholdPx = 40.0;
    public const double HurtDurationSeconds = 1.6;
    public const double HouseWidthPx = 96.0;
    public const double HouseHeightPx = 84.0;
    public const double FoodTrayWidthPx = 58.0;
    public const double FoodTrayHeightPx = 40.0;
    public const double BallLauncherWidthPx = 56.0;
    public const double BallLauncherHeightPx = 48.0;
    public const double BathTubWidthPx = 72.0;
    public const double BathTubHeightPx = 56.0;
    public const double SleepBedWidthPx = 80.0;
    public const double SleepBedHeightPx = 50.0;
    public const double BathDurationSeconds = 4.5;
    public const int MaxMochiStackHeight = 4;
    public const double AutoEatSatietyThreshold = 75.0;
    public const double MaxGroundJumpHeightPx = 280.0;
    public const double MaxGroundJumpHorizGapPx = 190.0;

    private static bool CanFly(PetEntity pet) => pet.Stage != GrowthStage.Newborn && CanFly(pet.Species);

    public static bool CanFly(PetSpecies species) =>
        species is PetSpecies.Bird or PetSpecies.Owl or PetSpecies.Dragon;

    private readonly IClock _clock;
    private readonly PetCareService _careService;
    private readonly Random _random;
    private readonly Dictionary<Guid, PetRuntimeState> _runtimes = [];
    private readonly Dictionary<(Guid Low, Guid High), DateTimeOffset> _pairCooldowns = [];
    private readonly Dictionary<Guid, double> _prevCenterX = [];
    private WorkAreaRect _lastWorkArea = new(0, 0, 1920, 1080);

    public BallRuntimeState Ball { get; } = new();
    public LaserPointerState Laser { get; } = new();

    public DesktopWorldEngine(IClock clock, PetCareService careService, Random? random = null)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _careService = careService ?? throw new ArgumentNullException(nameof(careService));
        _random = random ?? new Random();
    }

    public static double GetPetSize(GrowthStage stage) => stage switch
    {
        GrowthStage.Egg => 68.0,
        GrowthStage.Newborn => 56.0,
        GrowthStage.Baby => 86.0,
        GrowthStage.Juvenile => 89.0,
        GrowthStage.Teen => 102.0,
        GrowthStage.Adult or GrowthStage.MiddleAged or GrowthStage.Senior => 122.0,
        _ => 86.0
    };

    public static double GetPetSize(PetSpecies species, GrowthStage stage) =>
        species == PetSpecies.Pepe && stage != GrowthStage.Egg
            ? GetPetSize(GrowthStage.Adult)
            : species == PetSpecies.Hazen && stage != GrowthStage.Egg
                ? 112.0
                : GetPetSize(stage);

    public static double GetPetSize(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);
        return GetPetSize(pet.Species, pet.Stage);
    }

    public PetRuntimeState GetOrCreateRuntime(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);
        if (!_runtimes.TryGetValue(pet.Id, out var runtime))
        {
            runtime = new PetRuntimeState
            {
                PetId = pet.Id,
                FacingRight = _random.Next(2) == 0,
                FacingAngle = PetFacingAngle.Front,
                AiNextActionInSeconds = 1.2 + _random.NextDouble() * 1.8
            };
            _runtimes[pet.Id] = runtime;
        }
        return runtime;
    }

    public void SyncPets(IReadOnlyList<PetEntity> pets, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pets);

        var activeIds = new HashSet<Guid>(pets.Count);
        foreach (var pet in pets)
        {
            activeIds.Add(pet.Id);
            GetOrCreateRuntime(pet);
        }

        foreach (var session in _pairScenes.ToArray())
        {
            if (!activeIds.Contains(session.Pepe.Id) || !activeIds.Contains(session.Hazen.Id))
            {
                EndPairSession(session, completed: false, interruptedBy: null, workArea, null);
            }
        }

        var staleIds = _runtimes.Keys.Where(id => !activeIds.Contains(id)).ToList();
        foreach (var stale in staleIds)
        {
            _runtimes.Remove(stale);
        }

        ClampAllToWorkArea(pets, workArea);
    }

    public void ClampAllToWorkArea(IReadOnlyList<PetEntity> pets, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pets);

        foreach (var pet in pets)
        {
            var size = GetPetSize(pet);
            var maxX = Math.Max(workArea.Left, workArea.Right - size);
            var maxY = Math.Max(workArea.Top, workArea.Bottom - size);
            pet.PositionX = Math.Clamp(pet.PositionX, workArea.Left, maxX);
            pet.PositionY = Math.Clamp(pet.PositionY, workArea.Top, maxY);
        }

        if (Ball.IsActive)
        {
            ClampBall(workArea);
        }
    }

    public void EnsureHousePlaced(PetHouseState house, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(house);
        var maxX = Math.Max(workArea.Left, workArea.Right - HouseWidthPx);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - HouseHeightPx);

        if (house.PositionX < 0 || house.PositionY < 0)
        {
            house.PositionX = Math.Max(workArea.Left, workArea.Right - HouseWidthPx - 28.0);
            house.PositionY = floorY;
        }
        else
        {
            house.PositionX = Math.Clamp(house.PositionX, workArea.Left, maxX);
            house.PositionY = Math.Clamp(house.PositionY, workArea.Top, floorY);
        }
    }

    public void MoveHouse(PetHouseState house, double x, double y, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(house);
        var maxX = Math.Max(workArea.Left, workArea.Right - HouseWidthPx);
        var maxY = Math.Max(workArea.Top, workArea.Bottom - HouseHeightPx);
        house.PositionX = Math.Clamp(x, workArea.Left, maxX);
        house.PositionY = Math.Clamp(y, workArea.Top, maxY);
    }

    public bool SendPetToHouse(PetEntity pet, PetHouseState house)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(house);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || !house.IsVisible)
        {
            return false;
        }

        pet.IsInHouse = true;
        InterruptPairScene(pet, _lastWorkArea);
        var rt = GetOrCreateRuntime(pet);
        ClearDestination(rt);
        rt.IsDragging = false;
        rt.IsFalling = false;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.AnimationState = PetAnimationState.Sleep;
        rt.FacingAngle = PetFacingAngle.Front;
        pet.PositionX = house.PositionX + Math.Max(0, (HouseWidthPx - GetPetSize(pet)) / 2.0);
        pet.PositionY = house.PositionY + Math.Max(0, HouseHeightPx - GetPetSize(pet));
        TriggerSpeech(pet.Id, "Vào nhà nghỉ ấm quá~", "heart", 2.5);
        return true;
    }

    public int CallPetsFromHouse(IReadOnlyList<PetEntity> pets, PetHouseState house, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pets);
        ArgumentNullException.ThrowIfNull(house);

        int count = 0;
        foreach (var pet in pets)
        {
            if (!pet.IsInHouse) continue;
            pet.IsInHouse = false;
            var size = GetPetSize(pet);
            var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
            var spawnX = house.PositionX - size * 0.4 - count * 42.0;
            if (spawnX < workArea.Left + 8)
            {
                spawnX = house.PositionX + HouseWidthPx + 8 + count * 30.0;
            }
            pet.PositionX = Math.Clamp(spawnX, workArea.Left, Math.Max(workArea.Left, workArea.Right - size));
            var doorY = Math.Clamp(house.PositionY + Math.Max(0, HouseHeightPx - size), workArea.Top, floorY);
            pet.PositionY = doorY;

            var rt = GetOrCreateRuntime(pet);
            ClearDestination(rt);
            rt.VelocityX = 0;
            rt.VelocityY = 0;
            if (doorY < floorY - 1.0)
            {
                rt.IsFalling = true;
                rt.FallStartY = floorY;
            }
            else
            {
                rt.IsFalling = false;
            }
            TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.5, PetFacingAngle.Front);
            TriggerSpeech(pet.Id, "Chào ngày mới! ♥", "heart", 2.8);
            count++;
        }

        return count;
    }

    public void EnsureFoodTrayPlaced(PetFoodTrayState tray, PetHouseState house, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(tray);
        var maxX = Math.Max(workArea.Left, workArea.Right - FoodTrayWidthPx);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - FoodTrayHeightPx);

        if (tray.PositionX < 0 || tray.PositionY < 0)
        {
            var defaultX = house.PositionX >= 0
                ? house.PositionX - FoodTrayWidthPx - 14.0
                : workArea.Right - HouseWidthPx - FoodTrayWidthPx - 44.0;
            tray.PositionX = Math.Clamp(defaultX, workArea.Left, maxX);
            tray.PositionY = floorY;
        }
        else
        {
            tray.PositionX = Math.Clamp(tray.PositionX, workArea.Left, maxX);
            tray.PositionY = Math.Clamp(tray.PositionY, workArea.Top, floorY);
        }
    }

    public void MoveFoodTray(PetFoodTrayState tray, double x, double y, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(tray);
        var maxX = Math.Max(workArea.Left, workArea.Right - FoodTrayWidthPx);
        var maxY = Math.Max(workArea.Top, workArea.Bottom - FoodTrayHeightPx);
        tray.PositionX = Math.Clamp(x, workArea.Left, maxX);
        tray.PositionY = Math.Clamp(y, workArea.Top, maxY);
    }

    public void RefillFoodTray(PetFoodTrayState tray, FoodType foodType)
    {
        ArgumentNullException.ThrowIfNull(tray);
        tray.FoodType = foodType;
        tray.ServingsRemaining = PetFoodTrayState.MaxServings;
    }

    public void EmptyFoodTray(PetFoodTrayState tray)
    {
        ArgumentNullException.ThrowIfNull(tray);
        tray.ServingsRemaining = 0;
    }

    public void EnsureBallLauncherPlaced(
        PetBallLauncherState launcher,
        PetFoodTrayState tray,
        PetHouseState house,
        WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(tray);
        ArgumentNullException.ThrowIfNull(house);

        var maxX = Math.Max(workArea.Left, workArea.Right - BallLauncherWidthPx);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - BallLauncherHeightPx);

        if (launcher.PositionX < 0 || launcher.PositionY < 0)
        {
            var anchorX = tray.PositionX >= 0
                ? tray.PositionX - BallLauncherWidthPx - 14.0
                : house.PositionX >= 0
                    ? house.PositionX - FoodTrayWidthPx - BallLauncherWidthPx - 28.0
                    : workArea.Right - HouseWidthPx - FoodTrayWidthPx - BallLauncherWidthPx - 58.0;
            launcher.PositionX = Math.Clamp(anchorX, workArea.Left, maxX);
            launcher.PositionY = floorY;
        }
        else
        {
            launcher.PositionX = Math.Clamp(launcher.PositionX, workArea.Left, maxX);
            launcher.PositionY = Math.Clamp(launcher.PositionY, workArea.Top, floorY);
        }
    }

    public void MoveBallLauncher(PetBallLauncherState launcher, double x, double y, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        var maxX = Math.Max(workArea.Left, workArea.Right - BallLauncherWidthPx);
        var maxY = Math.Max(workArea.Top, workArea.Bottom - BallLauncherHeightPx);
        launcher.PositionX = Math.Clamp(x, workArea.Left, maxX);
        launcher.PositionY = Math.Clamp(y, workArea.Top, maxY);
    }

    public static bool IsBallLauncherFacingRight(PetBallLauncherState launcher, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        var centerX = launcher.PositionX + BallLauncherWidthPx / 2.0;
        var midX = workArea.Left + workArea.Width / 2.0;
        return centerX < midX;
    }

    public void FireBallFromLauncher(PetBallLauncherState launcher, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        var facingRight = IsBallLauncherFacingRight(launcher, workArea);
        var dir = facingRight ? 1.0 : -1.0;

        // Launch right out of the angled barrel muzzle into a lively high arc across the desktop
        var muzzleX = facingRight
            ? launcher.PositionX + BallLauncherWidthPx * 0.84
            : launcher.PositionX + BallLauncherWidthPx * 0.16;
        var muzzleY = launcher.PositionY + BallLauncherHeightPx * 0.24;

        var vx = dir * (280.0 + _random.NextDouble() * 140.0);
        var vy = -(380.0 + _random.NextDouble() * 110.0);

        ThrowBall(workArea, startX: muzzleX, startY: muzzleY, velocityX: vx, velocityY: vy);
    }

    public void EnsureBathTubPlaced(PetBathTubState bathTub, PetSleepBedState sleepBed, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(bathTub);
        ArgumentNullException.ThrowIfNull(sleepBed);
        var maxX = Math.Max(workArea.Left, workArea.Right - BathTubWidthPx);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - BathTubHeightPx);

        if (bathTub.PositionX < 0 || bathTub.PositionY < 0)
        {
            var anchorX = sleepBed.PositionX >= 0
                ? sleepBed.PositionX + SleepBedWidthPx + 14.0
                : workArea.Left + SleepBedWidthPx + 42.0;
            bathTub.PositionX = Math.Clamp(anchorX, workArea.Left, maxX);
            bathTub.PositionY = floorY;
        }
        else
        {
            bathTub.PositionX = Math.Clamp(bathTub.PositionX, workArea.Left, maxX);
            bathTub.PositionY = Math.Clamp(bathTub.PositionY, workArea.Top, floorY);
        }
    }

    public void MoveBathTub(PetBathTubState bathTub, double x, double y, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(bathTub);
        var maxX = Math.Max(workArea.Left, workArea.Right - BathTubWidthPx);
        var maxY = Math.Max(workArea.Top, workArea.Bottom - BathTubHeightPx);
        bathTub.PositionX = Math.Clamp(x, workArea.Left, maxX);
        bathTub.PositionY = Math.Clamp(y, workArea.Top, maxY);
    }

    public bool StartPetBath(PetEntity pet, PetBathTubState bathTub)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(bathTub);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || !bathTub.IsVisible)
        {
            return false;
        }

        pet.IsInHouse = false;
        pet.IsOnSleepBed = false;
        InterruptPairScene(pet, _lastWorkArea);
        var rt = GetOrCreateRuntime(pet);
        ClearDestination(rt);
        rt.IsDragging = false;
        rt.IsFalling = false;
        rt.IsPerchedOnWindow = false;
        rt.StackedOnPetId = null;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.TargetVelocityX = 0;
        rt.TargetVelocityY = 0;
        rt.HopOffsetY = 0;
        rt.IsBathing = true;
        rt.BathRemainingSeconds = BathDurationSeconds;
        rt.ActiveQuirkEffect = "bubbles";
        rt.QuirkRemainingSeconds = BathDurationSeconds;
        rt.AnimationState = PetAnimationState.Happy;
        rt.FacingAngle = PetFacingAngle.Front;

        var size = GetPetSize(pet);
        pet.PositionX = bathTub.PositionX + (BathTubWidthPx - size) / 2.0;
        pet.PositionY = bathTub.PositionY + BathTubHeightPx - size - 8.0;

        var reward = _careService.ApplyBathReward(pet);
        TriggerSpeech(pet.Id, reward.SpeechBubble ?? "Tắm bong bóng sảng khoái quá!", reward.Evolved ? "sparkle" : "heart", 3.2);
        return true;
    }

    public bool SplashBathTub(IReadOnlyList<PetEntity> pets, PetBathTubState bathTub)
    {
        ArgumentNullException.ThrowIfNull(pets);
        ArgumentNullException.ThrowIfNull(bathTub);
        if (!bathTub.IsVisible) return false;

        var tubCenterX = bathTub.PositionX + BathTubWidthPx / 2.0;
        var candidate = pets
            .Where(p => p.IsAlive && p.Stage != GrowthStage.Egg && !p.IsInHouse)
            .OrderBy(p => Math.Abs((p.PositionX + GetPetSize(p) / 2.0) - tubCenterX))
            .FirstOrDefault();

        if (candidate is null) return false;
        return StartPetBath(candidate, bathTub);
    }

    public void EnsureSleepBedPlaced(PetSleepBedState sleepBed, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(sleepBed);
        var maxX = Math.Max(workArea.Left, workArea.Right - SleepBedWidthPx);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - SleepBedHeightPx);

        if (sleepBed.PositionX < 0 || sleepBed.PositionY < 0)
        {
            sleepBed.PositionX = Math.Clamp(workArea.Left + 28.0, workArea.Left, maxX);
            sleepBed.PositionY = floorY;
        }
        else
        {
            sleepBed.PositionX = Math.Clamp(sleepBed.PositionX, workArea.Left, maxX);
            sleepBed.PositionY = Math.Clamp(sleepBed.PositionY, workArea.Top, floorY);
        }
    }

    public void MoveSleepBed(PetSleepBedState sleepBed, double x, double y, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(sleepBed);
        var maxX = Math.Max(workArea.Left, workArea.Right - SleepBedWidthPx);
        var maxY = Math.Max(workArea.Top, workArea.Bottom - SleepBedHeightPx);
        sleepBed.PositionX = Math.Clamp(x, workArea.Left, maxX);
        sleepBed.PositionY = Math.Clamp(y, workArea.Top, maxY);
    }

    public bool SendPetToSleepBed(PetEntity pet, PetSleepBedState sleepBed)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(sleepBed);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || !sleepBed.IsVisible)
        {
            return false;
        }

        pet.IsInHouse = false;
        pet.IsOnSleepBed = true;
        InterruptPairScene(pet, _lastWorkArea);
        var rt = GetOrCreateRuntime(pet);
        ClearDestination(rt);
        rt.IsDragging = false;
        rt.IsFalling = false;
        rt.IsBathing = false;
        rt.IsPerchedOnWindow = false;
        rt.StackedOnPetId = null;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.TargetVelocityX = 0;
        rt.TargetVelocityY = 0;
        rt.HopOffsetY = 0;
        rt.SleepBedRemainingSeconds = 18.0 + _random.NextDouble() * 16.0;
        rt.AnimationState = PetAnimationState.Sleep;
        rt.ActiveQuirkEffect = "zzz";
        rt.QuirkRemainingSeconds = rt.SleepBedRemainingSeconds;
        rt.FacingAngle = PetFacingAngle.Front;

        var size = GetPetSize(pet);
        pet.PositionX = sleepBed.PositionX + (SleepBedWidthPx - size) / 2.0;
        pet.PositionY = sleepBed.PositionY + SleepBedHeightPx - size - 4.0;
        TriggerSpeech(pet.Id, "Nệm êm quá... khò khò~", "heart", 2.8);
        return true;
    }

    public int WakePetsFromBed(IReadOnlyList<PetEntity> pets, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pets);
        int woken = 0;
        foreach (var pet in pets)
        {
            if (!pet.IsOnSleepBed) continue;
            pet.IsOnSleepBed = false;
            var rt = GetOrCreateRuntime(pet);
            rt.SleepBedRemainingSeconds = 0;
            if (rt.ActiveQuirkEffect == "zzz")
            {
                rt.ActiveQuirkEffect = null;
                rt.QuirkRemainingSeconds = 0;
            }
            var size = GetPetSize(pet);
            var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
            if (pet.PositionY < floorY - 1.0)
            {
                rt.IsFalling = true;
                rt.FallStartY = floorY;
            }
            else
            {
                pet.PositionY = floorY;
            }
            TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.3, PetFacingAngle.Front);
            TriggerSpeech(pet.Id, "Ngủ ngon quá! Chơi tiếp nào~", "heart", 2.5);
            woken++;
        }
        return woken;
    }

    public void SetLaserActive(bool active)
    {
        Laser.IsActive = active;
        if (active)
        {
            foreach (var session in _pairScenes.ToArray())
            {
                EndPairSession(session, completed: false, interruptedBy: null, _lastWorkArea, null);
            }
        }
    }

    public void UpdateLaserPosition(double x, double y)
    {
        Laser.X = x;
        Laser.Y = y;
    }

    public bool TryStackPetOnHost(PetEntity rider, PetEntity host, IReadOnlyList<PetEntity> allPets)
    {
        ArgumentNullException.ThrowIfNull(rider);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(allPets);

        if (Reserved(host) || Reserved(rider) || rider.Id == host.Id || !rider.IsAlive || !host.IsAlive ||
            rider.Stage == GrowthStage.Egg || host.Stage == GrowthStage.Egg ||
            rider.IsSick || host.IsSick || host.IsInHouse)
        {
            return false;
        }

        // Climb to the current top of the host's Mochi stack so dropping onto any member stacks cleanly on top!
        var topHost = host;
        var visited = new HashSet<Guid> { rider.Id };
        while (true)
        {
            if (!visited.Add(topHost.Id)) return false;
            var child = allPets.FirstOrDefault(p =>
                p.Id != rider.Id &&
                p.IsAlive &&
                _runtimes.TryGetValue(p.Id, out var cRt) &&
                cRt.StackedOnPetId == topHost.Id);
            if (child is null) break;
            topHost = child;
        }

        // Enforce maximum stack height (CR-020)
        var currentDepth = GetStackDepth(topHost.Id);
        if (currentDepth >= MaxMochiStackHeight)
        {
            return false;
        }

        var baseRt = GetOrCreateRuntime(topHost);
        if (baseRt.IsClimbingEdge || baseRt.IsJumpClimbing ||
            (baseRt.IsPerchedOnWindow || baseRt.StackedOnPetId.HasValue) &&
            topHost.PositionY + GetPetSize(topHost) * GetStackCrownRatio(topHost, baseRt.AnimationState)
                < GetPetSize(rider) * GetStackFootRatio(rider)) return false;
        if (baseRt.IsPerchedOnWindow) ClearDestination(baseRt);

        rider.IsInHouse = false;
        rider.IsOnSleepBed = false;
        var rt = GetOrCreateRuntime(rider);
        ClearDestination(rt);
        rt.IsDragging = false;
        rt.IsFalling = false;
        rt.IsBathing = false;
        rt.IsPerchedOnWindow = false;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.TargetVelocityX = 0;
        rt.TargetVelocityY = 0;
        rt.StackedOnPetId = topHost.Id;
        rt.AnimationState = PetAnimationState.Happy;
        rt.ActionLockRemainingSeconds = 1.4;
        rt.FacingAngle = PetFacingAngle.Front;

        SyncStackedPosition(rider, rt, topHost);

        var r1 = _careService.ApplyStackReward(rider);
        _careService.ApplyStackReward(topHost);
        TriggerSpeech(rider.Id, r1.SpeechBubble ?? "Tháp Mochi! ♥", r1.Evolved ? "sparkle" : "heart", 2.8);
        TriggerSpeech(topHost.Id, $"Cõng {rider.Name} đi chơi~", "heart", 2.4);
        return true;
    }

    public void UnstackPetAndChildren(Guid petId, IReadOnlyList<PetEntity> allPets, WorkAreaRect workArea)
    {
        if (_runtimes.TryGetValue(petId, out var rt))
        {
            rt.StackedOnPetId = null;
        }

        foreach (var other in allPets)
        {
            if (_runtimes.TryGetValue(other.Id, out var otherRt) && otherRt.StackedOnPetId == petId)
            {
                otherRt.StackedOnPetId = null;
                var size = GetPetSize(other);
                var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
                if (other.PositionY < floorY - 0.5)
                {
                    otherRt.IsFalling = true;
                    // Gentle hop off without fall-hurt penalty
                    otherRt.FallStartY = floorY;
                }
                UnstackPetAndChildren(other.Id, allPets, workArea);
            }
        }
    }

    private int GetStackDepth(Guid petId)
    {
        int depth = 1;
        var curr = petId;
        var guard = 0;
        while (guard++ < 10 && _runtimes.TryGetValue(curr, out var rt) && rt.StackedOnPetId.HasValue)
        {
            curr = rt.StackedOnPetId.Value;
            depth++;
        }
        return depth;
    }

    public static double GetStackFootRatio(PetEntity rider)
    {
        ArgumentNullException.ThrowIfNull(rider);
        if (HasActiveSupportedOutfit(rider))
        {
            return 0.985;
        }

        return rider.Stage is GrowthStage.Baby or GrowthStage.Adult ? 0.95 : 0.99;
    }

    public static double GetStackCrownRatio(PetEntity host, PetAnimationState hostState = PetAnimationState.Idle)
    {
        ArgumentNullException.ThrowIfNull(host);

        if (HasActiveSupportedOutfit(host))
        {
            return !OutfitCatalog.IsDefault(host.OutfitId) && host.Stage == GrowthStage.Newborn
                ? 0.24
                : 0.06;
        }

        var standingCrown = host.Stage switch
        {
            GrowthStage.Newborn => 0.24,
            GrowthStage.Baby => host.Species switch
            {
                PetSpecies.Owl or PetSpecies.Frog or PetSpecies.RedPanda or PetSpecies.Pepe or PetSpecies.Hazen => 0.28,
                PetSpecies.Otter or PetSpecies.Bird => 0.31,
                PetSpecies.Cat or PetSpecies.Axolotl => 0.35,
                PetSpecies.Dog or PetSpecies.Bunny or PetSpecies.Fox or PetSpecies.Slime => 0.40,
                PetSpecies.Dragon or PetSpecies.Panda or PetSpecies.Capybara => 0.47,
                PetSpecies.Penguin => 0.51,
                _ => 0.36
            },
            GrowthStage.Juvenile => 0.07,
            GrowthStage.Teen => 0.05,
            GrowthStage.Adult => 0.09,
            GrowthStage.MiddleAged => 0.06,
            GrowthStage.Senior => 0.06,
            _ => 0.20
        };

        if (hostState == PetAnimationState.Sleep)
        {
            return host.Stage switch
            {
                GrowthStage.Newborn => Math.Min(0.42, standingCrown + 0.10),
                GrowthStage.Baby => Math.Min(0.58, standingCrown + 0.08),
                _ => Math.Min(0.38, standingCrown + 0.18)
            };
        }

        return standingCrown;
    }

    private static bool HasActiveSupportedOutfit(PetEntity pet)
    {
        var normalized = OutfitCatalog.NormalizeId(pet.OutfitId);
        return OutfitCatalog.IsSupported(normalized, pet.Species, pet.Stage) ||
               OutfitCatalog.IsSupported(OutfitCatalog.DefaultOutfitId, pet.Species, pet.Stage);
    }

    private void SyncStackedPosition(PetEntity rider, PetRuntimeState riderRt, PetEntity host)
    {
        var hostSize = GetPetSize(host);
        var riderSize = GetPetSize(rider);
        var hostRt = GetOrCreateRuntime(host);
        var hostSeatY = host.PositionY + hostSize * GetStackCrownRatio(host, hostRt.AnimationState);
        var riderFootY = riderSize * GetStackFootRatio(rider);
        rider.PositionX = host.PositionX + (hostSize - riderSize) / 2.0;
        rider.PositionY = Math.Max(0, hostSeatY - riderFootY);
        riderRt.FacingRight = hostRt.FacingRight;
        if (hostRt.Gesture == WindowGesture.Balance || hostRt.StackedOnPetId.HasValue)
            riderRt.DynamicTiltDegrees = hostRt.Gesture == WindowGesture.Balance
                ? hostRt.WindowLean * hostRt.BalanceSeconds / .28 : hostRt.DynamicTiltDegrees;
        riderRt.HopOffsetY = hostRt.HopOffsetY * 1.12;
        if (riderRt.ActionLockRemainingSeconds <= 0)
        {
            riderRt.AnimationState = hostRt.AnimationState == PetAnimationState.Sleep
                ? PetAnimationState.Sleep
                : PetAnimationState.Idle;
        }
    }

    public void TriggerSpeciesQuirk(PetEntity pet, PetRuntimeState rt)
    {
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick || pet.IsInHouse || pet.IsOnSleepBed || rt.IsBathing)
        {
            return;
        }

        if (pet.Stage == GrowthStage.Newborn)
        {
            TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.5, PetFacingAngle.Front);
            TriggerSpeech(pet.Id, "Ưm… ôm mình nhé!", "heart", 2);
            return;
        }

        switch (pet.Species)
        {
            case PetSpecies.Dragon:
                rt.ActiveQuirkEffect = "fire";
                rt.QuirkRemainingSeconds = 2.6;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 2.2, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Khè lửa nhỏ~", "sparkle", 2.6);
                break;

            case PetSpecies.Capybara:
                rt.ActiveQuirkEffect = "zen";
                rt.QuirkRemainingSeconds = 4.0;
                TriggerActionAnimation(pet.Id, PetAnimationState.Sleep, 3.8, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Thiền chill quá~", "heart", 3.0);
                break;

            case PetSpecies.Bird:
                rt.ActiveQuirkEffect = "flight";
                rt.QuirkRemainingSeconds = 2.8;
                rt.AnimationState = PetAnimationState.Walk;
                rt.ActionLockRemainingSeconds = 2.6;
                TriggerSpeech(pet.Id, "Bay một vòng nào~", "sparkle", 2.6);
                break;

            case PetSpecies.Penguin:
                rt.ActiveQuirkEffect = "slide";
                rt.QuirkRemainingSeconds = 2.2;
                rt.TargetVelocityX = (rt.FacingRight ? 1.0 : -1.0) * WalkSpeedPxPerSec * 2.0;
                rt.TargetVelocityY = 0;
                TriggerSpeech(pet.Id, "Trượt tuyết vèo vèo~", "sparkle", 2.4);
                break;

            case PetSpecies.Slime:
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.2;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.8, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Boing boing~", "sparkle", 2.2);
                break;

            case PetSpecies.Panda:
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.5;
                TriggerActionAnimation(pet.Id, PetAnimationState.Eat, 2.2, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Nhai trúc rộp rộp~", "heart", 2.5);
                break;

            case PetSpecies.Dog:
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.2;
                rt.TargetVelocityX = (rt.FacingRight ? 1.0 : -1.0) * WalkSpeedPxPerSec * 1.9;
                TriggerSpeech(pet.Id, "Gâu! Chạy vui quá!", "heart", 2.4);
                break;

            case PetSpecies.Bunny:
                rt.ActiveQuirkEffect = "flight";
                rt.QuirkRemainingSeconds = 1.8;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.6, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Nhảy cao tít~", "sparkle", 2.2);
                break;

            case PetSpecies.Fox:
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.2;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.8, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Nhảy múa nào~", "heart", 2.4);
                break;

            case PetSpecies.Otter:
                rt.ActiveQuirkEffect = "bubbles";
                rt.QuirkRemainingSeconds = 2.4;
                rt.TargetVelocityX = (rt.FacingRight ? 1.0 : -1.0) * WalkSpeedPxPerSec * 1.7;
                rt.TargetVelocityY = 0;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.8, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Tung hứng vỏ sò nè~", "heart", 2.5);
                break;

            case PetSpecies.RedPanda:
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.4;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 2.0, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Giơ tay hù nè~", "heart", 2.5);
                break;

            case PetSpecies.Frog:
                rt.ActiveQuirkEffect = "flight";
                rt.QuirkRemainingSeconds = 2.0;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.8, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Ộp ộp! Nhảy cao nào~", "sparkle", 2.4);
                break;

            case PetSpecies.Axolotl:
                rt.ActiveQuirkEffect = "bubbles";
                rt.QuirkRemainingSeconds = 2.6;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 2.0, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Thổi bong bóng lấp lánh~", "sparkle", 2.6);
                break;

            case PetSpecies.Owl:
                rt.ActiveQuirkEffect = "flight";
                rt.QuirkRemainingSeconds = 2.6;
                rt.AnimationState = PetAnimationState.Walk;
                rt.ActionLockRemainingSeconds = 2.4;
                TriggerSpeech(pet.Id, "Hú hú~ bay một vòng nào!", "sparkle", 2.6);
                break;

            case PetSpecies.Pepe:
                rt.ActiveQuirkEffect = "tears";
                rt.QuirkRemainingSeconds = 2.8;
                rt.TargetVelocityX = 0;
                rt.TargetVelocityY = 0;
                TriggerActionAnimation(pet.Id, PetAnimationState.Idle, 2.0, PetFacingAngle.Front);
                StartPepeActivityInternal(pet, rt, PepeActivity.MirrorSuy, 2.8, quirkEffect: "tears");
                var pepeLine = _random.Next(4) switch
                {
                    0 => "Soi gương xong lại thấy suy...",
                    1 => "Đứng nhìn xa xăm một chút...",
                    2 => "Thở dài... buồn ngang xương~",
                    _ => "Mưa rơi hay là nước mắt mình..."
                };
                TriggerSpeech(pet.Id, pepeLine, null, 2.6);
                break;

            case PetSpecies.Hazen:
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.8;
                rt.TargetVelocityX = 0;
                rt.TargetVelocityY = 0;
                TriggerActionAnimation(pet.Id, PetAnimationState.Idle, 2.2, PetFacingAngle.Front);
                var hazenQuirk = _random.Next(5) switch
                {
                    0 => (HazenActivity.MirrorSuy, "Soi gương xong tự nhiên thấy suy...", "tears"),
                    1 => (HazenActivity.DroolDaze, "Ủa... nãy trứng tính làm gì ấy nhỉ...", "sparkle"),
                    2 => (HazenActivity.SmirkMood, "Heh... nhìn trứng làm chi 😏", "sparkle"),
                    3 => (HazenActivity.LaughMood, "HÁ HÁ HÁ!! Tự dưng thấy mắc cười!!", "sparkle"),
                    _ => (HazenActivity.ExhaustedSit, "Hết pin rồi... cho trứng ngồi thở xíu...", "sparkle")
                };
                rt.ActiveQuirkEffect = hazenQuirk.Item3;
                StartHazenActivityInternal(pet, rt, hazenQuirk.Item1, 2.8, hazenQuirk.Item2, null, hazenQuirk.Item3);
                break;

            default: // Cat
                rt.ActiveQuirkEffect = "sparkle";
                rt.QuirkRemainingSeconds = 2.2;
                TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.8, PetFacingAngle.Front);
                TriggerSpeech(pet.Id, "Meow~ rình bắt!", "heart", 2.4);
                break;
        }
    }

    private static void ClearDestination(PetRuntimeState rt)
    {
        if (rt.IsClimbingEdge) rt.Gesture = WindowGesture.None;
        rt.ClimbSide = 0;
        rt.PepeMantleProgress = 0;
        rt.PepeWalkingToWallEdge = false;
        rt.PepeTargetWallSide = 0;
        rt.HazenMantleProgress = 0;
        rt.HazenWalkingToWallEdge = false;
        rt.HazenTargetWallSide = 0;
        rt.DestinationKind = PetDestinationKind.None;
        rt.DestinationWindow = null;
        rt.DestinationTimeoutSeconds = 0;
        rt.DestinationArrivalSpeech = null;
        rt.DestinationArrivalQuirk = null;
        rt.DestinationSleepDuration = 0;
        rt.IsJumpClimbing = false;
    }

    private void StartJumpClimb(PetEntity pet, PetRuntimeState rt, double targetX, double targetY)
    {
        var rise = Math.Max(0.0, pet.PositionY - targetY);
        var horiz = Math.Abs(targetX - pet.PositionX);
        rt.IsPerchedOnWindow = false;
        rt.IsJumpClimbing = true;
        rt.JumpStartX = pet.PositionX;
        rt.JumpStartY = pet.PositionY;
        rt.JumpTargetX = targetX;
        rt.JumpTargetY = targetY;
        rt.JumpElapsedSeconds = 0;
        rt.JumpDurationSeconds = Math.Clamp(0.48 + (rise + horiz * 0.5) / 560.0, 0.48, 0.95);
        rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
        if (Math.Abs(targetX - pet.PositionX) > 2.0)
            rt.FacingRight = targetX >= pet.PositionX;
        rt.AnimationState = PetAnimationState.Walk;
    }

    private void WalkPetToGroundSleep(
        PetEntity pet,
        PetRuntimeState rt,
        double floorY,
        double sleepSeconds,
        string? speech = null,
        string? quirk = null)
    {
        if (pet.PositionY >= floorY - 2.0)
        {
            ClearDestination(rt);
            rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
            rt.FacingAngle = PetFacingAngle.Front;
            rt.AnimationState = PetAnimationState.Sleep;
            rt.AiNextActionInSeconds = sleepSeconds;
            if (!string.IsNullOrWhiteSpace(quirk))
            {
                rt.ActiveQuirkEffect = quirk;
                rt.QuirkRemainingSeconds = sleepSeconds;
            }
            if (!string.IsNullOrWhiteSpace(speech) || !string.IsNullOrWhiteSpace(quirk))
            {
                TriggerActionAnimation(pet.Id, PetAnimationState.Sleep, sleepSeconds, PetFacingAngle.Front);
                if (!string.IsNullOrWhiteSpace(speech))
                    TriggerSpeech(pet.Id, speech, quirk == "zen" ? "heart" : null, Math.Min(3.0, sleepSeconds));
            }
            return;
        }

        ClearDestination(rt);
        rt.DestinationKind = PetDestinationKind.GroundSleep;
        rt.DestinationX = pet.PositionX;
        rt.DestinationY = floorY;
        rt.DestinationWindow = null;
        rt.DestinationTimeoutSeconds = 18.0;
        rt.DestinationSleepDuration = sleepSeconds;
        rt.DestinationArrivalSpeech = speech;
        rt.DestinationArrivalQuirk = quirk;

        // Ground pets perched up high hop down gently to the floor first; flying pets fly smoothly down!
        if (!CanFly(pet) && (rt.IsPerchedOnWindow || pet.PositionY < floorY - 46.0))
        {
            rt.IsPerchedOnWindow = false;
            rt.IsFalling = true;
            rt.FallStartY = floorY; // soft jump down to sleep on the ground
            rt.VelocityY = 0;
        }
    }

    private WindowPlatformRect? FindReachableWindowFrom(
        PetEntity pet,
        IReadOnlyList<WindowPlatformRect> openWindows,
        WorkAreaRect workArea,
        double floorY,
        WindowPlatformRect? currentLedge)
    {
        var size = GetPetSize(pet);
        var petCx = pet.PositionX + size / 2.0;
        var candidates = new List<WindowPlatformRect>();
        foreach (var w in openWindows)
        {
            if (w.Width < size + 16 || w.Top < workArea.Top + size + 16 || w.Top > floorY - 40)
                continue;
            if (currentLedge.HasValue && SameFrame(w, currentLedge.Value))
                continue;

            if (CanFly(pet))
            {
                candidates.Add(w);
                continue;
            }

            var targetY = GetWindowPerchY(pet, w.Top, workArea, floorY);
            var startY = currentLedge.HasValue
                ? GetWindowPerchY(pet, currentLedge.Value.Top, workArea, floorY)
                : floorY;
            var rise = startY - targetY;
            var maxJumpHeight = pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? 420.0 : MaxGroundJumpHeightPx;
            if (rise > maxJumpHeight || rise < -maxJumpHeight) continue;

            if (currentLedge.HasValue)
            {
                if (CanReachFrom(pet, currentLedge.Value, w)) candidates.Add(w);
            }
            else
            {
                // Ground pet leaping from floor onto a nearby low window
                var maxHoriz = pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? 680.0 : 460.0;
                var nearestX = Math.Clamp(petCx, w.Left + size / 2.0, w.Right - size / 2.0);
                if (rise > 0 && Math.Abs(petCx - nearestX) <= maxHoriz)
                    candidates.Add(w);
            }
        }

        if (candidates.Count == 0) return null;
        return candidates.MinBy(w => Math.Abs(w.Top - (currentLedge?.Top ?? floorY)) * .6 +
            Math.Abs(petCx - Math.Clamp(petCx, w.Left + size / 2, w.Right - size / 2)));
    }

    public bool WalkPetToHouse(PetEntity pet, PetHouseState house)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(house);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || !house.IsVisible || pet.IsInHouse)
        {
            return false;
        }
        pet.IsOnSleepBed = false;
        var rt = GetOrCreateRuntime(pet);
        rt.IsBathing = false;
        ClearDestination(rt);
        rt.IsPerchedOnWindow = false;
        rt.DestinationKind = PetDestinationKind.House;
        rt.DestinationX = house.PositionX + Math.Max(0, (HouseWidthPx - GetPetSize(pet)) / 2.0);
        rt.DestinationY = house.PositionY + Math.Max(0, HouseHeightPx - GetPetSize(pet));
        rt.DestinationWindow = null;
        rt.DestinationTimeoutSeconds = 18.0;
        rt.DestinationArrivalSpeech = null;
        return true;
    }

    public bool WalkNearestPetToBathTub(IReadOnlyList<PetEntity> pets, PetBathTubState bathTub)
    {
        ArgumentNullException.ThrowIfNull(pets);
        ArgumentNullException.ThrowIfNull(bathTub);
        if (!bathTub.IsVisible) return false;
        var tubCenterX = bathTub.PositionX + BathTubWidthPx / 2.0;
        var candidate = pets
            .Where(p => p.IsAlive && p.Stage != GrowthStage.Egg && !p.IsInHouse && !GetOrCreateRuntime(p).IsDragging)
            .OrderBy(p => Math.Abs((p.PositionX + GetPetSize(p) / 2.0) - tubCenterX))
            .FirstOrDefault();
        return candidate is not null && WalkPetToBathTub(candidate, bathTub);
    }

    public bool WalkPetToBathTub(PetEntity pet, PetBathTubState bathTub, string? arrivalSpeech = null)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(bathTub);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || !bathTub.IsVisible || pet.IsInHouse)
        {
            return false;
        }
        pet.IsOnSleepBed = false;
        var rt = GetOrCreateRuntime(pet);
        ClearDestination(rt);
        rt.IsPerchedOnWindow = false;
        var size = GetPetSize(pet);
        rt.DestinationKind = PetDestinationKind.BathTub;
        rt.DestinationX = bathTub.PositionX + (BathTubWidthPx - size) / 2.0;
        rt.DestinationY = bathTub.PositionY + BathTubHeightPx - size - 8.0;
        rt.DestinationWindow = null;
        rt.DestinationTimeoutSeconds = 16.0;
        rt.DestinationArrivalSpeech = arrivalSpeech;
        return true;
    }

    public bool WalkNearestPetToSleepBed(IReadOnlyList<PetEntity> pets, PetSleepBedState sleepBed)
    {
        ArgumentNullException.ThrowIfNull(pets);
        ArgumentNullException.ThrowIfNull(sleepBed);
        if (!sleepBed.IsVisible) return false;
        var bedCenterX = sleepBed.PositionX + SleepBedWidthPx / 2.0;
        var candidate = pets
            .Where(p => p.IsAlive && p.Stage != GrowthStage.Egg && !p.IsInHouse && !GetOrCreateRuntime(p).IsDragging)
            .OrderBy(p => Math.Abs((p.PositionX + GetPetSize(p) / 2.0) - bedCenterX))
            .FirstOrDefault();
        return candidate is not null && WalkPetToSleepBed(candidate, sleepBed);
    }

    public bool WalkPetToSleepBed(PetEntity pet, PetSleepBedState sleepBed, string? arrivalSpeech = null)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(sleepBed);
        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || !sleepBed.IsVisible || pet.IsInHouse)
        {
            return false;
        }
        var rt = GetOrCreateRuntime(pet);
        ClearDestination(rt);
        rt.IsPerchedOnWindow = false;
        var size = GetPetSize(pet);
        rt.DestinationKind = PetDestinationKind.SleepBed;
        rt.DestinationX = sleepBed.PositionX + (SleepBedWidthPx - size) / 2.0;
        rt.DestinationY = sleepBed.PositionY + SleepBedHeightPx - size - 4.0;
        rt.DestinationWindow = null;
        rt.DestinationTimeoutSeconds = 16.0;
        rt.DestinationArrivalSpeech = arrivalSpeech;
        return true;
    }

    public static double GetWindowPerchOverlap(PetEntity pet)
    {
        if (PepePoseResolver.UsesDetailedSheet(pet))
        {
            return GetPetSize(pet) * (1.0 - PepePoseResolver.FootBaselineRatio);
        }

        if (HazenPoseResolver.UsesDetailedSheet(pet))
        {
            return GetPetSize(pet) * (1.0 - HazenPoseResolver.FootBaselineRatio);
        }

        return 6.0;
    }

    public static double GetWindowPerchY(PetEntity pet, double windowTop, WorkAreaRect workArea, double floorY)
    {
        var size = GetPetSize(pet);
        return Math.Clamp(windowTop - size + GetWindowPerchOverlap(pet), workArea.Top, floorY);
    }

    private void WalkPetToWindow(PetEntity pet, PetRuntimeState rt, WindowPlatformRect win, WorkAreaRect workArea)
    {
        var size = GetPetSize(pet);
        var maxX = Math.Max(workArea.Left, workArea.Right - size);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        var winMinX = Math.Clamp(win.Left + 8.0, workArea.Left, maxX);
        var winMaxX = Math.Clamp(win.Right - size - 8.0, winMinX, maxX);
        // For Pepe & Hazen, avoid parking directly over the right-hand Windows caption buttons when room allows.
        bool customSeat = PepePoseResolver.UsesDetailedSheet(pet) || HazenPoseResolver.UsesDetailedSheet(pet);
        var preferredMaxX = customSeat && (win.Right - win.Left) >= size + 168.0
            ? Math.Clamp(win.Right - size - 142.0, winMinX, winMaxX)
            : winMaxX;

        rt.DestinationKind = PetDestinationKind.WindowPerch;
        rt.DestinationX = Math.Clamp(pet.PositionX, winMinX, preferredMaxX);
        rt.DestinationY = GetWindowPerchY(pet, win.Top, workArea, floorY);
        rt.DestinationWindow = win;
        rt.DestinationTimeoutSeconds = 14.0;
        rt.DestinationArrivalSpeech = "Lên cửa sổ chơi nào~";
    }

    public void BeginDrag(PetEntity pet, IReadOnlyList<PetEntity>? allPets = null, WorkAreaRect? workArea = null)
    {
        ArgumentNullException.ThrowIfNull(pet);
        if (workArea.HasValue) _lastWorkArea = workArea.Value;
        pet.IsInHouse = false;
        pet.IsOnSleepBed = false;
        var runtime = GetOrCreateRuntime(pet);
        runtime.IsDragging = true;
        InterruptPairScene(pet, workArea ?? _lastWorkArea);
        ClearDestination(runtime);
        ClearDodgeJump(runtime);
        ClearCollisionBump(runtime);
        ClearPepeActivity(runtime);
        ClearHazenActivity(runtime);
        ResetThrowState(runtime);
        runtime.ActionLockRemainingSeconds = 0;
        runtime.DragTrail.Clear();
        RecordDragSample(runtime, pet.PositionX, pet.PositionY);
        runtime.SkipInitialLanding = false;
        if (workArea.HasValue)
        {
            foreach (var ride in _rides)
                if (ride?.Contains(pet) == true) StopRide(workArea.Value,false,ride);
        }
        runtime.IsFalling = false;
        runtime.IsBathing = false;
        runtime.BathRemainingSeconds = 0;
        runtime.IsPerchedOnWindow = false;
        runtime.StackedOnPetId = null;
        if (allPets is not null && workArea.HasValue)
        {
            UnstackPetAndChildren(pet.Id, allPets, workArea.Value);
        }
        runtime.VelocityX = 0;
        runtime.VelocityY = 0;
        runtime.TargetVelocityX = 0;
        runtime.TargetVelocityY = 0;
        runtime.HopOffsetY = 0;
        runtime.DragSmoothVelocityX = 0;
        runtime.DynamicTiltDegrees = 0;
        runtime.FacingAngle = PetFacingAngle.Front;
        runtime.AnimationState = PetAnimationState.Dragged;
        if (pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            TriggerSpeech(pet.Id, "Á! Nhẹ tay thôi~", null, 2.0);
        }
    }

    public void UpdateDrag(PetEntity pet, double x, double y, WorkAreaRect workArea)
    {
        ArgumentNullException.ThrowIfNull(pet);
        var runtime = GetOrCreateRuntime(pet);
        if (!runtime.IsDragging)
        {
            return;
        }

        var size = GetPetSize(pet);
        var maxX = Math.Max(workArea.Left, workArea.Right - size);
        var maxY = Math.Max(workArea.Top, workArea.Bottom - size);
        var nextX = Math.Clamp(x, workArea.Left, maxX);
        var nextY = Math.Clamp(y, workArea.Top, maxY);

        // Smooth pendulum sway while user swings pet around
        var deltaX = nextX - pet.PositionX;
        runtime.DragSmoothVelocityX = runtime.DragSmoothVelocityX * 0.7 + deltaX * 14.0 * 0.3;
        runtime.DynamicTiltDegrees = Math.Clamp(-runtime.DragSmoothVelocityX * 0.08, -18.0, 18.0);

        pet.PositionX = nextX;
        pet.PositionY = nextY;
        RecordDragSample(runtime, nextX, nextY);
    }

    public void EndDrag(
        PetEntity pet,
        WorkAreaRect workArea,
        PetHouseState? house = null,
        PetFoodTrayState? foodTray = null,
        PetBathTubState? bathTub = null,
        PetSleepBedState? sleepBed = null,
        IReadOnlyList<PetEntity>? allPets = null,
        IReadOnlyList<WindowPlatformRect>? openWindows = null)
    {
        ArgumentNullException.ThrowIfNull(pet);
        var runtime = GetOrCreateRuntime(pet);
        double throwVx = 0, throwVy = 0;
        bool isFastThrow = pet.IsAlive && pet.Stage != GrowthStage.Egg &&
            TryComputeThrowVelocity(runtime, out throwVx, out throwVy);
        runtime.DragTrail.Clear();
        runtime.IsDragging = false;
        ClearPepeActivity(runtime);
        ClearHazenActivity(runtime);
        runtime.ActionLockRemainingSeconds = 0;
        runtime.VelocityX = 0;
        runtime.VelocityY = 0;
        runtime.TargetVelocityX = 0;
        runtime.TargetVelocityY = 0;
        runtime.DragSmoothVelocityX = 0;
        runtime.DynamicTiltDegrees = 0;
        runtime.HopOffsetY = 0;
        ClampAllToWorkArea([pet], workArea);

        if (isFastThrow)
        {
            LaunchThrownPet(pet, runtime, throwVx, throwVy);
            return;
        }

        var size = GetPetSize(pet);
        var petCenterX = pet.PositionX + size / 2.0;
        var petCenterY = pet.PositionY + size / 2.0;
        var petBottomY = pet.PositionY + size;

        // 1. Drop onto Food Tray => eat immediately if filled, or remind user if empty (CR-008)
        if (foodTray is { IsVisible: true } && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            if (petCenterX >= foodTray.PositionX - 16 && petCenterX <= foodTray.PositionX + FoodTrayWidthPx + 16 &&
                petCenterY >= foodTray.PositionY - 24 && petCenterY <= foodTray.PositionY + FoodTrayHeightPx + 16)
            {
                runtime.IsFalling = false;
                pet.PositionY = Math.Max(workArea.Top, workArea.Bottom - size);

                if (foodTray.ServingsRemaining > 0 && foodTray.FoodType.HasValue)
                {
                    var feedRes = _careService.Feed(pet, foodTray.FoodType.Value);
                    if (feedRes.Succeeded)
                    {
                        foodTray.ServingsRemaining = Math.Max(0, foodTray.ServingsRemaining - 1);
                        TriggerActionAnimation(pet.Id, PetAnimationState.Eat, 1.8, PetFacingAngle.Front);
                        TriggerSpeech(pet.Id, feedRes.SpeechBubble ?? "Măm măm ngon quá!", feedRes.Evolved ? "sparkle" : "heart", 3.0);
                    }
                    else if (!string.IsNullOrWhiteSpace(feedRes.SpeechBubble))
                    {
                        TriggerSpeech(pet.Id, feedRes.SpeechBubble, null, 2.2);
                    }
                }
                else
                {
                    TriggerSpeech(pet.Id, "Khay hết đồ ăn rồi! Click đổ thêm nhé~", "hungry", 3.0);
                }
                return;
            }
        }

        // 2. Drop onto Bubble Bath => hop into sparkling bubbles (CR-020)
        if (bathTub is { IsVisible: true } && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            if (petCenterX >= bathTub.PositionX - 14 && petCenterX <= bathTub.PositionX + BathTubWidthPx + 14 &&
                petCenterY >= bathTub.PositionY - 24 && petCenterY <= bathTub.PositionY + BathTubHeightPx + 14)
            {
                if (StartPetBath(pet, bathTub))
                {
                    return;
                }
            }
        }

        // 3. Drop onto Cozy Sleep Bed => curl up on cushion (CR-020)
        if (sleepBed is { IsVisible: true } && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            if (petCenterX >= sleepBed.PositionX - 14 && petCenterX <= sleepBed.PositionX + SleepBedWidthPx + 14 &&
                petCenterY >= sleepBed.PositionY - 24 && petCenterY <= sleepBed.PositionY + SleepBedHeightPx + 14)
            {
                if (SendPetToSleepBed(pet, sleepBed))
                {
                    return;
                }
            }
        }

        // 4. Drop onto Pet House => enter house safely without falling/hurt (CR-006)
        if (house is { IsVisible: true } && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            if (petCenterX >= house.PositionX && petCenterX <= house.PositionX + HouseWidthPx &&
                petCenterY >= house.PositionY && petCenterY <= house.PositionY + HouseHeightPx)
            {
                SendPetToHouse(pet, house);
                return;
            }
        }

        // 5. Drop onto another living pet => Mochi Stack! (CR-020)
        if (allPets is not null && pet.IsAlive && pet.Stage != GrowthStage.Egg && !pet.IsSick)
        {
            PetEntity? stackHost = null;
            double bestDist = double.MaxValue;
            foreach (var other in allPets)
            {
                if (other.Id == pet.Id || !other.IsAlive || other.Stage == GrowthStage.Egg || other.IsSick || other.IsInHouse)
                {
                    continue;
                }

                var otherRt = GetOrCreateRuntime(other);
                if (otherRt.IsDragging || otherRt.IsFalling || otherRt.IsBathing) continue;

                var otherSize = GetPetSize(other);
                var otherCx = other.PositionX + otherSize / 2.0;
                var otherCy = other.PositionY + otherSize * 0.45;
                var dx = Math.Abs(petCenterX - otherCx);
                var dy = Math.Abs(petCenterY - otherCy);

                if (dx <= (size + otherSize) * 0.40 && dy <= (size + otherSize) * 0.58)
                {
                    var d = dx + dy;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        stackHost = other;
                    }
                }
            }

            if (stackHost is not null && TryStackPetOnHost(pet, stackHost, allPets))
            {
                return;
            }
        }

        // 6. Drop right onto top edge of an open desktop window => Window Perching! (CR-020)
        if (openWindows is { Count: > 0 } && pet.IsAlive && pet.Stage != GrowthStage.Egg)
        {
            var ledges = FreeLedges(openWindows, pet, allPets ?? [pet], workArea);
            var dropToleranceBelow = (PepePoseResolver.UsesDetailedSheet(pet) || HazenPoseResolver.UsesDetailedSheet(pet)) ? 38.0 : 28.0;
            var matched = FindPerchWindowAt(ledges, petCenterX, petBottomY, toleranceAbove: 36.0, toleranceBelow: dropToleranceBelow);
            if (matched.HasValue)
            {
                PerchPetOnWindow(pet, runtime, matched.Value, workArea);
                TriggerSpeech(pet.Id, "Ngồi trên cửa sổ mát quá~", "sparkle", 2.5);
                return;
            }
            if (!pet.IsSick && pet.Stage != GrowthStage.Newborn)
            {
                var grabReach = pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? size * 0.85 : size * 0.64;
                foreach (var w in ledges)
                {
                    if (petCenterY < w.Top || petCenterY > w.Top + w.Height) continue;
                    var side = Math.Abs(petCenterX - w.Left) < Math.Abs(petCenterX - w.Right) ? -1 : 1;
                    var edge = side < 0 ? w.Left : w.Right;
                    if (Math.Abs(petCenterX - edge) > grabReach ||
                        !SideClear(openWindows, w, side, pet.PositionY, size, workArea)) continue;
                    GrabEdge(pet, runtime, w, side, workArea);
                    return;
                }
            }
        }

        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
        runtime.IsFalling = pet.PositionY < floorY - 0.5;
        runtime.FallStartY = pet.PositionY;
        runtime.AiNextActionInSeconds = 2.5;
    }

    public void TriggerSpeech(Guid petId, string text, string? emotionIcon = null, double durationSeconds = 3.0)
    {
        if (!_runtimes.TryGetValue(petId, out var runtime))
        {
            runtime = new PetRuntimeState { PetId = petId };
            _runtimes[petId] = runtime;
        }

        var clampedDuration = Math.Clamp(durationSeconds, 1.5, 4.0);
        runtime.SpeechText = text;
        runtime.SpeechRemainingSeconds = clampedDuration;

        if (!string.IsNullOrWhiteSpace(emotionIcon))
        {
            runtime.EmotionIcon = emotionIcon;
            runtime.EmotionRemainingSeconds = clampedDuration;
        }
    }

    public void TriggerActionAnimation(Guid petId, PetAnimationState state, double durationSeconds = 1.6, PetFacingAngle? facingAngle = PetFacingAngle.Front)
    {
        if (!_runtimes.TryGetValue(petId, out var runtime))
        {
            runtime = new PetRuntimeState { PetId = petId };
            _runtimes[petId] = runtime;
        }

        if (runtime.PairSceneId.HasValue && GetPairScene(petId) is { } activeScene)
        {
            var actor = activeScene.Pepe.Id == petId ? activeScene.Pepe : activeScene.Hazen;
            EndPairSession(activeScene, completed: false, interruptedBy: actor, _lastWorkArea, null);
        }

        runtime.AnimationState = state;
        runtime.ActionLockRemainingSeconds = Math.Max(0.2, durationSeconds);
        runtime.VelocityX = 0;
        runtime.VelocityY = 0;
        if (facingAngle.HasValue)
        {
            runtime.FacingAngle = facingAngle.Value;
        }
    }

    public void ThrowBall(
        WorkAreaRect workArea,
        double? startX = null,
        double? startY = null,
        double? velocityX = null,
        double? velocityY = null)
    {
        _lastWorkArea = workArea;
        Ball.IsActive = true;
        foreach (var session in _pairScenes.ToArray())
        {
            EndPairSession(session, completed: false, interruptedBy: null, workArea, null);
        }
        Ball.Radius = 18.0;
        Ball.X = startX ?? (workArea.Left + workArea.Width * (0.25 + _random.NextDouble() * 0.5));
        Ball.Y = startY ?? (workArea.Top + Math.Min(200.0, workArea.Height * 0.35));
        Ball.VelocityX = velocityX ?? ((_random.Next(2) == 0 ? 1.0 : -1.0) * (190.0 + _random.NextDouble() * 140.0));
        Ball.VelocityY = velocityY ?? -130.0;
        Ball.RemainingSeconds = 18.0;

        ClampBall(workArea);
    }

    public void StopBall()
    {
        Ball.IsActive = false;
        Ball.VelocityX = 0;
        Ball.VelocityY = 0;
        Ball.RemainingSeconds = 0;
    }

    public WorldStepSummary Step(
        IReadOnlyList<PetEntity> pets,
        double deltaSeconds,
        WorkAreaRect workArea,
        PetFoodTrayState? foodTray = null,
        PetBathTubState? bathTub = null,
        PetSleepBedState? sleepBed = null,
        IReadOnlyList<WindowPlatformRect>? openWindows = null,
        SeasonThemeMode? activeSeason = null,
        PetHouseState? house = null)
    {
        ArgumentNullException.ThrowIfNull(pets);

        if (deltaSeconds <= 0)
        {
            return new WorldStepSummary(0, null, false);
        }

        var dt = Math.Min(deltaSeconds, 5.0);
        var now = _clock.UtcNow;
        _lastWorkArea = workArea;

        if (Ball.IsActive)
        {
            UpdateBallPhysics(dt, workArea);
        }

        Guid? ballCatcherId = null;
        bool ballRewardGranted = false;
        AdvanceRide(pets, workArea, dt);
        var frames = openWindows;
        AdvancePepeHazenPairScenes(pets, dt, workArea, frames);

        _prevCenterX.Clear();
        for (int i = 0; i < pets.Count; i++)
        {
            var p = pets[i];
            _prevCenterX[p.Id] = p.PositionX + GetPetSize(p) / 2.0;
        }

        foreach (var pet in pets)
        {
            var rt = GetOrCreateRuntime(pet);
            var size = GetPetSize(pet);
            var floorY = Math.Max(workArea.Top, workArea.Bottom - size);
            var prevX = pet.PositionX;
            var prevY = pet.PositionY;
            try
            {
            var needsLedges = rt.IsPerchedOnWindow || rt.DestinationWindow.HasValue ||
                rt.IsFalling || rt.IsThrown || rt.IsFloorSkidding || rt.IsDodgeJumping ||
                rt.CollisionBumpRemainingSeconds > 0 || rt.AiNextActionInSeconds <= dt;
            openWindows = needsLedges && frames is { Count: > 0 } ? FreeLedges(frames, pet, pets, workArea) : [];
            if ((!pet.IsAlive || pet.Stage == GrowthStage.Egg) && rt.DestinationWindow.HasValue)
                ClearDestination(rt);
            // Flying pets (Bird, Owl, Dragon) roam 2D through the air; Pepe & Hazen stay flat on the grass strip!
            var minRoamY = CanFly(pet)
                ? Math.Min(floorY, workArea.Top + workArea.Height * 0.25)
                : (pet.Stage == GrowthStage.Newborn || pet.Species is PetSpecies.Pepe or PetSpecies.Hazen)
                    ? floorY
                    : Math.Max(workArea.Top, floorY - 42.0);
            var maxX = Math.Max(workArea.Left, workArea.Right - size);

            // Speech, emotion & quirk timers (FR-010, CR-020)
            rt.NuzzleSeconds = Math.Max(0,rt.NuzzleSeconds-dt);
            if (rt.ActionLockRemainingSeconds <= dt || rt.AnimationState != PetAnimationState.Happy ||
                rt.Playmate is Guid friend && !_runtimes.ContainsKey(friend))
                rt.Playmate = null;
            rt.OnRide = Reserved(pet);
            rt.UnderUmbrella = false;
            if (rt.SpeechRemainingSeconds > 0)
            {
                rt.SpeechRemainingSeconds -= dt;
                if (rt.SpeechRemainingSeconds <= 0)
                {
                    rt.SpeechRemainingSeconds = 0;
                    rt.SpeechText = null;
                }
            }

            if (rt.EmotionRemainingSeconds > 0)
            {
                rt.EmotionRemainingSeconds -= dt;
                if (rt.EmotionRemainingSeconds <= 0)
                {
                    rt.EmotionRemainingSeconds = 0;
                    rt.EmotionIcon = null;
                }
            }

            if (rt.QuirkRemainingSeconds > 0)
            {
                rt.QuirkRemainingSeconds -= dt;
                if (rt.QuirkRemainingSeconds <= 0)
                {
                    rt.QuirkRemainingSeconds = 0;
                    rt.ActiveQuirkEffect = null;
                }
            }

            if (rt.StatusReminderCooldownSeconds > 0)
            {
                rt.StatusReminderCooldownSeconds = Math.Max(0, rt.StatusReminderCooldownSeconds - dt);
            }

            if (rt.ActionLockRemainingSeconds > 0)
            {
                rt.ActionLockRemainingSeconds = Math.Max(0, rt.ActionLockRemainingSeconds - dt);
            }

            if (rt.PairGlanceAfterInterruptSeconds > 0)
            {
                rt.PairGlanceAfterInterruptSeconds = Math.Max(0, rt.PairGlanceAfterInterruptSeconds - dt);
            }

            if (rt.PairSceneId.HasValue)
            {
                continue;
            }

            if (rt.PairGlanceAfterInterruptSeconds > 0 && !rt.IsDragging && !rt.IsFalling && !rt.IsPerchedOnWindow)
            {
                rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
                rt.AnimationState = PetAnimationState.Idle;
                continue;
            }

            if (AdvanceDodgeJump(pet, rt, openWindows, workArea, floorY, dt))
            {
                continue;
            }

            if (AdvanceCollisionBump(pet, rt, openWindows, workArea, floorY, dt))
            {
                continue;
            }

            if (AdvancePepeState(pet, rt, dt, workArea, floorY, maxX))
            {
                continue;
            }

            if (AdvanceHazenState(pet, rt, dt, workArea, floorY, maxX))
            {
                continue;
            }

            // Smooth multi-frame animation clock + natural periodic eye blinks (CR-013)
            var frameStepSeconds = rt.AnimationState == PetAnimationState.Walk ? 0.11 : 0.22;
            var maxFrames = rt.AnimationState switch
            {
                PetAnimationState.Walk => 6,
                PetAnimationState.Idle or PetAnimationState.Happy => 4,
                _ => 2
            };
            rt.AnimationElapsedSeconds += dt;
            if (rt.AnimationElapsedSeconds >= frameStepSeconds)
            {
                rt.AnimationElapsedSeconds -= frameStepSeconds;
                rt.AnimationFrameIndex = (rt.AnimationFrameIndex + 1) % maxFrames;
            }
            else if (rt.AnimationFrameIndex >= maxFrames)
            {
                rt.AnimationFrameIndex = 0;
            }

            // Natural eye blinking cycle (~every 2.8–4.8 seconds for 0.14s)
            rt.BlinkTimerSeconds -= dt;
            if (rt.IsBlinking)
            {
                if (rt.BlinkTimerSeconds <= 0)
                {
                    rt.IsBlinking = false;
                    rt.BlinkTimerSeconds = 2.6 + _random.NextDouble() * 2.2;
                }
            }
            else if (rt.BlinkTimerSeconds <= 0)
            {
                rt.IsBlinking = true;
                rt.BlinkTimerSeconds = 0.14;
            }

            if (rt.IsDragging && pet.IsAlive)
            {
                rt.IsFlying = false;
                rt.AnimationState = PetAnimationState.Dragged;
                rt.FacingAngle = PetFacingAngle.Front;
                rt.HopOffsetY = 0;
                // Gentle pendulum damping when cursor pauses while holding pet
                rt.DragSmoothVelocityX *= Math.Max(0.0, 1.0 - dt * 6.0);
                rt.DynamicTiltDegrees = Math.Clamp(-rt.DragSmoothVelocityX * 0.08, -18.0, 18.0);
                continue;
            }

            // Decay residual dynamic tilt smoothly back to 0 when not dragging or thrown
            if (!rt.IsThrown)
            {
                rt.DynamicTiltDegrees *= Math.Max(0.0, 1.0 - dt * 10.0);
            }

            if (StepThrownPhysics(pet, rt, dt, workArea, floorY, maxX, frames, openWindows))
            {
                continue;
            }

            // Gravity drop after drag release + Window landing + Hurt landing animation (FR-008, TC023, CR-005, CR-020)
            if (rt.IsFalling)
            {
                rt.IsFlying = false;
                rt.HopOffsetY = 0;
                var prevBottomY = pet.PositionY + size;
                rt.VelocityY += GravityPxPerSec2 * dt;
                if (Math.Abs(rt.VelocityX) > 1.0)
                {
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    rt.VelocityX *= Math.Exp(-1.2 * dt);
                }
                pet.PositionY += rt.VelocityY * dt;
                var newBottomY = pet.PositionY + size;
                rt.FacingAngle = PetFacingAngle.Front;
                if (pet.IsAlive && pet.Stage != GrowthStage.Egg &&
                    floorY - rt.FallStartY >= HurtFallThresholdPx && rt.VelocityY > 50.0)
                {
                    rt.AnimationState = PetAnimationState.Dragged;
                }

                // Land cleanly on an open desktop window title bar if crossing its top edge
                // (Skip landing on windows if the pet intentionally hopped down to sleep on the ground!)
                if ((!rt.SkipInitialLanding || prevBottomY > rt.FallStartY + size + 14) &&
                    rt.DestinationKind != PetDestinationKind.GroundSleep &&
                    openWindows is { Count: > 0 } && pet.IsAlive && pet.Stage != GrowthStage.Egg)
                {
                    var petCx = pet.PositionX + size / 2.0;
                    foreach (var win in openWindows)
                    {
                        if (win.Width < size * 0.9) continue;
                        if (petCx >= win.Left + 8 && petCx <= win.Right - 8 &&
                            prevBottomY <= win.Top + 12.0 && newBottomY >= win.Top)
                        {
                            var impactVyWin = rt.VelocityY;
                            PerchPetOnWindow(pet, rt, win, workArea);
                            var fallDistWin = pet.PositionY - rt.FallStartY;
                            if (fallDistWin >= HurtFallThresholdPx || (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen && impactVyWin >= 260.0))
                            {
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
                                TriggerSpeech(pet.Id, "Ui da! Hạ cánh lên cửa sổ~", null, 2.2);
                            }
                            goto NextPet;
                        }
                    }
                }

                if (pet.PositionY >= floorY)
                {
                    var impactVy = rt.VelocityY;
                    pet.PositionY = floorY;
                    rt.VelocityY = 0;
                    rt.IsFalling = false;

                    rt.SkipInitialLanding = false;
                    var fallDistance = floorY - rt.FallStartY;
                    bool shouldFaceplant = pet.IsAlive &&
                        (fallDistance >= HurtFallThresholdPx ||
                         (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen && pet.Stage != GrowthStage.Egg && impactVy >= 260.0));
                    if (shouldFaceplant)
                    {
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
                        var ouchMsg = pet.Stage == GrowthStage.Egg
                            ? "Á! Suýt vỡ vỏ rồi!"
                            : pet.Species == PetSpecies.Pepe
                                ? "Ui da... nằm bẹp luôn rồi..."
                                : pet.Species == PetSpecies.Hazen
                                    ? "BỘP!! Dập trứng bắc thảo rồi..."
                                    : "Ui da! Đau quá~";
                        TriggerSpeech(pet.Id, ouchMsg, null, 2.2);
                    }
                }
                NextPet:
                continue;
            }

            // Settle the memorial on the ground using the same fall physics.
            if (!pet.IsAlive)
            {
                pet.IsInHouse = false;
                pet.IsOnSleepBed = false;
                rt.IsDragging = false;
                rt.IsFlying = false;
                rt.IsBathing = false;
                rt.IsPerchedOnWindow = false;
                rt.StackedOnPetId = null;
                rt.VelocityX = 0;
                rt.VelocityY = 0;
                rt.FacingAngle = PetFacingAngle.Front;
                rt.AnimationState = PetAnimationState.Dead;
                if (pet.PositionY < floorY)
                {
                    rt.FallStartY = pet.PositionY;
                    rt.IsFalling = true;
                }
                continue;
            }

            // Resting cozily inside Pet House (CR-006)
            if (pet.IsInHouse)
            {
                pet.IsOnSleepBed = false;
                rt.IsBathing = false;
                rt.IsPerchedOnWindow = false;
                rt.StackedOnPetId = null;
                rt.VelocityX = 0;
                rt.VelocityY = 0;
                rt.AnimationState = PetAnimationState.Sleep;
                rt.FacingAngle = PetFacingAngle.Front;
                continue;
            }

            // Egg stays cozy on floor
            if (pet.Stage == GrowthStage.Egg)
            {
                rt.IsPerchedOnWindow = false;
                rt.VelocityX = 0;
                rt.VelocityY = 0;
                pet.PositionY = floorY;
                rt.FacingAngle = PetFacingAngle.Front;
                rt.AnimationState = rt.ActionLockRemainingSeconds > 0 ? rt.AnimationState : PetAnimationState.Idle;
                continue;
            }

            // Stacked rider in a Mochi Stack (synced in final pass below!)
            if (rt.StackedOnPetId.HasValue)
            {
                var host = pets.FirstOrDefault(p => p.Id == rt.StackedOnPetId.Value);
                var hostRt = host is not null ? GetOrCreateRuntime(host) : null;
                if (host is null || !host.IsAlive || host.IsInHouse || hostRt is null || hostRt.IsDragging || hostRt.IsBathing || Laser.IsActive || Ball.IsActive)
                {
                    rt.StackedOnPetId = null;
                    if (pet.PositionY < floorY - 1.0)
                    {
                        rt.IsFalling = true;
                        rt.FallStartY = floorY; // soft jump off, no hurt!
                    }
                }
                else
                {
                    continue;
                }
            }

            // Bubble Bath soaking session (CR-020)
            if (rt.IsBathing)
            {
                if (bathTub is not { IsVisible: true })
                {
                    rt.IsBathing = false;
                    if (pet.PositionY < floorY - 1.0)
                    {
                        rt.IsFalling = true;
                        rt.FallStartY = floorY;
                    }
                }
                else
                {
                    rt.BathRemainingSeconds -= dt;
                    pet.PositionX = bathTub.PositionX + (BathTubWidthPx - size) / 2.0;
                    pet.PositionY = bathTub.PositionY + BathTubHeightPx - size - 8.0;
                    rt.AnimationState = PetAnimationState.Happy;
                    rt.ActiveQuirkEffect = "bubbles";
                    rt.QuirkRemainingSeconds = Math.Max(0.4, rt.BathRemainingSeconds);
                    if (rt.BathRemainingSeconds <= 0)
                    {
                        rt.IsBathing = false;
                        rt.ActiveQuirkEffect = "sparkle";
                        rt.QuirkRemainingSeconds = 1.6;
                        if (pet.PositionY < floorY - 1.0)
                        {
                            rt.IsFalling = true;
                            rt.FallStartY = floorY;
                        }
                        TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.2, PetFacingAngle.Front);
                        TriggerSpeech(pet.Id, "Sạch bong thơm phức! ✨", "sparkle", 2.4);
                    }
                    continue;
                }
            }

            // Cozy Sleep Bed nap (CR-020) — wakes immediately if ball/laser activates!
            if (pet.IsOnSleepBed)
            {
                if (sleepBed is not { IsVisible: true } || Ball.IsActive || Laser.IsActive)
                {
                    pet.IsOnSleepBed = false;
                    rt.SleepBedRemainingSeconds = 0;
                    if (pet.PositionY < floorY - 1.0)
                    {
                        rt.IsFalling = true;
                        rt.FallStartY = floorY;
                    }
                }
                else
                {
                    rt.SleepBedRemainingSeconds -= dt;
                    pet.PositionX = sleepBed.PositionX + (SleepBedWidthPx - size) / 2.0;
                    pet.PositionY = sleepBed.PositionY + SleepBedHeightPx - size - 4.0;
                    rt.AnimationState = PetAnimationState.Sleep;
                    rt.ActiveQuirkEffect = "zzz";
                    rt.QuirkRemainingSeconds = Math.Max(0.4, rt.SleepBedRemainingSeconds);
                    if (rt.SleepBedRemainingSeconds <= 0)
                    {
                        pet.IsOnSleepBed = false;
                        if (pet.PositionY < floorY - 1.0)
                        {
                            rt.IsFalling = true;
                            rt.FallStartY = floorY;
                        }
                        TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.0, PetFacingAngle.Front);
                        TriggerSpeech(pet.Id, "Ngủ đã quá~", "heart", 2.2);
                    }
                    continue;
                }
            }

            if (rt.OnRide) continue;

            // Update airborne flight state for winged species (Bird, Owl, Dragon)
            var agePace = LifeStageProfile.For(pet.Stage).Pace;
            var isWinged = CanFly(pet);
            var flightFloorThreshold = Math.Max(workArea.Top, floorY - 44.0);
            rt.IsFlying = isWinged && pet.IsAlive && !pet.IsSick && pet.Stage != GrowthStage.Egg &&
                !pet.IsInHouse && !pet.IsOnSleepBed && !rt.IsBathing && !rt.OnRide && !rt.StackedOnPetId.HasValue &&
                (pet.PositionY < flightFloorThreshold ||
                 (rt.DestinationKind == PetDestinationKind.WindowPerch && pet.PositionY > rt.DestinationY + 4.0) ||
                 (rt.DestinationKind == PetDestinationKind.GroundSleep && pet.PositionY < floorY - 4.0) ||
                 rt.ActiveQuirkEffect == "flight" ||
                 rt.VelocityY < -12.0);
            if (rt.IsFlying)
            {
                rt.HopOffsetY = 0;
            }

            // Periodic hungry/sick speech bubble reminder (FR-010, AN-004)
            if (rt.SpeechText is null && rt.StatusReminderCooldownSeconds <= 0)
            {
                if (pet.IsSick)
                {
                    TriggerSpeech(pet.Id, "Mình bị ốm rồi...", "sick", 3.2);
                    rt.StatusReminderCooldownSeconds = StatusReminderCooldownSeconds;
                }
                else if (pet.Satiety <= 25.0)
                {
                    TriggerSpeech(pet.Id, "Đói bụng quá!", "hungry", 3.0);
                    rt.StatusReminderCooldownSeconds = StatusReminderCooldownSeconds;
                }
            }

            if ((Ball.IsActive || Laser.IsActive) && (rt.IsPerchedOnWindow || rt.DestinationWindow.HasValue))
            {
                ClearDestination(rt);
                rt.IsPerchedOnWindow = false;
            }
            // 2D Ball chasing for eligible pets (FR-011)
            if (Ball.IsActive && !pet.IsSick && ballCatcherId is null)
            {
                var petCenterX = pet.PositionX + size / 2.0;
                var petCenterY = pet.PositionY + size / 2.0;
                var dx = Ball.X - petCenterX;
                var dy = Ball.Y - petCenterY;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                var catchRadius = size * 0.55 + Ball.Radius;

                if (dist <= catchRadius)
                {
                    ballCatcherId = pet.Id;
                    var reward = _careService.ApplyBallCatchReward(pet);
                    ballRewardGranted = reward.Succeeded;
                    StopBall();
                    TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 2.0, PetFacingAngle.Front);
                    if (pet.Species == PetSpecies.Pepe)
                    {
                        StartPepeActivityInternal(pet, rt, PepeActivity.BallPlay, 2.6);
                    }
                    else if (pet.Species == PetSpecies.Hazen)
                    {
                        StartHazenActivityInternal(pet, rt, HazenActivity.BallPlay, 2.6);
                    }
                    TriggerSpeech(pet.Id, reward.SpeechBubble ?? "Bắt được bóng rồi!", "sparkle", 3.0);
                    continue;
                }

                var invDist = dist > 0.001 ? 1.0 / dist : 0.0;
                if (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen)
                {
                    rt.VelocityX = Math.Abs(dx) > 2.0 ? Math.Sign(dx) * agePace * ChaseSpeedPxPerSec : 0;
                    rt.VelocityY = 0;
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    pet.PositionY = floorY;
                }
                else
                {
                    rt.VelocityX = dx * invDist * agePace * ChaseSpeedPxPerSec;
                    rt.VelocityY = dy * invDist * agePace * ChaseSpeedPxPerSec * 0.8;
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    pet.PositionY = Math.Clamp(pet.PositionY + rt.VelocityY * dt, minRoamY, floorY);
                }
                UpdateFacingFromVelocity(rt);
                rt.AnimationState = PetAnimationState.Walk;

                // Re-check catch after step
                petCenterX = pet.PositionX + size / 2.0;
                petCenterY = pet.PositionY + size / 2.0;
                dx = Ball.X - petCenterX;
                dy = Ball.Y - petCenterY;
                dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist <= catchRadius)
                {
                    ballCatcherId = pet.Id;
                    var reward = _careService.ApplyBallCatchReward(pet);
                    ballRewardGranted = reward.Succeeded;
                    StopBall();
                    TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 2.0, PetFacingAngle.Front);
                    if (pet.Species == PetSpecies.Pepe)
                    {
                        StartPepeActivityInternal(pet, rt, PepeActivity.BallPlay, 2.6);
                    }
                    else if (pet.Species == PetSpecies.Hazen)
                    {
                        StartHazenActivityInternal(pet, rt, HazenActivity.BallPlay, 2.6);
                    }
                    TriggerSpeech(pet.Id, reward.SpeechBubble ?? "Bắt được bóng rồi!", "sparkle", 3.0);
                }
                continue;
            }

            // Laser Pointer chasing mode (CR-020)
            if (Laser.IsActive && !pet.IsSick)
            {
                rt.IsPerchedOnWindow = false;
                var petCenterX = pet.PositionX + size / 2.0;
                var petCenterY = pet.PositionY + size / 2.0;
                var dx = Laser.X - petCenterX;
                var dy = Laser.Y - petCenterY;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                var catchRadius = size * 0.42;

                if (dist <= catchRadius)
                {
                    var reward = _careService.ApplyLaserCatchReward(pet);
                    if (reward.Succeeded)
                    {
                        TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.0, PetFacingAngle.Front);
                        if (pet.Species == PetSpecies.Pepe)
                        {
                            StartPepeActivityInternal(pet, rt, PepeActivity.TongueHunt, 1.4);
                        }
                        else if (pet.Species == PetSpecies.Hazen)
                        {
                            StartHazenActivityInternal(pet, rt, HazenActivity.TongueHunt, 1.4);
                        }
                        TriggerSpeech(pet.Id, reward.SpeechBubble ?? "Bắt được chấm đỏ! ★", "sparkle", 2.4);
                    }
                    else
                    {
                        rt.AnimationState = PetAnimationState.Happy;
                    }
                    rt.VelocityX = 0;
                    rt.VelocityY = 0;
                    continue;
                }

                var invDist = dist > 0.001 ? 1.0 / dist : 0.0;
                var chaseSpeed = agePace * ChaseSpeedPxPerSec * 1.08;
                if (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen)
                {
                    rt.VelocityX = Math.Abs(dx) > 2.0 ? Math.Sign(dx) * chaseSpeed : 0;
                    rt.VelocityY = 0;
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    pet.PositionY = floorY;
                }
                else
                {
                    rt.VelocityX = dx * invDist * chaseSpeed;
                    rt.VelocityY = dy * invDist * chaseSpeed * 0.85;
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    var laserMinY = CanFly(pet) ? workArea.Top : minRoamY;
                    pet.PositionY = Math.Clamp(pet.PositionY + rt.VelocityY * dt, laserMinY, floorY);
                }
                UpdateFacingFromVelocity(rt);
                UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.45);
                rt.AnimationState = PetAnimationState.Walk;
                continue;
            }

            if (rt.DestinationWindow is { } target)
            {
                var freshTarget = FindMatchingLedge(openWindows, target, rt.DestinationX, size);
                var valid = !pet.IsSick &&
                    freshTarget.HasValue &&
                    (!rt.IsClimbingEdge || SideClear(frames!, freshTarget.Value, rt.ClimbSide, pet.PositionY, size, workArea));
                if (!valid)
                {
                    if (rt.IsClimbingEdge || rt.IsJumpClimbing)
                    {
                        LeaveWindow(pet, rt, floorY, true);
                        continue;
                    }
                    ClearDestination(rt);
                }
                else if (rt.IsClimbingEdge)
                {
                    rt.DestinationWindow = freshTarget!.Value;
                    ClimbEdge(pet, rt, freshTarget.Value, workArea, dt);
                    continue;
                }
            }
            // Parabolic jump-climb arc for ground pets leaping onto a nearby window or higher step
            if (rt.IsJumpClimbing)
            {
                if (Ball.IsActive || Laser.IsActive || pet.IsSick)
                {
                    ClearDestination(rt);
                    if (pet.PositionY < floorY - 1.0)
                    {
                        rt.IsFalling = true;
                        rt.FallStartY = floorY;
                    }
                    continue;
                }

                rt.IsFlying = CanFly(pet);
                rt.JumpElapsedSeconds += dt;
                var t = Math.Clamp(rt.JumpElapsedSeconds / Math.Max(0.2, rt.JumpDurationSeconds), 0.0, 1.0);
                var nextX = rt.JumpStartX + (rt.JumpTargetX - rt.JumpStartX) * t;
                var lift = pet.Species switch
                {
                    PetSpecies.Frog => 76,
                    PetSpecies.Dragon => 64,
                    PetSpecies.Bunny => 56,
                    PetSpecies.Pepe => 52,
                    PetSpecies.Hazen => 50,
                    _ => 42
                };
                var apexY = Math.Max(workArea.Top, Math.Min(rt.JumpStartY, rt.JumpTargetY) - lift);
                var ctrlY = 2.0 * apexY - 0.5 * (rt.JumpStartY + rt.JumpTargetY);
                var nextY = (1.0 - t) * (1.0 - t) * rt.JumpStartY
                          + 2.0 * (1.0 - t) * t * ctrlY
                          + t * t * rt.JumpTargetY;

                pet.PositionX = Math.Clamp(nextX, workArea.Left, maxX);
                pet.PositionY = Math.Clamp(nextY, workArea.Top, floorY);
                rt.HopOffsetY = 0;
                rt.AnimationState = t is > 0.25 and < 0.75 ? PetAnimationState.Happy : PetAnimationState.Walk;
                rt.FacingAngle = PetFacingAngle.ThreeQuarterFront;

                if (t >= 1.0)
                {
                    var targetWin = rt.DestinationWindow;
                    var arrivalSpeech = rt.DestinationArrivalSpeech;
                    ClearDestination(rt);

                    var freshLand = targetWin.HasValue
                        ? FindMatchingLedge(openWindows, targetWin.Value, rt.JumpTargetX, size)
                        : null;
                    if (freshLand.HasValue)
                    {
                        PerchPetOnWindow(pet, rt, freshLand.Value, workArea);
                        if (pet.Species == PetSpecies.Pepe)
                        {
                            StartPepeActivityInternal(pet, rt, PepeActivity.LandingCelebrate, 0.95);
                        }
                        else if (pet.Species == PetSpecies.Hazen)
                        {
                            StartHazenActivityInternal(pet, rt, HazenActivity.LandingCelebrate, 0.95);
                        }
                        if (!string.IsNullOrWhiteSpace(arrivalSpeech))
                            TriggerSpeech(pet.Id, arrivalSpeech, "sparkle", 2.2);
                    }
                    else
                    {
                        rt.IsFalling = true;
                        rt.FallStartY = pet.PositionY;
                        rt.AnimationState = PetAnimationState.Dragged;
                        TriggerSpeech(pet.Id, "Á! Hụt mất rồi!", null, 1.8);
                    }
                }
                continue;
            }

            // Window Perching roaming along top edge of an open Windows app (CR-020)
            if (rt.IsPerchedOnWindow)
            {
                rt.IsFlying = false;
                var currentWin = TrackSupport(openWindows, pet, rt, size);
                rt.PerchRemainingSeconds -= dt;
                if (!currentWin.HasValue || rt.PerchRemainingSeconds <= 0)
                {
                    var lost = !currentWin.HasValue;
                    LeaveWindow(pet, rt, floorY, !lost);
                    if (lost)
                    {
                        rt.DynamicTiltDegrees = rt.FacingRight ? 16 : -16;
                        TriggerSpeech(pet.Id, "Á! Mất chỗ đứng rồi!", null, 1.8);
                    }
                    continue;
                }

                var w = currentWin.Value;
                rt.Support = w;
                rt.PerchWindowLeft = w.Left;
                rt.PerchWindowRight = w.Right;
                rt.PerchWindowTop = w.Top;
                pet.PositionY = GetWindowPerchY(pet, w.Top, workArea, floorY);

                var winMinX = Math.Clamp(w.Left + 8.0, workArea.Left, maxX);
                var winMaxX = Math.Clamp(w.Right - size - 8.0, winMinX, maxX);

                pet.PositionX = Math.Clamp(pet.PositionX, winMinX, winMaxX);
                if (WindowActivity(pet, rt, pets, w, openWindows, workArea, dt)) continue;

                // If walking along this ledge to leap onto a higher nearby window, walk to the launch point then jump!
                if (rt.DestinationKind == PetDestinationKind.WindowPerch && rt.DestinationWindow is WindowPlatformRect nextWin)
                {
                    if (!CanReachFrom(pet, w, nextWin) || (rt.DestinationTimeoutSeconds -= dt) <= 0)
                    {
                        ClearDestination(rt);
                        continue;
                    }
                    var nextMinX = Math.Clamp(nextWin.Left + 8.0, workArea.Left, maxX);
                    var nextMaxX = Math.Clamp(nextWin.Right - size - 8.0, nextMinX, maxX);
                    var targetLandX = Math.Clamp(rt.DestinationX, nextMinX, nextMaxX);
                    var launchX = Math.Clamp(targetLandX, winMinX, winMaxX);
                    var dxLaunch = launchX - pet.PositionX;
                    if (Math.Abs(dxLaunch) <= 16.0)
                    {
                        if (!CanFly(pet) && Math.Abs(targetLandX - pet.PositionX) > MaxGroundJumpHorizGapPx + size + 16)
                        {
                            rt.Gesture = WindowGesture.Yield;
                            rt.VelocityX = rt.HopOffsetY = 0;
                            rt.AnimationState = PetAnimationState.Idle;
                            continue;
                        }
                        var targetLandY = GetWindowPerchY(pet, nextWin.Top, workArea, floorY);
                        StartJumpClimb(pet, rt, targetLandX, targetLandY);
                        continue;
                    }
                    var dir = Math.Sign(dxLaunch);
                    rt.VelocityX = dir * agePace * WalkSpeedPxPerSec * 1.25;
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, winMinX, winMaxX);
                    rt.FacingRight = dir > 0;
                    UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.1);
                    rt.AnimationState = PetAnimationState.Walk;
                    continue;
                }

                rt.AiNextActionInSeconds -= dt;
                if (rt.AiNextActionInSeconds <= 0)
                {
                    var roll = _random.NextDouble();
                    var hopWindowChance = pet.Species == PetSpecies.Pepe ? 0.50 : pet.Species == PetSpecies.Hazen ? 0.45 : 0.36;
                    if (roll < hopWindowChance && openWindows is { Count: > 1 } &&
                        FindReachableWindowFrom(pet, openWindows, workArea, floorY, w) is WindowPlatformRect stepWin)
                    {
                        WalkPetToWindow(pet, rt, stepWin, workArea);
                        rt.DestinationArrivalSpeech = "Qua bên này quậy tiếp~";
                        continue;
                    }
                    var walkChance = pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? 0.86 : 0.65;
                    if (roll < walkChance)
                    {
                        var pace = pet.Species switch
                        {
                            PetSpecies.Dog => 1.3,
                            PetSpecies.Pepe => 1.28,
                            PetSpecies.Hazen => 1.0,
                            PetSpecies.Fox => 1.15,
                            PetSpecies.Penguin => 1.05,
                            _ => .72
                        };
                        rt.TargetVelocityX = (_random.Next(2) == 0 ? 1 : -1) * agePace * WalkSpeedPxPerSec * pace;
                        rt.AnimationState = PetAnimationState.Walk;
                    }
                    else
                    {
                        rt.TargetVelocityX = 0;
                        rt.AnimationState = PetAnimationState.Idle;
                    }
                    rt.AiNextActionInSeconds = pet.Species == PetSpecies.Pepe
                        ? 0.9 + _random.NextDouble() * 1.1
                        : pet.Species == PetSpecies.Hazen
                            ? 1.2 + _random.NextDouble() * 1.4
                            : 2.0 + _random.NextDouble() * 2.8;
                }

                rt.VelocityX += (rt.TargetVelocityX - rt.VelocityX) * Math.Min(1.0, dt * 5.0);
                if (Math.Abs(rt.VelocityX) > 3.0 && winMaxX > winMinX + 4.0)
                {
                    pet.PositionX += rt.VelocityX * dt;
                    if (rt.Gesture == WindowGesture.Yield && (pet.PositionX <= winMinX || pet.PositionX >= winMaxX))
                    {
                        pet.PositionX = Math.Clamp(pet.PositionX, winMinX, winMaxX);
                        rt.VelocityX = rt.TargetVelocityX = 0;
                    }
                    else if (pet.PositionX <= winMinX)
                    {
                        pet.PositionX = winMinX;
                        rt.VelocityX = Math.Abs(rt.VelocityX);
                        rt.TargetVelocityX = Math.Abs(rt.TargetVelocityX);
                    }
                    else if (pet.PositionX >= winMaxX)
                    {
                        pet.PositionX = winMaxX;
                        rt.VelocityX = -Math.Abs(rt.VelocityX);
                        rt.TargetVelocityX = -Math.Abs(rt.TargetVelocityX);
                    }
                    rt.FacingRight = rt.VelocityX > 0;
                    UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 0.9);
                    rt.AnimationState = PetAnimationState.Walk;
                }
                else
                {
                    rt.VelocityX = 0;
                    rt.HopOffsetY *= Math.Max(0.0, 1.0 - dt * 12.0);
                    if (rt.AnimationState == PetAnimationState.Walk) rt.AnimationState = PetAnimationState.Idle;
                }
                continue;
            }

            if (rt.ActionLockRemainingSeconds > 0)
            {
                if (rt.ActiveQuirkEffect == "flight")
                {
                    // Graceful soaring mini-flight loop for Bird & high-hop for Bunny!
                    var flightSpan = pet.Species == PetSpecies.Bird ? 2.8 : 1.8;
                    var progress = Math.Clamp(1.0 - rt.QuirkRemainingSeconds / flightSpan, 0.0, 1.0);
                    var arc = Math.Sin(progress * Math.PI);
                    rt.HopOffsetY = -arc * LifeStageProfile.For(pet.Stage).Bounce * (pet.Species == PetSpecies.Bird ? 52.0 : 32.0);
                    if (pet.Species == PetSpecies.Bird)
                    {
                        var glideDir = rt.FacingRight ? 1.0 : -1.0;
                        pet.PositionX = Math.Clamp(pet.PositionX + glideDir * 48.0 * dt, workArea.Left, maxX);
                    }
                }
                else
                {
                    rt.HopOffsetY *= Math.Max(0.0, 1.0 - dt * 12.0);
                }
                continue;
            }

            // Periodic Species Quirk signature skill (CR-020)
            if (!pet.IsSick && !Ball.IsActive && !Laser.IsActive)
            {
                rt.NextQuirkInSeconds -= dt;
                if (rt.NextQuirkInSeconds <= 0)
                {
                    rt.NextQuirkInSeconds = 18.0 + _random.NextDouble() * 18.0;
                    if (pet.Species == PetSpecies.Capybara && pet.PositionY < floorY - 2.0)
                    {
                        WalkPetToGroundSleep(pet, rt, floorY, 3.8, "Thiền chill quá~", "zen");
                    }
                    else
                    {
                        TriggerSpeciesQuirk(pet, rt);
                    }
                    continue;
                }
            }

            // Autonomous walk to Food Tray when hungry and tray has food (CR-008)
            if (foodTray is { IsVisible: true, ServingsRemaining: > 0, FoodType: not null } &&
                pet.Satiety <= AutoEatSatietyThreshold &&
                (!pet.LastFedAtUtc.HasValue || (now - pet.LastFedAtUtc.Value) >= PetCareService.FeedCooldown))
            {
                var trayCenterX = foodTray.PositionX + FoodTrayWidthPx / 2.0;
                var trayCenterY = foodTray.PositionY + FoodTrayHeightPx / 2.0;
                var petCenterX = pet.PositionX + size / 2.0;
                var petCenterY = pet.PositionY + size / 2.0;
                var dx = trayCenterX - petCenterX;
                var dy = trayCenterY - petCenterY;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                var eatReach = size * 0.48 + FoodTrayWidthPx * 0.45;

                if (dist <= eatReach)
                {
                    var feedRes = _careService.Feed(pet, foodTray.FoodType.Value);
                    if (feedRes.Succeeded)
                    {
                        foodTray.ServingsRemaining = Math.Max(0, foodTray.ServingsRemaining - 1);
                        rt.HopOffsetY = 0;
                        TriggerActionAnimation(pet.Id, PetAnimationState.Eat, 1.8, PetFacingAngle.Front);
                        TriggerSpeech(pet.Id, feedRes.SpeechBubble ?? "Măm măm ngon quá!", feedRes.Evolved ? "sparkle" : "heart", 3.0);
                        continue;
                    }
                }
                else
                {
                    var invDist = dist > 0.001 ? 1.0 / dist : 0.0;
                    rt.VelocityX = dx * invDist * (WalkSpeedPxPerSec * 1.45);
                    rt.VelocityY = dy * invDist * (WalkSpeedPxPerSec * 1.25);
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    pet.PositionY = Math.Clamp(pet.PositionY + rt.VelocityY * dt, minRoamY, floorY);
                    UpdateFacingFromVelocity(rt);
                    UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.3);
                    rt.AnimationState = PetAnimationState.Walk;
                    continue;
                }
            }

            // Gradual walk toward a chosen destination (House, Sleep Bed, Bath Tub, or Window Perch) — zero teleport!
            if (rt.DestinationKind != PetDestinationKind.None)
            {
                rt.DestinationTimeoutSeconds -= dt;
                bool validDest = !pet.IsSick && !Ball.IsActive && !Laser.IsActive && rt.DestinationTimeoutSeconds > 0;
                double destX = rt.DestinationX;
                double destY = rt.DestinationY;

                if (validDest)
                {
                    switch (rt.DestinationKind)
                    {
                        case PetDestinationKind.House:
                            if (house is not { IsVisible: true }) validDest = false;
                            else
                            {
                                destX = Math.Clamp(house.PositionX + Math.Max(0, (HouseWidthPx - size) / 2.0), workArea.Left, maxX);
                                destY = Math.Clamp(house.PositionY + Math.Max(0, HouseHeightPx - size), workArea.Top, floorY);
                            }
                            break;
                        case PetDestinationKind.SleepBed:
                            if (sleepBed is not { IsVisible: true } || pets.Any(p => p.IsOnSleepBed)) validDest = false;
                            else
                            {
                                destX = Math.Clamp(sleepBed.PositionX + (SleepBedWidthPx - size) / 2.0, workArea.Left, maxX);
                                destY = Math.Clamp(sleepBed.PositionY + SleepBedHeightPx - size - 4.0, workArea.Top, floorY);
                            }
                            break;
                        case PetDestinationKind.BathTub:
                            if (bathTub is not { IsVisible: true } || pets.Any(p => GetOrCreateRuntime(p).IsBathing)) validDest = false;
                            else
                            {
                                destX = Math.Clamp(bathTub.PositionX + (BathTubWidthPx - size) / 2.0, workArea.Left, maxX);
                                destY = Math.Clamp(bathTub.PositionY + BathTubHeightPx - size - 8.0, workArea.Top, floorY);
                            }
                            break;
                        case PetDestinationKind.GroundSleep:
                            destX = Math.Clamp(rt.DestinationX, workArea.Left, maxX);
                            destY = floorY;
                            break;
                        case PetDestinationKind.WindowPerch:
                            if (rt.DestinationWindow is not WindowPlatformRect targetWin) validDest = false;
                            else if (rt.PepeWalkingToWallEdge || rt.HazenWalkingToWallEdge)
                            {
                                var climbSide = rt.PepeWalkingToWallEdge ? rt.PepeTargetWallSide : rt.HazenTargetWallSide;
                                var landX = climbSide < 0 ? targetWin.Left + 8 : targetWin.Right - size - 8;
                                if (frames is null ||
                                    !HasLanding(openWindows, targetWin, landX, size) ||
                                    !SideClear(frames, targetWin, climbSide, floorY, size, workArea))
                                {
                                    validDest = false;
                                }
                                else
                                {
                                    var outside = climbSide < 0 ? targetWin.Left - size : targetWin.Right;
                                    destX = Math.Clamp(outside, workArea.Left, maxX);
                                    destY = floorY;
                                }
                            }
                            else if (!HasLanding(openWindows, targetWin, destX, size))
                                validDest = false;
                            else
                            {
                                var wMinX = Math.Clamp(targetWin.Left + 8.0, workArea.Left, maxX);
                                var wMaxX = Math.Clamp(targetWin.Right - size - 8.0, wMinX, maxX);
                                destX = Math.Clamp(destX, wMinX, wMaxX);
                                destY = GetWindowPerchY(pet, targetWin.Top, workArea, floorY);
                            }
                            break;
                    }
                }

                if (!validDest)
                {
                    ClearDestination(rt);
                }
                else if (rt.DestinationKind == PetDestinationKind.WindowPerch && (rt.PepeWalkingToWallEdge || rt.HazenWalkingToWallEdge) && rt.DestinationWindow is WindowPlatformRect wallWin)
                {
                    var climbSide = rt.PepeWalkingToWallEdge ? rt.PepeTargetWallSide : rt.HazenTargetWallSide;
                    if (Math.Abs(destX - pet.PositionX) <= 16.0)
                    {
                        GrabEdge(pet, rt, wallWin, climbSide, workArea);
                        continue;
                    }
                    var dir = Math.Sign(destX - pet.PositionX);
                    var walkSpeed = agePace * WalkSpeedPxPerSec * (pet.Species == PetSpecies.Hazen ? 1.65 : 1.95);
                    rt.VelocityX = dir * walkSpeed;
                    rt.VelocityY = 0;
                    pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                    pet.PositionY = Math.Clamp(pet.PositionY, minRoamY, floorY);
                    UpdateFacingFromVelocity(rt);
                    UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.25);
                    rt.AnimationState = PetAnimationState.Walk;
                    continue;
                }
                else if (rt.DestinationKind == PetDestinationKind.WindowPerch && !CanFly(pet))
                {
                    // Ground pets walk horizontally along the ground underneath the reachable window, then leap in a parabolic arc!
                    var maxJumpHeight = pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? 420.0 : MaxGroundJumpHeightPx;
                    var rise = pet.PositionY - destY;
                    if (rise > maxJumpHeight + 12.0)
                    {
                        ClearDestination(rt);
                    }
                    else if (Math.Abs(destX - pet.PositionX) <= 22.0)
                    {
                        StartJumpClimb(pet, rt, destX, destY);
                        continue;
                    }
                    else
                    {
                        var dir = Math.Sign(destX - pet.PositionX);
                        var walkSpeed = agePace * WalkSpeedPxPerSec * (pet.Species == PetSpecies.Pepe ? 1.9 : pet.Species == PetSpecies.Hazen ? 1.6 : 1.4);
                        rt.VelocityX = dir * walkSpeed;
                        rt.VelocityY = 0;
                        pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                        pet.PositionY = Math.Clamp(pet.PositionY, minRoamY, floorY);
                        UpdateFacingFromVelocity(rt);
                        UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.2);
                        rt.AnimationState = PetAnimationState.Walk;
                        continue;
                    }
                }
                else
                {
                    var ddx = destX - pet.PositionX;
                    var ddy = destY - pet.PositionY;
                    var ddist = Math.Sqrt(ddx * ddx + ddy * ddy);
                    var stepSpeed = agePace * WalkSpeedPxPerSec * 1.5;
                    var maxStep = stepSpeed * dt;

                    if (ddist <= Math.Max(12.0, maxStep))
                    {
                        var kind = rt.DestinationKind;
                        var arrivalSpeech = rt.DestinationArrivalSpeech;
                        var arrivalQuirk = rt.DestinationArrivalQuirk;
                        var sleepDuration = rt.DestinationSleepDuration;
                        var targetWin = rt.DestinationWindow;
                        ClearDestination(rt);

                        if (kind == PetDestinationKind.GroundSleep)
                        {
                            pet.PositionY = floorY;
                            rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
                            rt.FacingAngle = PetFacingAngle.Front;
                            rt.AnimationState = PetAnimationState.Sleep;
                            var napSec = sleepDuration > 0 ? sleepDuration : 4.5;
                            rt.AiNextActionInSeconds = napSec;
                            if (!string.IsNullOrWhiteSpace(arrivalQuirk))
                            {
                                rt.ActiveQuirkEffect = arrivalQuirk;
                                rt.QuirkRemainingSeconds = napSec;
                            }
                            if (!string.IsNullOrWhiteSpace(arrivalSpeech) || !string.IsNullOrWhiteSpace(arrivalQuirk))
                            {
                                TriggerActionAnimation(pet.Id, PetAnimationState.Sleep, napSec, PetFacingAngle.Front);
                                if (!string.IsNullOrWhiteSpace(arrivalSpeech))
                                    TriggerSpeech(pet.Id, arrivalSpeech, arrivalQuirk == "zen" ? "heart" : null, Math.Min(3.0, napSec));
                            }
                        }
                        else if (kind == PetDestinationKind.House && house is { IsVisible: true })
                        {
                            SendPetToHouse(pet, house);
                        }
                        else if (kind == PetDestinationKind.SleepBed && sleepBed is { IsVisible: true })
                        {
                            SendPetToSleepBed(pet, sleepBed);
                            if (!string.IsNullOrWhiteSpace(arrivalSpeech))
                                TriggerSpeech(pet.Id, arrivalSpeech, "heart", 2.8);
                        }
                        else if (kind == PetDestinationKind.BathTub && bathTub is { IsVisible: true })
                        {
                            StartPetBath(pet, bathTub);
                            if (!string.IsNullOrWhiteSpace(arrivalSpeech))
                                TriggerSpeech(pet.Id, arrivalSpeech, "sparkle", 2.8);
                        }
                        else if (kind == PetDestinationKind.WindowPerch && targetWin.HasValue)
                        {
                            PerchPetOnWindow(pet, rt, targetWin.Value, workArea);
                            if (!string.IsNullOrWhiteSpace(arrivalSpeech))
                                TriggerSpeech(pet.Id, arrivalSpeech, "sparkle", 2.4);
                        }
                        continue;
                    }
                    else
                    {
                        var inv = 1.0 / ddist;
                        rt.VelocityX = ddx * inv * stepSpeed;
                        rt.VelocityY = ddy * inv * stepSpeed;
                        pet.PositionX = Math.Clamp(pet.PositionX + rt.VelocityX * dt, workArea.Left, maxX);
                        var destMinY = (CanFly(pet) || rt.DestinationKind == PetDestinationKind.GroundSleep)
                            ? workArea.Top
                            : Math.Min(minRoamY, destY);
                        pet.PositionY = Math.Clamp(pet.PositionY + rt.VelocityY * dt, destMinY, floorY);
                        UpdateFacingFromVelocity(rt);
                        if (CanFly(pet) && (ddy < -8.0 || pet.PositionY < floorY - 4.0))
                        {
                            rt.IsFlying = true;
                            rt.HopOffsetY = 0;
                        }
                        else
                        {
                            UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.2);
                        }
                        rt.AnimationState = PetAnimationState.Walk;
                        continue;
                    }
                }
            }

            // Ground pets should never hover freely above their ground strip when not perched/jumping/falling
            if (!CanFly(pet) && pet.PositionY < minRoamY - 2.0)
            {
                rt.IsFalling = true;
                rt.FallStartY = pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? pet.PositionY : floorY;
                rt.VelocityY = 0;
                continue;
            }

            // Smooth eased multi-angle 2D autonomous roaming (FR-009, CR-003, CR-004, CR-013)
            rt.AiNextActionInSeconds -= dt;
            if (rt.AiNextActionInSeconds <= 0)
            {
                // Flying pets can fly to any open window; ground pets only jump-climb nearby reachable windows!
                var windowChance = pet.Species == PetSpecies.Pepe ? 0.44 : pet.Species == PetSpecies.Hazen ? 0.40 : 0.09;
                if (pet.Stage != GrowthStage.Newborn && !pet.IsSick && openWindows is { Count: > 0 } && _random.NextDouble() < windowChance)
                {
                    if (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen && frames != null)
                    {
                        // Catch or sprint to a real frame edge within generous reach!
                        if (FindWallClimbTarget(pet, frames, openWindows, workArea, floorY, maxHorizDistance: 720.0) is var (win, side))
                        {
                            var standX = side < 0 ? win.Left - size : win.Right;
                            if (Math.Abs(pet.PositionX - standX) <= 22.0)
                            {
                                GrabEdge(pet, rt, win, side, workArea);
                            }
                            else if (pet.Species == PetSpecies.Pepe)
                            {
                                WalkPepeToWallEdge(pet, rt, win, side, workArea);
                            }
                            else
                            {
                                WalkHazenToWallEdge(pet, rt, win, side, workArea);
                            }
                            continue;
                        }
                    }
                    if (FindReachableWindowFrom(pet, openWindows, workArea, floorY, currentLedge: null) is WindowPlatformRect chosen)
                    {
                        WalkPetToWindow(pet, rt, chosen, workArea);
                        continue;
                    }
                }
                else if (!pet.IsSick && sleepBed is { IsVisible: true } && _random.NextDouble() < (activeSeason == SeasonThemeMode.Winter ? 0.14 : 0.07))
                {
                    // Walk smoothly onto the cozy sleep bed if nobody else is sleeping on it
                    if (!pets.Any(p => p.IsOnSleepBed))
                    {
                        WalkPetToSleepBed(
                            pet,
                            sleepBed,
                            activeSeason == SeasonThemeMode.Winter ? "Trời đông lạnh quá, lên nệm ấm~" : null);
                        continue;
                    }
                }
                else if (!pet.IsSick && activeSeason == SeasonThemeMode.Summer && bathTub is { IsVisible: true } && _random.NextDouble() < 0.07)
                {
                    if (!pets.Any(p => GetOrCreateRuntime(p).IsBathing))
                    {
                        WalkPetToBathTub(pet, bathTub, "Nắng hè nóng quá, tắm mát thôi~");
                        continue;
                    }
                }
                else if (!pet.IsSick && activeSeason is SeasonThemeMode.Spring or SeasonThemeMode.Autumn && rt.SpeechText is null && _random.NextDouble() < 0.05)
                {
                    rt.ActiveQuirkEffect = "sparkle";
                    rt.QuirkRemainingSeconds = 2.0;
                    TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.4, PetFacingAngle.Front);
                    TriggerSpeech(
                        pet.Id,
                        activeSeason == SeasonThemeMode.Spring ? "Hoa đào rơi đẹp quá~" : "Lá phong bay đẹp ghê~",
                        "sparkle",
                        2.5);
                    continue;
                }

                if (TryTriggerPepeAutonomousActivity(pet, rt, floorY, workArea))
                {
                    continue;
                }

                if (TryTriggerHazenAutonomousActivity(pet, rt, floorY, workArea))
                {
                    continue;
                }

                ChooseNextAutonomousBehavior(pet, rt, minRoamY, floorY);
            }

            // Smooth ease-in / ease-out velocity interpolation
            var easeFactor = Math.Min(1.0, dt * 5.2);
            rt.VelocityX += (rt.TargetVelocityX - rt.VelocityX) * easeFactor;
            rt.VelocityY += (rt.TargetVelocityY - rt.VelocityY) * easeFactor;

            var speedSq = rt.VelocityX * rt.VelocityX + rt.VelocityY * rt.VelocityY;
            if (speedSq > 9.0)
            {
                pet.PositionX += rt.VelocityX * dt;
                pet.PositionY += rt.VelocityY * dt;

                if (pet.PositionX <= workArea.Left)
                {
                    pet.PositionX = workArea.Left;
                    rt.VelocityX = Math.Abs(rt.VelocityX);
                    rt.TargetVelocityX = Math.Abs(rt.TargetVelocityX);
                }
                else if (pet.PositionX >= maxX)
                {
                    pet.PositionX = maxX;
                    rt.VelocityX = -Math.Abs(rt.VelocityX);
                    rt.TargetVelocityX = -Math.Abs(rt.TargetVelocityX);
                }

                if (pet.PositionY <= minRoamY)
                {
                    // A flyer may start above its ordinary roaming band after a high ledge disappears.
                    pet.PositionY = isWinged
                        ? Math.Min(minRoamY, Math.Max(workArea.Top, pet.PositionY - rt.VelocityY * dt) + 85 * dt)
                        : minRoamY;
                    rt.VelocityY = Math.Abs(rt.VelocityY);
                    rt.TargetVelocityY = Math.Abs(rt.TargetVelocityY);
                }
                else if (pet.PositionY >= floorY)
                {
                    pet.PositionY = floorY;
                    rt.VelocityY = -Math.Abs(rt.VelocityY);
                    rt.TargetVelocityY = -Math.Abs(rt.TargetVelocityY);
                }

                UpdateFacingFromVelocity(rt);
                if (CanFly(pet) && !pet.IsSick && (pet.PositionY < flightFloorThreshold || rt.VelocityY < -12.0))
                {
                    rt.IsFlying = true;
                    rt.HopOffsetY = 0;
                }
                else
                {
                    rt.IsFlying = false;
                    UpdateWalkHopArc(pet, rt, dt, speedMultiplier: 1.0);
                }
                rt.AnimationState = pet.IsSick ? PetAnimationState.Sick : PetAnimationState.Walk;
            }
            else
            {
                rt.VelocityX = 0;
                rt.VelocityY = 0;
                rt.HopOffsetY *= Math.Max(0.0, 1.0 - dt * 12.0);
                if (rt.IsFlying) rt.HopOffsetY = 0;
                if (pet.IsSick)
                {
                    rt.AnimationState = PetAnimationState.Sick;
                    rt.FacingAngle = PetFacingAngle.Front;
                }
                else if (rt.AnimationState != PetAnimationState.Sleep)
                {
                    rt.AnimationState = PetAnimationState.Idle;
                }
            }
            }
            finally
            {
                if (pet.Species == PetSpecies.Pepe)
                {
                    UpdatePepeWalkStrideAndBraking(pet, rt, dt, prevX, prevY, floorY, workArea);
                }
                else if (pet.Species == PetSpecies.Hazen)
                {
                    UpdateHazenWalkStride(pet, rt, dt, prevX, prevY, floorY, workArea);
                }
            }
        }

        if (CurrentRide != null)
        {
            foreach (var pet in pets)
            {
                var r = GetOrCreateRuntime(pet);
                if (!r.OnRide && !r.IsDragging && !r.IsFalling && !r.IsBathing && !r.IsPerchedOnWindow && !r.DestinationWindow.HasValue &&
                    !pet.IsInHouse && !pet.IsOnSleepBed && !r.StackedOnPetId.HasValue && pet.IsAlive)
                    KeepClear(pet,r,workArea,false,dt);
            }
        }

        // Final pass: lock all Mochi-Stack riders seamlessly onto their host's updated position (zero lag!)
        var hostsWithRiders = new HashSet<Guid>();
        for (int pass = 0; pass < MaxMochiStackHeight; pass++)
        {
            foreach (var pet in pets)
            {
                if (!_runtimes.TryGetValue(pet.Id, out var riderRt) || !riderRt.StackedOnPetId.HasValue) continue;
                var host = pets.FirstOrDefault(p => p.Id == riderRt.StackedOnPetId.Value);
                if (host is not null && host.IsAlive)
                {
                    if (host.PositionY + GetPetSize(host) * GetStackCrownRatio(host, GetOrCreateRuntime(host).AnimationState)
                        - GetPetSize(pet) * GetStackFootRatio(pet) < workArea.Top)
                    {
                        UnstackPetAndChildren(pet.Id, pets, workArea);
                        LeaveWindow(pet, riderRt, workArea.Bottom - GetPetSize(pet), true);
                        continue;
                    }
                    hostsWithRiders.Add(host.Id);
                    SyncStackedPosition(pet, riderRt, host);
                }
            }
        }

        // Prevent a lower host's umbrella from poking through a rider stacked on its head; let the top rider hold it instead.
        if (hostsWithRiders.Count > 0)
        {
            foreach (var pet in pets)
            {
                if (!_runtimes.TryGetValue(pet.Id, out var rt)) continue;
                if (hostsWithRiders.Contains(pet.Id))
                {
                    rt.UnderUmbrella = false;
                }
                else if (rt.StackedOnPetId.HasValue)
                {
                    rt.UnderUmbrella = false;
                }
            }
        }

        // Pair social interaction between alive, healthy hatched pets when not playing ball (FR-009, BR-008)
        var pairInteractions = (!Ball.IsActive && !Laser.IsActive && ballCatcherId is null)
            ? ProcessPairInteractions(pets, now, workArea, frames)
            : 0;

        // Solid-body collision: prevent pets from walking through each other (jump-dodge or bump recoil)
        ResolvePetCollisions(pets, dt, workArea, now, _prevCenterX);

        return new WorldStepSummary(pairInteractions, ballCatcherId, ballRewardGranted);
    }

    private static WindowPlatformRect? FindPerchWindowAt(
        IReadOnlyList<WindowPlatformRect> windows,
        double petCenterX,
        double petBottomY,
        double toleranceAbove,
        double toleranceBelow)
    {
        WindowPlatformRect? best = null;
        double bestDist = double.MaxValue;
        foreach (var win in windows)
        {
            if (petCenterX < win.Left + 8 || petCenterX > win.Right - 8) continue;
            var diff = petBottomY - win.Top;
            if (diff >= -toleranceAbove && diff <= toleranceBelow)
            {
                var abs = Math.Abs(diff);
                if (abs < bestDist)
                {
                    bestDist = abs;
                    best = win;
                }
            }
        }
        return best;
    }

    private static WindowPlatformRect? FindTrackedPerchWindow(
        IReadOnlyList<WindowPlatformRect> windows,
        PetRuntimeState rt,
        double petCenterX)
    {
        if (!rt.PerchWindowTop.HasValue || !rt.PerchWindowLeft.HasValue || !rt.PerchWindowRight.HasValue)
        {
            return null;
        }

        WindowPlatformRect? best = null;
        double bestScore = double.MaxValue;
        foreach (var win in windows)
        {
            if (win.Id != 0) continue;
            // The window only keeps supporting the pet if the pet's body is still over its top edge.
            if (petCenterX < win.Left + 4.0 || petCenterX > win.Right - 4.0) continue;
            var topDiff = Math.Abs(win.Top - rt.PerchWindowTop.Value);
            if (topDiff <= 18.0 && topDiff < bestScore)
            {
                bestScore = topDiff;
                best = win;
            }
        }
        return best;
    }

    private void PerchPetOnWindow(PetEntity pet, PetRuntimeState rt, WindowPlatformRect win, WorkAreaRect workArea)
    {
        var size = GetPetSize(pet);
        var maxX = Math.Max(workArea.Left, workArea.Right - size);
        var floorY = Math.Max(workArea.Top, workArea.Bottom - size);

        var winMinX = Math.Clamp(win.Left + 8.0, workArea.Left, maxX);
        var winMaxX = Math.Clamp(win.Right - size - 8.0, winMinX, maxX);

        pet.PositionX = Math.Clamp(pet.PositionX, winMinX, winMaxX);
        pet.PositionY = GetWindowPerchY(pet, win.Top, workArea, floorY);
        rt.IsFalling = false;
        rt.IsFlying = false;
        rt.VelocityX = 0;
        rt.VelocityY = 0;
        rt.TargetVelocityX = 0;
        rt.TargetVelocityY = 0;
        ClearDestination(rt);
        rt.Support = win;
        bool detailedSeat = (PepePoseResolver.UsesDetailedSheet(pet) || HazenPoseResolver.UsesDetailedSheet(pet)) &&
                            !pet.IsSick && pet.Stage != GrowthStage.Newborn;
        rt.Gesture = detailedSeat ? WindowGesture.Sit : WindowGesture.None;
        rt.HopOffsetY = rt.PerchAge = rt.DodgeCooldown = rt.BalanceSeconds = 0;
        rt.GestureSeconds = detailedSeat ? 3.8 : 0;
        rt.SkipInitialLanding = false;
        rt.AiNextActionInSeconds = detailedSeat ? 1.6 : 1.2;
        rt.IsPerchedOnWindow = true;
        rt.PerchWindowLeft = win.Left;
        rt.PerchWindowRight = win.Right;
        rt.PerchWindowTop = win.Top;
        rt.PerchRemainingSeconds = (detailedSeat ? 14.0 : 10.0) + _random.NextDouble() * (detailedSeat ? 14.0 : 12.0);
        rt.AnimationState = PetAnimationState.Idle;
    }

    private void ChooseNextAutonomousBehavior(PetEntity pet, PetRuntimeState rt, double minRoamY, double floorY)
    {
        if (pet.IsSick)
        {
            rt.TargetVelocityX = 0;
            rt.TargetVelocityY = 0;
            rt.FacingAngle = PetFacingAngle.Front;
            rt.AnimationState = PetAnimationState.Sick;
            rt.AiNextActionInSeconds = 3.0 + _random.NextDouble() * 3.0;
            return;
        }

        // Species personality speed multiplier (Pepe is lively & mischievous!)
        var speedMod = pet.Species switch
        {
            PetSpecies.Capybara => 0.72,
            PetSpecies.Pepe => 1.42,
            PetSpecies.Panda => 0.82,
            PetSpecies.Bunny or PetSpecies.Fox => 1.15,
            _ => 1.0
        };

        var age = LifeStageProfile.For(pet.Stage);
        speedMod *= age.Pace;

        var trait = Temperament.Of(pet.Id);
        speedMod *= trait switch { "Tinh nghịch" => 1.2, "Nhút nhát" => 0.85, "Thích ngủ" => 0.78, _ => 1 };
        var roll = _random.NextDouble();
        roll = Math.Clamp(roll + age.RestBias, 0, 1);
        if (pet.Species == PetSpecies.Pepe)
        {
            // Keep Pepe energetic & constantly roaming, rarely standing still!
            roll *= 0.82;
        }
        else if (trait == "Thích ngủ" || Sky.Night)
        {
            roll = Math.Min(1, roll + 0.14);
        }
        if (trait == "Tò mò" && roll < 0.24) roll = 0.56;
        var paceWindow = pet.Species == PetSpecies.Pepe ? 0.55 : 1.0;
        if (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen)
        {
            // Pepe & Hazen walk strictly horizontally along the grass at floorY — never floating up into the sky!
            if (roll < 0.78)
            {
                var dirX = _random.Next(2) == 0 ? 1.0 : -1.0;
                var strideScale = roll < 0.45 ? 1.0 : 0.82;
                rt.TargetVelocityX = dirX * WalkSpeedPxPerSec * speedMod * strideScale;
                rt.TargetVelocityY = 0;
                rt.FacingRight = dirX > 0;
                rt.FacingAngle = PetFacingAngle.ThreeQuarterFront;
                rt.AnimationState = PetAnimationState.Walk;
                rt.AiNextActionInSeconds = (1.8 + _random.NextDouble() * 2.4) * paceWindow;
            }
            else if (roll < 0.90)
            {
                rt.TargetVelocityX = 0;
                rt.TargetVelocityY = 0;
                rt.FacingAngle = PetFacingAngle.Front;
                rt.AnimationState = PetAnimationState.Idle;
                rt.AiNextActionInSeconds = (1.6 + _random.NextDouble() * 2.0) * paceWindow;
            }
            else
            {
                WalkPetToGroundSleep(pet, rt, floorY, (3.5 + _random.NextDouble() * 3.0) * (1 + age.RestBias * 2));
            }
            return;
        }

        if (roll < 0.30)
        {
            // Smooth horizontal stroll using cohesive 3/4 Front angle (CR-004, CR-013)
            var dirX = _random.Next(2) == 0 ? 1.0 : -1.0;
            rt.TargetVelocityX = dirX * WalkSpeedPxPerSec * speedMod;
            rt.TargetVelocityY = 0;
            rt.FacingRight = dirX > 0;
            rt.FacingAngle = PetFacingAngle.ThreeQuarterFront;
            rt.AnimationState = PetAnimationState.Walk;
            rt.AiNextActionInSeconds = (2.0 + _random.NextDouble() * 2.6) * paceWindow;
        }
        else if (roll < 0.56)
        {
            // Upward / diagonal back exploration (Back angle)
            var dirX = (_random.Next(3) - 1) * 0.6;
            var dirY = pet.PositionY <= minRoamY + 20 ? 1.0 : -1.0;
            rt.TargetVelocityX = dirX * WalkSpeedPxPerSec * speedMod;
            rt.TargetVelocityY = dirY * WalkSpeedPxPerSec * 0.72 * speedMod;
            rt.AnimationState = PetAnimationState.Walk;
            rt.AiNextActionInSeconds = (1.8 + _random.NextDouble() * 2.4) * paceWindow;
        }
        else if (roll < 0.78)
        {
            // Diagonal forward scuttle-hop (ThreeQuarterFront angle)
            var dirX = _random.Next(2) == 0 ? 1.0 : -1.0;
            var dirY = pet.PositionY >= floorY - 12 ? -0.75 : 0.75;
            rt.TargetVelocityX = dirX * WalkSpeedPxPerSec * 0.85 * speedMod;
            rt.TargetVelocityY = dirY * WalkSpeedPxPerSec * 0.65 * speedMod;
            rt.AnimationState = PetAnimationState.Walk;
            rt.AiNextActionInSeconds = (1.8 + _random.NextDouble() * 2.4) * paceWindow;
        }
        else if (roll < 0.90)
        {
            // Gentle brake & look curiously at user (Front)
            rt.TargetVelocityX = 0;
            rt.TargetVelocityY = 0;
            rt.FacingAngle = PetFacingAngle.Front;
            rt.AnimationState = PetAnimationState.Idle;
            rt.AiNextActionInSeconds = (1.8 + _random.NextDouble() * 2.2) * paceWindow;
        }
        else
        {
            // Walk down to the ground before curling up to sleep (never sleep floating in mid-air!)
            WalkPetToGroundSleep(pet, rt, floorY, (3.5 + _random.NextDouble() * 3.0) * (1 + age.RestBias * 2));
        }
    }

    private static void UpdateWalkHopArc(PetEntity pet, PetRuntimeState rt, double dt, double speedMultiplier)
    {
        if (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen)
        {
            rt.HopOffsetY = 0;
            return;
        }

        var hopFreq = pet.Species switch
        {
            PetSpecies.Bunny or PetSpecies.Slime => 7.4,
            PetSpecies.Pepe => 4.8,
            PetSpecies.Capybara or PetSpecies.Panda => 5.2,
            _ => 6.4
        };
        var hopHeight = pet.Species switch
        {
            PetSpecies.Slime => 10.5,
            PetSpecies.Bunny => 9.5,
            PetSpecies.Bird or PetSpecies.Dragon => 8.0,
            PetSpecies.Pepe => 3.5,
            PetSpecies.Capybara => 4.5,
            _ => 6.5
        };

        rt.MotionPhaseRadians = (rt.MotionPhaseRadians + dt * hopFreq * speedMultiplier) % (Math.PI * 2.0);
        rt.HopOffsetY = -Math.Abs(Math.Sin(rt.MotionPhaseRadians)) * hopHeight * LifeStageProfile.For(pet.Stage).Bounce;
    }

    private static void UpdateFacingFromVelocity(PetRuntimeState rt)
    {
        if (Math.Abs(rt.VelocityX) > 2.0)
        {
            rt.FacingRight = rt.VelocityX > 0;
        }

        var absX = Math.Abs(rt.VelocityX);
        var absY = Math.Abs(rt.VelocityY);

        if (rt.VelocityY < -10.0 && absY >= absX * 0.45)
        {
            rt.FacingAngle = PetFacingAngle.Back;
        }
        else if (absX > 5.0)
        {
            // Always use cohesive 3/4 Front angle when moving horizontally or diagonally (CR-004)
            rt.FacingAngle = PetFacingAngle.ThreeQuarterFront;
        }
        else
        {
            rt.FacingAngle = PetFacingAngle.Front;
        }
    }

    private int ProcessPairInteractions(
        IReadOnlyList<PetEntity> pets,
        DateTimeOffset now,
        WorkAreaRect workArea,
        IReadOnlyList<WindowPlatformRect>? frames = null)
    {
        int count = TryStartPepeHazenSpecialScenes(pets, now, workArea, frames, []);
        for (int i = 0; i < pets.Count; i++)
        {
            var a = pets[i];
            if (!a.IsAlive || a.Stage == GrowthStage.Egg || a.IsSick || a.IsInHouse) continue;
            var rtA = GetOrCreateRuntime(a);
            if (IsInPairScene(a.Id) || rtA.IsPerchedOnWindow || rtA.DestinationWindow.HasValue || rtA.IsDragging || rtA.IsFalling || rtA.IsBathing || rtA.OnRide || a.IsOnSleepBed || rtA.StackedOnPetId.HasValue) continue;

            for (int j = i + 1; j < pets.Count; j++)
            {
                var b = pets[j];
                if (!b.IsAlive || b.Stage == GrowthStage.Egg || b.IsSick || b.IsInHouse) continue;
                var rtB = GetOrCreateRuntime(b);
                if (IsInPairScene(b.Id) || rtB.IsPerchedOnWindow || rtB.DestinationWindow.HasValue || rtB.IsDragging || rtB.IsFalling || rtB.IsBathing || rtB.OnRide || b.IsOnSleepBed || rtB.StackedOnPetId.HasValue) continue;

                var sizeA = GetPetSize(a);
                var sizeB = GetPetSize(b);
                var centerAx = a.PositionX + sizeA / 2.0;
                var centerAy = a.PositionY + sizeA / 2.0;
                var centerBx = b.PositionX + sizeB / 2.0;
                var centerBy = b.PositionY + sizeB / 2.0;

                bool pepeHazen = IsPepeHazenPair(a, b);
                bool sameFloor = Math.Abs((a.PositionY + sizeA) - (b.PositionY + sizeB)) <= 12.0;
                var dx = centerAx - centerBx;
                var dy = centerAy - centerBy;
                var dist = pepeHazen && sameFloor ? Math.Abs(dx) : Math.Sqrt(dx * dx + dy * dy);
                if (dist > PairInteractionDistancePx) continue;

                var key = a.Id.CompareTo(b.Id) < 0 ? (a.Id, b.Id) : (b.Id, a.Id);
                if (_pairCooldowns.TryGetValue(key, out var lastTime) &&
                    (now - lastTime).TotalSeconds < PairInteractionCooldownSeconds)
                {
                    continue;
                }

                if (pepeHazen)
                {
                    if (TryStartPepeHazenFloorScene(a, b, now, workArea))
                    {
                        count++;
                        break;
                    }
                    continue;
                }

                _pairCooldowns[key] = now;
                a.Happiness = Math.Clamp(a.Happiness + 3.0, 0.0, 100.0);
                b.Happiness = Math.Clamp(b.Happiness + 3.0, 0.0, 100.0);

                rtA.FacingRight = centerBx >= centerAx;
                rtB.FacingRight = centerAx >= centerBx;
                Meet(a,b,rtA,rtB,workArea);
                count++;
                break;
            }
        }

        return count;
    }

    private void UpdateBallPhysics(double dt, WorkAreaRect workArea)
    {
        Ball.RemainingSeconds -= dt;
        if (Ball.RemainingSeconds <= 0)
        {
            StopBall();
            return;
        }

        Ball.VelocityY += GravityPxPerSec2 * 0.75 * dt;
        Ball.X += Ball.VelocityX * dt;
        Ball.Y += Ball.VelocityY * dt;

        var minX = workArea.Left + Ball.Radius;
        var maxX = Math.Max(minX, workArea.Right - Ball.Radius);
        var minY = workArea.Top + Ball.Radius;
        var maxY = Math.Max(minY, workArea.Bottom - Ball.Radius);

        if (Ball.X <= minX)
        {
            Ball.X = minX;
            Ball.VelocityX = Math.Abs(Ball.VelocityX) * 0.82;
        }
        else if (Ball.X >= maxX)
        {
            Ball.X = maxX;
            Ball.VelocityX = -Math.Abs(Ball.VelocityX) * 0.82;
        }

        if (Ball.Y <= minY)
        {
            Ball.Y = minY;
            Ball.VelocityY = Math.Abs(Ball.VelocityY) * 0.75;
        }
        else if (Ball.Y >= maxY)
        {
            Ball.Y = maxY;
            Ball.VelocityY = -Math.Abs(Ball.VelocityY) * 0.68;
            if (Math.Abs(Ball.VelocityY) < 40.0)
            {
                Ball.VelocityY = 0;
            }
            Ball.VelocityX *= 0.96;
        }
    }

    private void ClampBall(WorkAreaRect workArea)
    {
        var minX = workArea.Left + Ball.Radius;
        var maxX = Math.Max(minX, workArea.Right - Ball.Radius);
        var minY = workArea.Top + Ball.Radius;
        var maxY = Math.Max(minY, workArea.Bottom - Ball.Radius);
        Ball.X = Math.Clamp(Ball.X, minX, maxX);
        Ball.Y = Math.Clamp(Ball.Y, minY, maxY);
    }
}
