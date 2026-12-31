using DesktopPet.Core.Abstractions;
using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed class PetCareService
{
    public const int BabyExpThreshold = 30;
    public const int JuvenileExpThreshold = 90;
    public const int TeenExpThreshold = 150;
    public const int AdultExpThreshold = 400;

    public static readonly TimeSpan FeedCooldown = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan EggTapCooldown = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan PetInteractCooldown = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan BallRewardCooldown = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan BathRewardCooldown = TimeSpan.FromSeconds(20);
    public static readonly TimeSpan LaserRewardCooldown = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan StackRewardCooldown = TimeSpan.FromSeconds(20);

    private readonly IClock _clock;

    public PetCareService(IClock clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public static GrowthStage CalculateStageForExp(int exp)
    {
        if (exp >= AdultExpThreshold) return GrowthStage.Adult;
        if (exp >= TeenExpThreshold) return GrowthStage.Teen;
        if (exp >= JuvenileExpThreshold) return GrowthStage.Juvenile;
        if (exp >= BabyExpThreshold) return GrowthStage.Baby;
        return GrowthStage.Newborn;
    }

    public CareActionResult Feed(PetEntity pet, FoodType foodType)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive)
        {
            return new CareActionResult(false, "PET_DEAD", "Pet đã mất, không thể cho ăn.", SpeechBubble: "...");
        }

        if (pet.Stage == GrowthStage.Egg)
        {
            return new CareActionResult(false, "EGG_CANNOT_EAT", "Trứng chưa thể ăn, hãy chạm/vuốt ve để ấp nở!", SpeechBubble: "Ấp mình đi!");
        }

        if (pet.Satiety >= 100.0)
        {
            return new CareActionResult(false, "PET_FULL", "Pet đã no 100% rồi!", SpeechBubble: "No rồi!");
        }

        var now = _clock.UtcNow;
        if (pet.LastFedAtUtc.HasValue && (now - pet.LastFedAtUtc.Value) < FeedCooldown)
        {
            return new CareActionResult(false, "FEED_COOLDOWN", "Pet đang nhai, đợi một chút nhé!");
        }

        var food = FoodCatalog.Get(foodType);
        pet.Satiety = Math.Clamp(pet.Satiety + food.SatietyGain, 0.0, 100.0);
        pet.Happiness = Math.Clamp(pet.Happiness + food.HappinessGain, 0.0, 100.0);

        if (pet.Satiety > 0.0)
        {
            pet.ZeroSatietyMinutes = 0.0;
        }

        var expGain = pet.IsSick ? food.ExpGain / 2 : food.ExpGain;
        pet.Exp = Math.Max(0, pet.Exp + expGain);
        pet.LastFedAtUtc = now;

        var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
        var speech = evolved
            ? $"Lớn lên thành {GetStageLabel(newStage!.Value)} rồi!"
            : $"Ngon quá! ({food.DisplayName})";

        return new CareActionResult(true, "FED", $"Đã cho {pet.Name} ăn {food.DisplayName}.", evolved, newStage, speech);
    }

    public CareActionResult GiveMedicine(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive)
        {
            return new CareActionResult(false, "PET_DEAD", "Pet đã mất, không thể dùng thuốc.");
        }

        if (pet.Stage == GrowthStage.Egg)
        {
            return new CareActionResult(false, "EGG_HEALTHY", "Trứng đang khỏe mạnh, không cần thuốc.");
        }

        if (!pet.IsSick)
        {
            return new CareActionResult(false, "NOT_SICK", "Pet đang khỏe mạnh mà!", SpeechBubble: "Đang khỏe mạnh mà!");
        }

        var now = _clock.UtcNow;
        pet.IsSick = false;
        pet.Health = Math.Clamp(pet.Health + 25.0, 0.0, 100.0);
        pet.Exp = Math.Max(0, pet.Exp + 5);

        var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
        var speech = evolved
            ? $"Khỏe lại và lớn thành {GetStageLabel(newStage!.Value)}!"
            : "Đỡ hẳn rồi, cảm ơn bạn!";

        return new CareActionResult(true, "CURED", $"{pet.Name} đã khỏi ốm!", evolved, newStage, speech);
    }

    public CareActionResult PetInteract(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive)
        {
            return new CareActionResult(false, "PET_DEAD", "Pet đã mất. Bạn có thể lưu vào Sổ kỷ niệm.");
        }

        var now = _clock.UtcNow;

        if (pet.Stage == GrowthStage.Egg)
        {
            if (pet.LastPettedAtUtc.HasValue && (now - pet.LastPettedAtUtc.Value) < EggTapCooldown)
            {
                return new CareActionResult(false, "EGG_COOLDOWN", "Trứng đang ấm dần lên...", SpeechBubble: "Lắc lư~");
            }

            pet.Exp = Math.Max(0, pet.Exp + 10);
            pet.LastPettedAtUtc = now;

            var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
            var speech = evolved
                ? $"Nở rồi! Xin chào, mình là {pet.Name}!"
                : $"Ấm quá! ({pet.Exp}/{BabyExpThreshold} EXP)";

            return new CareActionResult(true, "EGG_WARMED", $"Đã ấp trứng {pet.Name}.", evolved, newStage, speech);
        }

        if (pet.LastPettedAtUtc.HasValue && (now - pet.LastPettedAtUtc.Value) < PetInteractCooldown)
        {
            return new CareActionResult(false, "PET_COOLDOWN", "Pet vẫn đang vui vẻ!", SpeechBubble: "Hihi ♥");
        }

        pet.Happiness = Math.Clamp(pet.Happiness + 10.0, 0.0, 100.0);
        pet.Exp = Math.Max(0, pet.Exp + 5);
        pet.LastPettedAtUtc = now;

        var (petEvolved, petNewStage) = ApplyEvolutionIfNeeded(pet, now);
        var petSpeech = petEvolved
            ? $"Tiến hóa thành {GetStageLabel(petNewStage!.Value)} rồi!"
            : "Thích quá ♥";

        return new CareActionResult(true, "PETTED", $"Đã vuốt ve {pet.Name}.", petEvolved, petNewStage, petSpeech);
    }

    public CareActionResult ApplyBallCatchReward(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick)
        {
            return new CareActionResult(false, "INELIGIBLE_FOR_BALL", "Chỉ pet đã nở, còn sống và khỏe mạnh mới bắt bóng được.");
        }

        var now = _clock.UtcNow;
        if (pet.LastBallRewardAtUtc.HasValue && (now - pet.LastBallRewardAtUtc.Value) < BallRewardCooldown)
        {
            return new CareActionResult(false, "BALL_COOLDOWN", "Bắt bóng vui quá!", SpeechBubble: "Bắt được rồi!");
        }

        pet.Happiness = Math.Clamp(pet.Happiness + 15.0, 0.0, 100.0);
        pet.Exp = Math.Max(0, pet.Exp + 12);
        pet.LastBallRewardAtUtc = now;

        var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
        var speech = evolved
            ? $"Bắt bóng và lớn thành {GetStageLabel(newStage!.Value)}!"
            : "Bắt được bóng rồi! ★";

        return new CareActionResult(true, "BALL_CAUGHT", $"{pet.Name} đã bắt được bóng!", evolved, newStage, speech);
    }

    public CareActionResult ApplyBathReward(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg)
        {
            return new CareActionResult(false, "INELIGIBLE_FOR_BATH", "Pet chưa thể tắm bong bóng.");
        }

        var now = _clock.UtcNow;
        if (pet.LastBathRewardAtUtc.HasValue && (now - pet.LastBathRewardAtUtc.Value) < BathRewardCooldown)
        {
            return new CareActionResult(false, "BATH_COOLDOWN", "Vẫn còn thơm phức mùi xà phòng!", SpeechBubble: "Thơm quá~");
        }

        pet.Happiness = Math.Clamp(pet.Happiness + 18.0, 0.0, 100.0);
        pet.Health = Math.Clamp(pet.Health + 15.0, 0.0, 100.0);
        pet.Exp = Math.Max(0, pet.Exp + 8);
        pet.LastBathRewardAtUtc = now;

        var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
        var speech = evolved
            ? $"Tắm sạch và lớn thành {GetStageLabel(newStage!.Value)}!"
            : "Tắm bong bóng sảng khoái quá!";

        return new CareActionResult(true, "BATHED", $"{pet.Name} đã tắm bong bóng sạch sẽ!", evolved, newStage, speech);
    }

    public CareActionResult ApplyLaserCatchReward(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick)
        {
            return new CareActionResult(false, "INELIGIBLE_FOR_LASER", "Pet hiện không thể rượt tia laser.");
        }

        var now = _clock.UtcNow;
        if (pet.LastLaserRewardAtUtc.HasValue && (now - pet.LastLaserRewardAtUtc.Value) < LaserRewardCooldown)
        {
            return new CareActionResult(false, "LASER_COOLDOWN", "Đuổi tia laser vui quá!", SpeechBubble: "Bắt trượt rồi~");
        }

        pet.Happiness = Math.Clamp(pet.Happiness + 5.0, 0.0, 100.0);
        pet.Exp = Math.Max(0, pet.Exp + 4);
        pet.LastLaserRewardAtUtc = now;

        var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
        var speech = evolved
            ? $"Bắt chấm đỏ và lớn thành {GetStageLabel(newStage!.Value)}!"
            : "Bắt được chấm đỏ rồi! ★";

        return new CareActionResult(true, "LASER_CAUGHT", $"{pet.Name} bắt được tia laser!", evolved, newStage, speech);
    }

    public CareActionResult ApplyStackReward(PetEntity pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive || pet.Stage == GrowthStage.Egg || pet.IsSick)
        {
            return new CareActionResult(false, "INELIGIBLE_FOR_STACK", "Không thể xếp chồng pet này.");
        }

        var now = _clock.UtcNow;
        if (pet.LastStackRewardAtUtc.HasValue && (now - pet.LastStackRewardAtUtc.Value) < StackRewardCooldown)
        {
            return new CareActionResult(false, "STACK_COOLDOWN", "Tháp Mochi dễ thương quá!", SpeechBubble: "Tháp Mochi ♥");
        }

        pet.Happiness = Math.Clamp(pet.Happiness + 4.0, 0.0, 100.0);
        pet.Exp = Math.Max(0, pet.Exp + 3);
        pet.LastStackRewardAtUtc = now;

        var (evolved, newStage) = ApplyEvolutionIfNeeded(pet, now);
        var speech = evolved
            ? $"Xếp tháp và lớn thành {GetStageLabel(newStage!.Value)}!"
            : "Tháp Mochi! Cõng đi chơi~ ♥";

        return new CareActionResult(true, "STACKED", $"{pet.Name} đã xếp chồng Mochi!", evolved, newStage, speech);
    }

    internal static (bool Evolved, GrowthStage? NewStage) ApplyEvolutionIfNeeded(PetEntity pet, DateTimeOffset now)
    {
        var computed = CalculateStageForExp(pet.Exp);
        var threshold = GetNextExpThreshold(pet.Stage);
        if (threshold is null || pet.Exp < threshold.Value)
        {
            return (false, null);
        }

        var previous = pet.Stage;
        pet.Stage = computed;

        if (previous == GrowthStage.Egg)
        {
            // Initialize healthy hatched stats and reset clock anchor (BR-007, AN-001)
            pet.Satiety = 80.0;
            pet.Happiness = 80.0;
            pet.Health = 100.0;
            pet.IsSick = false;
            pet.ZeroSatietyMinutes = 0.0;
            pet.LastUpdatedAtUtc = now;
        }

        return (true, computed);
    }

    public static int? GetNextExpThreshold(GrowthStage stage) => stage switch
    {
        GrowthStage.Egg or GrowthStage.Newborn => BabyExpThreshold,
        GrowthStage.Baby => JuvenileExpThreshold,
        GrowthStage.Juvenile => TeenExpThreshold,
        GrowthStage.Teen => AdultExpThreshold,
        _ => null
    };

    public static bool UsesAdultSprites(GrowthStage stage) =>
        stage is GrowthStage.Adult or GrowthStage.MiddleAged or GrowthStage.Senior;

    public static string GetStageLabel(GrowthStage stage) => stage switch
    {
        GrowthStage.Egg => "Trứng",
        GrowthStage.Newborn => "Sơ sinh",
        GrowthStage.Baby => "Nhỏ",
        GrowthStage.Juvenile => "Vừa",
        GrowthStage.Teen => "Thiếu niên",
        GrowthStage.Adult => "Trưởng thành",
        GrowthStage.MiddleAged => "Trung niên",
        GrowthStage.Senior => "Già",
        _ => stage.ToString()
    };
}
