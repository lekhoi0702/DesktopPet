using DesktopPet.Core.Abstractions;
using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed class PetRosterService
{
    public const int PerformanceWarningThreshold = 5;
    public const int MaxNameLength = 24;

    private readonly IClock _clock;

    public PetRosterService(IClock clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public bool ShouldWarnPerformance(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Pets.Count >= PerformanceWarningThreshold;
    }

    public AdoptResult Adopt(
        AppState state,
        string rawName,
        PetSpecies species,
        WorkAreaRect workArea,
        bool acknowledgePerformanceWarning = false)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!Enum.IsDefined(species))
        {
            return new AdoptResult(false, "INVALID_SPECIES", "Loài pet không hợp lệ.");
        }

        var trimmed = (rawName ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return new AdoptResult(false, "INVALID_NAME_EMPTY", "Tên pet không được để trống.");
        }

        if (trimmed.Length > MaxNameLength)
        {
            return new AdoptResult(false, "INVALID_NAME_LENGTH", $"Tên pet tối đa {MaxNameLength} ký tự.");
        }

        if (ShouldWarnPerformance(state) && !acknowledgePerformanceWarning)
        {
            return new AdoptResult(
                false,
                "PERFORMANCE_WARNING_REQUIRED",
                $"Hiện đã có {state.Pets.Count} pet trên desktop. Nuôi quá {PerformanceWarningThreshold} pet cùng lúc có thể tăng mức sử dụng CPU/RAM. Xác nhận nếu bạn vẫn muốn nhận nuôi thêm.",
                RequiresPerformanceWarning: true);
        }

        var now = _clock.UtcNow;
        var initialSize = DesktopWorldEngine.GetPetSize(species, GrowthStage.Newborn);
        var usableWidth = Math.Max(0.0, workArea.Width - initialSize);
        var spawnOffset = usableWidth > 0
            ? ((state.Pets.Count * 116.0 + 120.0) % Math.Max(1.0, usableWidth))
            : 0.0;

        var posX = Math.Clamp(workArea.Left + spawnOffset, workArea.Left, Math.Max(workArea.Left, workArea.Right - initialSize));
        var posY = Math.Max(workArea.Top, workArea.Bottom - initialSize);

        var pet = new PetEntity
        {
            Id = Guid.NewGuid(),
            Name = trimmed,
            Species = species,
            Stage = GrowthStage.Newborn,
            Satiety = 80.0,
            Happiness = 80.0,
            Health = 100.0,
            IsSick = false,
            IsAlive = true,
            ZeroSatietyMinutes = 0.0,
            PositionX = posX,
            PositionY = posY,
            CreatedAtUtc = now,
            LastUpdatedAtUtc = now
        };

        state.Pets.Add(pet);
        return new AdoptResult(true, "ADOPTED", $"Đã thả bé {trimmed} xuống desktop!", pet);
    }

    public ArchiveResult ArchiveDeadPet(AppState state, Guid petId)
    {
        ArgumentNullException.ThrowIfNull(state);

        var index = state.Pets.FindIndex(p => p.Id == petId);
        if (index < 0)
        {
            return new ArchiveResult(false, "PET_NOT_FOUND", "Không tìm thấy pet.");
        }

        var pet = state.Pets[index];
        if (pet.IsAlive)
        {
            return new ArchiveResult(false, "PET_STILL_ALIVE", "Chỉ có thể đưa pet đã mất vào Sổ kỷ niệm.");
        }

        var now = _clock.UtcNow;
        var record = new MemorialRecord
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            HighestStage = pet.Stage,
            TotalExp = pet.Exp,
            AdoptedAtUtc = pet.CreatedAtUtc,
            DiedAtUtc = pet.DiedAtUtc ?? pet.LastUpdatedAtUtc,
            ArchivedAtUtc = now
        };

        state.Pets.RemoveAt(index);
        foreach (var other in state.Pets.Where(p => p.FriendId == petId))
        {
            other.FriendId = null;
            other.Meetings = 0;
        }
        state.Memorials.Add(record);

        return new ArchiveResult(true, "ARCHIVED", $"Đã lưu {pet.Name} vào Sổ kỷ niệm.", record);
    }

    public static void ClearPets(AppState state)
    {
        state.Pets.Clear();
        state.SuppressStarterPet = true;
    }

    public RemoveResult RemovePet(AppState state, Guid petId)
    {
        ArgumentNullException.ThrowIfNull(state);

        var index = state.Pets.FindIndex(p => p.Id == petId);
        if (index < 0)
        {
            return new RemoveResult(false, "PET_NOT_FOUND", "Không tìm thấy pet.");
        }

        var petName = state.Pets[index].Name;
        state.Pets.RemoveAt(index);
        return new RemoveResult(true, "REMOVED", $"Đã xóa {petName} khỏi desktop.");
    }

    public RenameResult RenamePet(AppState state, Guid petId, string rawNewName)
    {
        ArgumentNullException.ThrowIfNull(state);

        var pet = state.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet is null)
        {
            return new RenameResult(false, "PET_NOT_FOUND", "Không tìm thấy pet.");
        }

        var trimmed = (rawNewName ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return new RenameResult(false, "INVALID_NAME_EMPTY", "Tên pet không được để trống.");
        }

        if (trimmed.Length > MaxNameLength)
        {
            return new RenameResult(false, "INVALID_NAME_LENGTH", $"Tên pet tối đa {MaxNameLength} ký tự.");
        }

        pet.Name = trimmed;
        return new RenameResult(true, "RENAMED", $"Đã đổi tên thành {trimmed}.");
    }
}
