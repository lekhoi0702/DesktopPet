using System.Windows;
using System.Windows.Threading;
using DesktopPet.App.Rendering;
using DesktopPet.App.Windows;
using DesktopPet.Core.Abstractions;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Storage;

namespace DesktopPet.App.Services;

public sealed class DesktopAppController : IDisposable
{
    private readonly IClock _clock;
    private readonly IStateRepository _repository;
    private readonly IAutoStartService _autoStartService;
    private readonly PetRosterService _rosterService;
    private readonly PetSimulationService _simulationService;
    private readonly PetCareService _careService;
    private readonly WardrobeService _wardrobeService;
    private readonly DesktopWorldEngine _worldEngine;

    private readonly DesktopOverlayWindow _overlayWindow;
    private readonly TrayIconService _trayService;
    private readonly AppUpdates _updates;
    private readonly Dictionary<Guid, WardrobeDialog> _openWardrobeDialogs = [];

    private TimeSpan? _lastPresentation;
    private readonly DispatcherTimer _simulationTimer;
    private readonly DispatcherTimer _autoSaveTimer;
    private DateTimeOffset _lastFrameTime;
    private double _propAnimElapsed;
    private double _windowScanElapsed = 1.0;
    private int _propAnimFrame;
    private SeasonThemeMode? _lastActiveSeason;
    private IReadOnlyList<WindowPlatformRect> _cachedOpenWindows = [];
    private bool _disposed;

    public AppState State { get; private set; }

    public DesktopAppController(
        IClock clock,
        JsonStateRepository repository,
        IAutoStartService autoStartService)
    {
        _clock = clock;
        _repository = repository;
        _autoStartService = autoStartService;

        _rosterService = new PetRosterService(_clock);
        _simulationService = new PetSimulationService();
        _careService = new PetCareService(_clock);
        _wardrobeService = new WardrobeService();
        _worldEngine = new DesktopWorldEngine(_clock, _careService);

        var loadResult = _repository.Load();
        State = loadResult.State;
        State.Settings.StartWithWindows = _autoStartService.IsEnabled();

        // Show pets on startup; apply schema migrations (v1 hidden items, v2 -> v3 auto 15-minute seasons).
        State.Settings.PetsVisible = true;
        AppStateMigration.ApplyStartupMigrations(State);

        // CR-009: Auto-promote any legacy Egg pets to Baby immediately
        var nowUtc = _clock.UtcNow;
        foreach (var legacyEgg in State.Pets.Where(p => p.IsAlive && p.Stage == GrowthStage.Egg))
        {
            legacyEgg.Stage = GrowthStage.Baby;
            legacyEgg.Exp = Math.Max(legacyEgg.Exp, PetCareService.BabyExpThreshold);
            legacyEgg.Satiety = 80.0;
            legacyEgg.Happiness = 80.0;
            legacyEgg.Health = 100.0;
            legacyEgg.IsSick = false;
            legacyEgg.ZeroSatietyMinutes = 0.0;
            legacyEgg.LastUpdatedAtUtc = nowUtc;
        }

        _simulationService.SimulateAll(State, nowUtc, agePet: false);

        _overlayWindow = new DesktopOverlayWindow();
        WireOverlayEvents();

        _worldEngine.SyncPets(State.Pets, _overlayWindow.CurrentWorkArea);
        _worldEngine.EnsureHousePlaced(State.House, _overlayWindow.CurrentWorkArea);
        _worldEngine.EnsureFoodTrayPlaced(State.FoodTray, State.House, _overlayWindow.CurrentWorkArea);
        _worldEngine.EnsureBallLauncherPlaced(State.BallLauncher, State.FoodTray, State.House, _overlayWindow.CurrentWorkArea);
        _worldEngine.EnsureSleepBedPlaced(State.SleepBed, _overlayWindow.CurrentWorkArea);
        _worldEngine.EnsureBathTubPlaced(State.BathTub, State.SleepBed, _overlayWindow.CurrentWorkArea);
        _worldEngine.EnsurePlaygroundPlaced(State.Playground, _overlayWindow.CurrentWorkArea);

        _trayService = new TrayIconService();
        _updates = new AppUpdates(_trayService, TrySaveState);
        if (_updates.IsInstalled && State.Settings.StartWithWindows)
            _autoStartService.SetEnabled(true);
        WireTrayEvents();
        RefreshTrayMenuState();

        if (loadResult.WasRecoveredFromCorruption)
        {
            _trayService.ShowBalloon("DesktopPet", "Tệp dữ liệu cũ bị lỗi nên đã được sao lưu và khôi phục sạch.");
        }

        _lastFrameTime = _clock.UtcNow;


        _simulationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _simulationTimer.Tick += (_, _) =>
        {
            var prevStages = State.Pets.ToDictionary(p => p.Id, p => p.Stage);
            _simulationService.SimulateAll(State, _clock.UtcNow);
            foreach (var pet in State.Pets)
            {
                if (pet.IsAlive && prevStages.TryGetValue(pet.Id, out var before) && pet.Stage != before)
                {
                    _worldEngine.ClampAllToWorkArea(State.Pets, _overlayWindow.CurrentWorkArea);
                    _worldEngine.TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 2.2, PetFacingAngle.Front);
                    var speech = pet.Stage switch
                    {
                        GrowthStage.MiddleAged => "Mình đã bước vào tuổi trung niên.",
                        GrowthStage.Senior => "Mình đã già rồi. Cảm ơn bạn đã ở bên!",
                        _ => $"Lớn thành {PetCareService.GetStageLabel(pet.Stage)} rồi! ★"
                    };
                    _worldEngine.TriggerSpeech(pet.Id, speech, "sparkle", 3.5);
                }
                if (_openWardrobeDialogs.TryGetValue(pet.Id, out var openDialog))
                {
                    if (!WardrobeService.CanOpenWardrobe(pet))
                    {
                        openDialog.Close();
                    }
                    else if (prevStages.TryGetValue(pet.Id, out var prev) && pet.Stage != prev)
                    {
                        openDialog.RefreshPetState();
                    }
                }
            }
            SaveStateSafe();
        };

        _autoSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _autoSaveTimer.Tick += (_, _) => SaveStateSafe();
    }

    public void Start()
    {
        _overlayWindow.SetLayerMode(State.Settings.WindowLayerMode);

        if (State.Settings.PetsVisible)
        {
            _overlayWindow.Show();
            System.Windows.Media.CompositionTarget.Rendering += OnRenderTick;
        }

        _simulationTimer.Start();
        _autoSaveTimer.Start();
        _ = _updates.CheckAsync(automatic: true);

        RenderCurrentFrame();
        SaveStateSafe();

        // Automatically drop starter Pepe directly onto desktop without any window!
        if (State.NeedsStarterPet)
        {
            HandleQuickSpawn(PetSpecies.Pepe, silentWarning: true);
        }
    }

    public void BringPetsToAttention()
    {
        if (!State.Settings.PetsVisible)
        {
            SetPetsVisibility(true);
        }
        _trayService.ShowBalloon("DesktopPet", "Thú ảo đang chạy trên desktop của bạn! Chuột phải lên pet hoặc khay hệ thống để tương tác.");
    }

    public AdoptResult HandleQuickSpawn(PetSpecies species, bool silentWarning = false)
    {
        var baseName = species switch
        {
            PetSpecies.Cat => "Mochi",
            PetSpecies.Dog => "Bông",
            PetSpecies.Bird => "Chíp",
            PetSpecies.Bunny => "Bông Gòn",
            PetSpecies.Fox => "Hồ Ly",
            PetSpecies.Dragon => "Rồng Nhỏ",
            PetSpecies.Panda => "Gấu Trúc",
            PetSpecies.Capybara => "Capy",
            PetSpecies.Penguin => "Cánh Cụt",
            PetSpecies.Otter => "Rái Cá",
            PetSpecies.RedPanda => "Gấu Đỏ",
            PetSpecies.Frog => "Cốm",
            PetSpecies.Axolotl => "Lottie",
            PetSpecies.Owl => "Cú Nhỏ",
            PetSpecies.Pepe => "Pepe",
            PetSpecies.Hazen => "Hazen",
            _ => "Pudding"
        };

        var existingCount = State.Pets.Count(p => p.Species == species);
        var name = existingCount == 0 ? baseName : $"{baseName} {existingCount + 1}";

        var result = HandleAdopt(name, species, acknowledgePerformanceWarning: silentWarning);
        if (result.RequiresPerformanceWarning && !silentWarning)
        {
            var confirm = System.Windows.MessageBox.Show(
                result.Message,
                "Cảnh báo hiệu năng (> 5 pet)",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm == MessageBoxResult.Yes)
            {
                result = HandleAdopt(name, species, acknowledgePerformanceWarning: true);
            }
        }

        return result;
    }

    public AdoptResult HandleAdopt(string rawName, PetSpecies species, bool acknowledgePerformanceWarning)
    {
        var result = _rosterService.Adopt(
            State,
            rawName,
            species,
            _overlayWindow.CurrentWorkArea,
            acknowledgePerformanceWarning);

        if (result.Succeeded && result.Pet is not null)
        {
            RefreshTrayMenuState();
            _worldEngine.SyncPets(State.Pets, _overlayWindow.CurrentWorkArea);
            var welcomeSpeech = result.Pet.Species == PetSpecies.Pepe
                ? $"Chào bạn... mình là {result.Pet.Name}, hôm nay hơi suy..."
                : result.Pet.Species == PetSpecies.Hazen
                    ? $"Ủa... chào nha, mình là {result.Pet.Name} Trứng Bắc Thảo!"
                    : $"Xin chào! Mình là {result.Pet.Name} ♥";
            if (result.Pet.Species == PetSpecies.Pepe)
            {
                _worldEngine.StartPepeActivity(result.Pet, PepeActivity.GreetWave, 2.8);
            }
            else if (result.Pet.Species == PetSpecies.Hazen)
            {
                _worldEngine.StartHazenActivity(result.Pet, HazenActivity.GreetWave, 2.6);
            }
            _worldEngine.TriggerSpeech(result.Pet.Id, welcomeSpeech, "heart", 3.5);
            if (!State.Settings.PetsVisible)
            {
                SetPetsVisibility(true);
            }
            SaveStateSafe();
            RenderCurrentFrame();
        }

        return result;
    }

    public void HandlePetClick(Guid petId)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null) return;

        _worldEngine.InterruptPairScene(pet, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);

        if (!pet.IsAlive)
        {
            _worldEngine.TriggerSpeech(pet.Id, "Chuột phải để lưu Sổ kỷ niệm", null, 3.0);
            return;
        }

        var res = _careService.PetInteract(pet);
        if (res.Succeeded)
        {
            var speech = pet.Species == PetSpecies.Pepe && !res.Evolved && pet.Stage != GrowthStage.Egg
                ? "Cười nhẹ xíu... xong lại suy tiếp ♥"
                : pet.Species == PetSpecies.Hazen && !res.Evolved && pet.Stage != GrowthStage.Egg
                    ? "Êm quá... xoa vỏ trứng nữa đi ♥"
                    : res.SpeechBubble ?? "Vui quá!";
            _worldEngine.TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.5, PetFacingAngle.Front);
            if (pet.Species == PetSpecies.Pepe && pet.Stage != GrowthStage.Egg)
            {
                _worldEngine.StartPepeActivity(pet, PepeActivity.PetHappy, 2.8);
            }
            else if (pet.Species == PetSpecies.Hazen && pet.Stage != GrowthStage.Egg)
            {
                _worldEngine.StartHazenActivity(pet, HazenActivity.PetBliss, 2.6);
            }
            _worldEngine.TriggerSpeech(pet.Id, speech, res.Evolved ? "sparkle" : "heart", 3.0);
            if (res.Evolved)
            {
                _worldEngine.ClampAllToWorkArea(State.Pets, _overlayWindow.CurrentWorkArea);
                RefreshOpenWardrobeDialog(pet.Id);
            }
            SaveStateSafe();
        }
        else if (!string.IsNullOrWhiteSpace(res.SpeechBubble))
        {
            var cooldownSpeech = pet.Species == PetSpecies.Pepe && pet.Stage != GrowthStage.Egg
                ? "Đỡ suy được 3 giây rồi..."
                : pet.Species == PetSpecies.Hazen && pet.Stage != GrowthStage.Egg
                    ? "Chụt chụt~ xoa nhẹ thôi nha..."
                    : res.SpeechBubble;
            if (pet.Species == PetSpecies.Pepe && pet.Stage != GrowthStage.Egg)
            {
                _worldEngine.StartPepeActivity(pet, PepeActivity.PetHappy, 2.0);
            }
            else if (pet.Species == PetSpecies.Hazen && pet.Stage != GrowthStage.Egg)
            {
                _worldEngine.StartHazenActivity(pet, HazenActivity.PoutMood, 2.0);
            }
            _worldEngine.TriggerSpeech(pet.Id, cooldownSpeech, "heart", 2.0);
        }
    }

    public void HandleFeed(Guid petId, FoodType foodType)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null) return;

        _worldEngine.InterruptPairScene(pet, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);

        var res = _careService.Feed(pet, foodType);
        if (res.Succeeded)
        {
            _worldEngine.TriggerActionAnimation(pet.Id, PetAnimationState.Eat, 1.8, PetFacingAngle.Front);
            _worldEngine.TriggerSpeech(pet.Id, res.SpeechBubble ?? "Ngon quá!", res.Evolved ? "sparkle" : "heart", 3.0);
            if (res.Evolved)
            {
                _worldEngine.ClampAllToWorkArea(State.Pets, _overlayWindow.CurrentWorkArea);
                RefreshOpenWardrobeDialog(pet.Id);
            }
            SaveStateSafe();
        }
        else if (!string.IsNullOrWhiteSpace(res.SpeechBubble))
        {
            _worldEngine.TriggerSpeech(pet.Id, res.SpeechBubble, null, 2.2);
        }
    }

    public void HandleMedicine(Guid petId)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null) return;

        _worldEngine.InterruptPairScene(pet, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);

        var res = _careService.GiveMedicine(pet);
        if (res.Succeeded)
        {
            _worldEngine.TriggerActionAnimation(pet.Id, PetAnimationState.Happy, 1.8, PetFacingAngle.Front);
            if (pet.Species == PetSpecies.Pepe && pet.Stage != GrowthStage.Egg)
            {
                _worldEngine.StartPepeActivity(pet, PepeActivity.LaughMood, 2.4);
            }
            else if (pet.Species == PetSpecies.Hazen && pet.Stage != GrowthStage.Egg)
            {
                _worldEngine.StartHazenActivity(pet, HazenActivity.LaughMood, 2.4);
            }
            _worldEngine.TriggerSpeech(pet.Id, res.SpeechBubble ?? "Khỏe lại rồi!", "sparkle", 3.0);
            SaveStateSafe();
        }
        else if (!string.IsNullOrWhiteSpace(res.SpeechBubble))
        {
            _worldEngine.TriggerSpeech(pet.Id, res.SpeechBubble, null, 2.2);
        }
    }

    public void HandleRenamePet(Guid petId)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null) return;

        var dialog = new RenamePetDialog(pet.Name);
        if (dialog.ShowDialog() == true)
        {
            var res = _rosterService.RenamePet(State, petId, dialog.EnteredName);
            if (res.Succeeded)
            {
                _worldEngine.TriggerSpeech(pet.Id, $"Tớ tên là {pet.Name} nhé! ♥", "heart", 2.8);
                RefreshOpenWardrobeDialog(pet.Id);
                SaveStateSafe();
                RenderCurrentFrame();
            }
        }
    }

    public void HandleOpenWardrobe(Guid petId)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (!WardrobeService.CanOpenWardrobe(pet))
        {
            return;
        }

        if (_openWardrobeDialogs.TryGetValue(petId, out var existing))
        {
            existing.RefreshPetState();
            existing.Activate();
            return;
        }

        var dialog = new WardrobeDialog(pet!, HandleEquipOutfit);
        dialog.Closed += (_, _) => _openWardrobeDialogs.Remove(petId);
        _openWardrobeDialogs[petId] = dialog;
        dialog.Show();
    }

    public WardrobeChangeResult HandleEquipOutfit(Guid petId, string outfitId)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null)
        {
            return new WardrobeChangeResult(false, "PET_NOT_FOUND", "Không tìm thấy pet.", OutfitCatalog.DefaultOutfitId);
        }

        var res = _wardrobeService.EquipOutfit(pet, outfitId, StudioSpriteLoader.IsOutfitAvailableForRuntime);
        if (res.Succeeded)
        {
            StudioSpriteLoader.PrepareStage(pet.Species, pet.Stage, pet.OutfitId);
            SaveStateSafe();
            RenderCurrentFrame();
        }

        return res;
    }

    private void RefreshOpenWardrobeDialog(Guid petId)
    {
        if (_openWardrobeDialogs.TryGetValue(petId, out var dialog))
        {
            dialog.RefreshPetState();
        }
    }

    public void HandleDeletePet(Guid petId)
    {
        if (_openWardrobeDialogs.TryGetValue(petId, out var openDialog))
        {
            openDialog.Close();
        }
        _worldEngine.UnstackPetAndChildren(petId, State.Pets, _overlayWindow.CurrentWorkArea);
        foreach (var kind in Enum.GetValues<Ride>())
            if (_worldEngine.Occupant(kind) is { } ride && (ride.First.Id == petId || ride.Second?.Id == petId))
                _worldEngine.StopRide(_overlayWindow.CurrentWorkArea,false,ride);
        var res = _rosterService.RemovePet(State, petId);
        if (res.Succeeded)
        {
            RefreshTrayMenuState();
            _worldEngine.SyncPets(State.Pets, _overlayWindow.CurrentWorkArea);
            SaveStateSafe();
            RenderCurrentFrame();
        }
    }

    public void HandleBathTubClick()
    {
        if (_worldEngine.WalkNearestPetToBathTub(State.Pets, State.BathTub))
        {
            SaveStateSafe();
            RenderCurrentFrame();
        }
    }

    public void ToggleBathTubVisibility()
    {
        State.BathTub.IsVisible = !State.BathTub.IsVisible;
        if (State.BathTub.IsVisible)
        {
            _worldEngine.EnsureBathTubPlaced(State.BathTub, State.SleepBed, _overlayWindow.CurrentWorkArea);
        }
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void HandleSleepBedClick()
    {
        if (State.Pets.Any(p => p.IsAlive && p.IsOnSleepBed))
        {
            _worldEngine.WakePetsFromBed(State.Pets, _overlayWindow.CurrentWorkArea);
        }
        else
        {
            _worldEngine.WalkNearestPetToSleepBed(State.Pets, State.SleepBed);
        }
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void ToggleSleepBedVisibility()
    {
        State.SleepBed.IsVisible = !State.SleepBed.IsVisible;
        if (!State.SleepBed.IsVisible)
        {
            _worldEngine.WakePetsFromBed(State.Pets, _overlayWindow.CurrentWorkArea);
        }
        else
        {
            _worldEngine.EnsureSleepBedPlaced(State.SleepBed, _overlayWindow.CurrentWorkArea);
        }
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void ToggleLaserMode()
    {
        var next = !_worldEngine.Laser.IsActive;
        _worldEngine.SetLaserActive(next);
        if (next && !State.Settings.PetsVisible)
        {
            SetPetsVisibility(true);
        }
        RefreshTrayMenuState();
        RenderCurrentFrame();
    }

    public void SetSeasonMode(SeasonThemeMode mode)
    {
        State.Settings.SeasonMode = mode;
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    private void RefreshTrayMenuState()
    {
        var activeSeason = SeasonResolver.ResolveActiveSeason(State.Settings.SeasonMode, _clock.UtcNow.ToLocalTime());
        _lastActiveSeason = activeSeason;
        _trayService.UpdateMenuState(
            State.Settings,
            State.House,
            State.FoodTray,
            State.BallLauncher,
            State.BathTub,
            State.SleepBed,
            _worldEngine.Laser.IsActive,
            State.Pets.Count > 0,
            activeSeason);
    }

    public void HandleFireBallLauncher()
    {
        if (!State.Settings.PetsVisible)
        {
            SetPetsVisibility(true);
        }
        _worldEngine.FireBallFromLauncher(State.BallLauncher, _overlayWindow.CurrentWorkArea);
        RenderCurrentFrame();
    }

    public void ToggleBallLauncherVisibility()
    {
        State.BallLauncher.IsVisible = !State.BallLauncher.IsVisible;
        if (State.BallLauncher.IsVisible)
        {
            _worldEngine.EnsureBallLauncherPlaced(State.BallLauncher, State.FoodTray, State.House, _overlayWindow.CurrentWorkArea);
        }
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void TogglePetsVisibility() => SetPetsVisibility(!State.Settings.PetsVisible);

    public void SetPetsVisibility(bool visible)
    {
        if (State.Settings.PetsVisible == visible) return;
        State.Settings.PetsVisible = visible;
        if (visible)
        {
            _overlayWindow.Show();
            _overlayWindow.SetLayerMode(State.Settings.WindowLayerMode);
            _lastFrameTime = _clock.UtcNow;
            System.Windows.Media.CompositionTarget.Rendering += OnRenderTick;
            RenderCurrentFrame();
        }
        else
        {
            System.Windows.Media.CompositionTarget.Rendering -= OnRenderTick;
            _overlayWindow.Hide();
        }

        RefreshTrayMenuState();
        SaveStateSafe();
    }

    public void ToggleFoodTrayVisibility()
    {
        State.FoodTray.IsVisible = !State.FoodTray.IsVisible;
        if (State.FoodTray.IsVisible)
        {
            _worldEngine.EnsureFoodTrayPlaced(State.FoodTray, State.House, _overlayWindow.CurrentWorkArea);
        }
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void HandleFoodTrayClick()
    {
        if (State.FoodTray.ServingsRemaining <= 0)
        {
            _worldEngine.RefillFoodTray(State.FoodTray, State.FoodTray.FoodType ?? FoodType.Kibble);
        }
        else
        {
            var allFoods = Enum.GetValues<FoodType>();
            var idx = Array.IndexOf(allFoods, State.FoodTray.FoodType ?? FoodType.Kibble);
            _worldEngine.RefillFoodTray(State.FoodTray, allFoods[(idx + 1) % allFoods.Length]);
        }
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void HandleRefillFoodTray(FoodType foodType)
    {
        State.FoodTray.IsVisible = true;
        _worldEngine.EnsureFoodTrayPlaced(State.FoodTray, State.House, _overlayWindow.CurrentWorkArea);
        _worldEngine.RefillFoodTray(State.FoodTray, foodType);
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void HandleEmptyFoodTray()
    {
        _worldEngine.EmptyFoodTray(State.FoodTray);
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void ToggleHouseVisibility()
    {
        State.House.IsVisible = !State.House.IsVisible;
        if (!State.House.IsVisible)
        {
            _worldEngine.CallPetsFromHouse(State.Pets, State.House, _overlayWindow.CurrentWorkArea);
        }
        else
        {
            _worldEngine.EnsureHousePlaced(State.House, _overlayWindow.CurrentWorkArea);
        }
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void HandleSendPetToHouse(Guid petId)
    {
        var pet = State.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null) return;
        if (!State.House.IsVisible)
        {
            State.House.IsVisible = true;
            _worldEngine.EnsureHousePlaced(State.House, _overlayWindow.CurrentWorkArea);
        }
        if (_worldEngine.WalkPetToHouse(pet, State.House))
        {
            RefreshTrayMenuState();
            SaveStateSafe();
            RenderCurrentFrame();
        }
    }

    public void HandleCallAllHome()
    {
        if (!State.House.IsVisible)
        {
            State.House.IsVisible = true;
            _worldEngine.EnsureHousePlaced(State.House, _overlayWindow.CurrentWorkArea);
        }
        foreach (var pet in State.Pets)
        {
            _worldEngine.WalkPetToHouse(pet, State.House);
        }
        RefreshTrayMenuState();
        SaveStateSafe();
        RenderCurrentFrame();
    }

    public void HandleCallPetsOut()
    {
        if (_worldEngine.CallPetsFromHouse(State.Pets, State.House, _overlayWindow.CurrentWorkArea) > 0)
        {
            SaveStateSafe();
            RenderCurrentFrame();
        }
    }

    public void ToggleAlwaysOnTop()
    {
        var next = State.Settings.WindowLayerMode == WindowLayerMode.AlwaysOnTop
            ? WindowLayerMode.DesktopBottom
            : WindowLayerMode.AlwaysOnTop;
        State.Settings.WindowLayerMode = next;
        _overlayWindow.SetLayerMode(next);
        RefreshTrayMenuState();
        SaveStateSafe();
    }

    public void ToggleAutoStart()
    {
        _autoStartService.SetEnabled(!State.Settings.StartWithWindows);
        State.Settings.StartWithWindows = _autoStartService.IsEnabled();
        RefreshTrayMenuState();
        SaveStateSafe();
    }

    public void SaveStateSafe() => TrySaveState();

    private bool TrySaveState()
    {
        try
        {
            State.LastSavedAtUtc = _clock.UtcNow;
            _repository.Save(State);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void OnRenderTick(object? sender, EventArgs e)
    {
        // WPF can issue multiple callbacks for one presentation.
        var time = ((System.Windows.Media.RenderingEventArgs)e).RenderingTime;
        if (_lastPresentation == time || _disposed) return;
        _lastPresentation = time;
        var now = _clock.UtcNow;
        var dt = Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, 0.1);
        _lastFrameTime = now;

        var servingsBefore = State.FoodTray.ServingsRemaining;

        _windowScanElapsed += dt;
        var scanInterval = State.Pets.Any(p =>
        {
            var rt = _worldEngine.GetOrCreateRuntime(p);
            return rt.IsPerchedOnWindow || rt.DestinationKind == PetDestinationKind.WindowPerch ||
                   rt.IsThrown || rt.IsWallSplatted || rt.IsFloorSkidding;
        }) ? 0.032 : 0.32;
        if (_windowScanElapsed >= scanInterval)
        {
            _windowScanElapsed = 0;
            _cachedOpenWindows = _overlayWindow.GetOpenWindowPlatforms();
        }

        if (_worldEngine.Laser.IsActive && _overlayWindow.TryGetCursorPosition(out var lx, out var ly))
        {
            _worldEngine.UpdateLaserPosition(lx, ly);
        }

        var activeSeason = SeasonResolver.ResolveActiveSeason(State.Settings.SeasonMode, _clock.UtcNow.ToLocalTime());
        if (activeSeason != _lastActiveSeason)
        {
            RefreshTrayMenuState();
        }

        _worldEngine.Sky = Ambience.At(now.ToLocalTime(), activeSeason, State.Settings.WeatherEnabled);
        _worldEngine.UpdateLeisure(State.Pets, _overlayWindow.CurrentWorkArea, dt, State.Settings.PlaygroundVisible);
        _worldEngine.WindowCursor = _overlayWindow.TryGetCursorPosition(out var cx, out var cy) ? (cx, cy) : null;
        var summary = _worldEngine.Step(
            State.Pets,
            dt,
            _overlayWindow.CurrentWorkArea,
            State.FoodTray,
            State.BathTub,
            State.SleepBed,
            _cachedOpenWindows,
            activeSeason,
            State.House);
        _propAnimElapsed += dt;
        if (_propAnimElapsed >= 0.55)
        {
            _propAnimElapsed = 0;
            _propAnimFrame = (_propAnimFrame + 1) % 2;
        }

        if (summary.BallRewardGranted || State.FoodTray.ServingsRemaining != servingsBefore)
        {
            SaveStateSafe();
        }

        RenderCurrentFrame(dt);
    }

    private void RenderCurrentFrame(double dtSeconds = 0.016)
    {
        if (!State.Settings.PetsVisible) return;
        var activeSeason = SeasonResolver.ResolveActiveSeason(State.Settings.SeasonMode, _clock.UtcNow.ToLocalTime());
        if (activeSeason != _lastActiveSeason)
        {
            RefreshTrayMenuState();
        }
        _overlayWindow.RenderWorld(
            State.Pets,
            _worldEngine.GetOrCreateRuntime,
            _worldEngine.Ball,
            _worldEngine.Laser,
            State.House,
            State.FoodTray,
            State.BallLauncher,
            State.BathTub,
            State.SleepBed,
            State.Playground,
            activeSeason,
            dtSeconds,
            _propAnimFrame, _worldEngine.Sky, _worldEngine.Occupant(Ride.Swing), _worldEngine.Occupant(Ride.Seesaw), State.Settings.PlaygroundVisible, State.Settings.AutoHideItemsOnHover,
            _worldEngine.ActiveInteractProps,
            _worldEngine.ActivePairEffects);
    }

    private void WireOverlayEvents()
    {
        _overlayWindow.PetClicked += HandlePetClick;
        _overlayWindow.DragStarted += id =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is not null) _worldEngine.BeginDrag(pet, State.Pets, _overlayWindow.CurrentWorkArea);
        };
        _overlayWindow.DragMoved += (id, x, y) =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is not null) _worldEngine.UpdateDrag(pet, x, y, _overlayWindow.CurrentWorkArea);
        };
        _overlayWindow.DragEnded += id =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is not null)
            {
                _cachedOpenWindows = _overlayWindow.GetOpenWindowPlatforms();
                if (State.Settings.PlaygroundVisible &&
                    _worldEngine.DropOnToy(pet, State.Pets, _overlayWindow.CurrentWorkArea))
                {
                    RenderCurrentFrame();
                    return;
                }
                _worldEngine.EndDrag(
                    pet,
                    _overlayWindow.CurrentWorkArea,
                    State.House,
                    State.FoodTray,
                    State.BathTub,
                    State.SleepBed,
                    State.Pets,
                    _cachedOpenWindows);
                SaveStateSafe();
                RenderCurrentFrame();
            }
        };
        _overlayWindow.FeedRequested += HandleFeed;
        _overlayWindow.MedicineRequested += HandleMedicine;
        _overlayWindow.SendToHouseRequested += HandleSendPetToHouse;
        _overlayWindow.WardrobeRequested += HandleOpenWardrobe;
        _overlayWindow.QuickSpawnRequested += sp => HandleQuickSpawn(sp);
        _overlayWindow.RenameRequested += HandleRenamePet;
        _overlayWindow.DeleteRequested += HandleDeletePet;
        _overlayWindow.PepeClimbRequested += id =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is null) return;
            _cachedOpenWindows = _overlayWindow.GetOpenWindowPlatforms();
            _worldEngine.TriggerPepeClimbNearestWindow(pet, _cachedOpenWindows, State.Pets, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.PepeActionRequested += (id, act) =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is null) return;
            _cachedOpenWindows = _overlayWindow.GetOpenWindowPlatforms();
            _worldEngine.TriggerPepeInteractiveAction(pet, act, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);
            RenderCurrentFrame();
        };
        _overlayWindow.HazenClimbRequested += id =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is null) return;
            _cachedOpenWindows = _overlayWindow.GetOpenWindowPlatforms();
            _worldEngine.TriggerHazenClimbNearestWindow(pet, _cachedOpenWindows, State.Pets, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.HazenActionRequested += (id, act) =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is null) return;
            _cachedOpenWindows = _overlayWindow.GetOpenWindowPlatforms();
            _worldEngine.TriggerHazenInteractiveAction(pet, act, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);
            RenderCurrentFrame();
        };
        _overlayWindow.PepeHazenSceneRequested += (id, scene) =>
        {
            var pet = State.Pets.FirstOrDefault(p => p.Id == id);
            if (pet is null) return;
            var partnerSpecies = pet.Species == PetSpecies.Pepe ? PetSpecies.Hazen : PetSpecies.Pepe;
            var partner = State.Pets
                .Where(p => p.Id != pet.Id && p.Species == partnerSpecies && p.IsAlive &&
                            p.Stage != GrowthStage.Egg && !p.IsSick && !p.IsInHouse && !p.IsOnSleepBed)
                .OrderBy(p => Math.Abs(p.PositionX - pet.PositionX))
                .FirstOrDefault();
            if (partner is null)
            {
                _worldEngine.TriggerSpeech(pet.Id, $"Cần có thêm {PetVisualControl.GetSpeciesLabel(partnerSpecies)} đang rảnh trên màn hình nhé!", null, 2.4);
                RenderCurrentFrame();
                return;
            }

            _worldEngine.InterruptPairScene(pet, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);
            _worldEngine.InterruptPairScene(partner, _overlayWindow.CurrentWorkArea, _cachedOpenWindows);
            var pepe = pet.Species == PetSpecies.Pepe ? pet : partner;
            var hazen = pet.Species == PetSpecies.Hazen ? pet : partner;
            _worldEngine.TriggerPepeHazenScene(pepe, hazen, scene, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.HouseClicked += HandleCallPetsOut;
        _overlayWindow.HouseMoved += (x, y) =>
        {
            _worldEngine.MoveHouse(State.House, x, y, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.HouseDragEnded += SaveStateSafe;
        _overlayWindow.CallAllHomeRequested += HandleCallAllHome;
        _overlayWindow.CallPetsOutRequested += HandleCallPetsOut;
        _overlayWindow.HideHouseRequested += ToggleHouseVisibility;
        _overlayWindow.FoodTrayClicked += HandleFoodTrayClick;
        _overlayWindow.FoodTrayMoved += (x, y) =>
        {
            _worldEngine.MoveFoodTray(State.FoodTray, x, y, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.FoodTrayDragEnded += SaveStateSafe;
        _overlayWindow.FoodTrayRefillRequested += HandleRefillFoodTray;
        _overlayWindow.FoodTrayEmptyRequested += HandleEmptyFoodTray;
        _overlayWindow.HideFoodTrayRequested += ToggleFoodTrayVisibility;
        _overlayWindow.BallLauncherClicked += HandleFireBallLauncher;
        _overlayWindow.BallLauncherMoved += (x, y) =>
        {
            _worldEngine.MoveBallLauncher(State.BallLauncher, x, y, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.BallLauncherDragEnded += SaveStateSafe;
        _overlayWindow.HideBallLauncherRequested += ToggleBallLauncherVisibility;
        _overlayWindow.BathTubClicked += HandleBathTubClick;
        _overlayWindow.BathTubMoved += (x, y) =>
        {
            _worldEngine.MoveBathTub(State.BathTub, x, y, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.BathTubDragEnded += SaveStateSafe;
        _overlayWindow.HideBathTubRequested += ToggleBathTubVisibility;
        _overlayWindow.SleepBedClicked += HandleSleepBedClick;
        _overlayWindow.SleepBedMoved += (x, y) =>
        {
            _worldEngine.MoveSleepBed(State.SleepBed, x, y, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.SleepBedDragEnded += SaveStateSafe;
        _overlayWindow.HideSleepBedRequested += ToggleSleepBedVisibility;
        _overlayWindow.WorkAreaChanged += wa =>
        {
            _worldEngine.ClampAllToWorkArea(State.Pets, wa);
            _worldEngine.EnsureHousePlaced(State.House, wa);
            _worldEngine.EnsureFoodTrayPlaced(State.FoodTray, State.House, wa);
            _worldEngine.EnsureBallLauncherPlaced(State.BallLauncher, State.FoodTray, State.House, wa);
            _worldEngine.EnsureSleepBedPlaced(State.SleepBed, wa);
            _worldEngine.EnsureBathTubPlaced(State.BathTub, State.SleepBed, wa);
            _worldEngine.EnsurePlaygroundPlaced(State.Playground, wa);
            RenderCurrentFrame();
        };
    }

    private void WireTrayEvents()
    {
        _trayService.QuickSpawnRequested += sp => HandleQuickSpawn(sp);
        _trayService.ClearPetsRequested += () =>
        {
            CloseAllWardrobeDialogs();
            _worldEngine.StopRide(_overlayWindow.CurrentWorkArea,false);
            PetRosterService.ClearPets(State);
            _worldEngine.SyncPets(State.Pets, _overlayWindow.CurrentWorkArea);
            RefreshTrayMenuState();
            SaveStateSafe();
            RenderCurrentFrame();
        };
        _trayService.ToggleVisibilityRequested += TogglePetsVisibility;
        _trayService.ToggleHouseVisibilityRequested += ToggleHouseVisibility;
        _trayService.ToggleFoodTrayVisibilityRequested += ToggleFoodTrayVisibility;
        _trayService.ToggleBallLauncherVisibilityRequested += ToggleBallLauncherVisibility;
        _trayService.ToggleBathTubVisibilityRequested += ToggleBathTubVisibility;
        _trayService.ToggleSleepBedVisibilityRequested += ToggleSleepBedVisibility;
        long nextNotice = 0;
        _overlayWindow.Playground.Requested += kind =>
        {
            if (_worldEngine.Occupant(kind) != null) return;
            if (!_worldEngine.StartRide(kind, State.Pets, _overlayWindow.CurrentWorkArea) && Environment.TickCount64 >= nextNotice)
            {
                nextNotice = Environment.TickCount64 + 3500;
                _trayService.ShowBalloon("Khu vui chơi", _worldEngine.CurrentRide != null ? "Chờ lượt chơi bên cạnh kết thúc nhé!" : kind == Ride.Seesaw ?
                    "Bập bênh cần hai bé khỏe mạnh đang rảnh." : "Cần một bé khỏe mạnh đang rảnh.");
            }
        };
        _overlayWindow.Playground.ToyMoved += (kind, x, y) =>
        {
            _worldEngine.MovePlaygroundToy(State.Playground, kind, x, y, _overlayWindow.CurrentWorkArea);
            RenderCurrentFrame();
        };
        _overlayWindow.Playground.ToyDragEnded += SaveStateSafe;
        _overlayWindow.Playground.ResetLayoutRequested += () =>
        {
            _worldEngine.ResetPlaygroundLayout(State.Playground, _overlayWindow.CurrentWorkArea);
            SaveStateSafe();
            RenderCurrentFrame();
        };
        _overlayWindow.Playground.HideRequested += () =>
        {
            State.Settings.PlaygroundVisible = false;
            _worldEngine.StopRide(_overlayWindow.CurrentWorkArea, false);
            RefreshTrayMenuState();
            RenderCurrentFrame();
            SaveStateSafe();
        };
        _trayService.TogglePlayground += () =>
        {
            State.Settings.PlaygroundVisible = !State.Settings.PlaygroundVisible;
            if (!State.Settings.PlaygroundVisible) _worldEngine.StopRide(_overlayWindow.CurrentWorkArea,false);
            RefreshTrayMenuState();
            RenderCurrentFrame();
            SaveStateSafe();
        };
        _trayService.ToggleWeather += () =>
        {
            State.Settings.WeatherEnabled = !State.Settings.WeatherEnabled;
            RefreshTrayMenuState();
            SaveStateSafe();
        };
        _trayService.ToggleAutoHideItems += () =>
        {
            State.Settings.AutoHideItemsOnHover = !State.Settings.AutoHideItemsOnHover;
            RefreshTrayMenuState();
            RenderCurrentFrame();
            SaveStateSafe();
        };
        _trayService.HideAllItemsRequested += () =>
        {
            HideAllDesktopItems();
            _worldEngine.StopRide(_overlayWindow.CurrentWorkArea, false);
            RefreshTrayMenuState();
            RenderCurrentFrame();
            SaveStateSafe();
        };
        _trayService.ToggleLaserModeRequested += ToggleLaserMode;
        _trayService.SeasonModeSelected += SetSeasonMode;
        _trayService.ToggleAlwaysOnTopRequested += ToggleAlwaysOnTop;
        _trayService.ToggleAutoStartRequested += ToggleAutoStart;
        _trayService.ExitRequested += () => System.Windows.Application.Current.Shutdown();
    }

    private void HideAllDesktopItems()
    {
        State.Settings.PlaygroundVisible = false;
        State.House.IsVisible = false;
        State.FoodTray.IsVisible = false;
        State.BallLauncher.IsVisible = false;
        State.BathTub.IsVisible = false;
        State.SleepBed.IsVisible = false;
        foreach (var pet in State.Pets)
        {
            pet.IsInHouse = false;
            pet.IsOnSleepBed = false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        System.Windows.Media.CompositionTarget.Rendering -= OnRenderTick;
        _simulationTimer.Stop();
        _autoSaveTimer.Stop();

        _simulationService.SimulateAll(State, _clock.UtcNow);
        SaveStateSafe();

        _updates.Dispose();
        _trayService.Dispose();
        CloseAllWardrobeDialogs();
        _overlayWindow.Close();
    }

    private void CloseAllWardrobeDialogs()
    {
        foreach (var dialog in _openWardrobeDialogs.Values.ToArray())
        {
            dialog.Close();
        }
        _openWardrobeDialogs.Clear();
    }
}












