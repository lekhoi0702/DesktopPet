namespace DesktopPet.Core.Models;

public sealed record FoodDefinition(
    FoodType Type,
    string DisplayName,
    double SatietyGain,
    double HappinessGain,
    int ExpGain);

public static class FoodCatalog
{
    private static readonly IReadOnlyList<FoodDefinition> Items =
    [
        new FoodDefinition(FoodType.Kibble, "Hạt cơ bản", 20.0, 5.0, 8),
        new FoodDefinition(FoodType.RiceBall, "Cơm nắm", 35.0, 5.0, 10),
        new FoodDefinition(FoodType.FishTreat, "Món đặc biệt", 25.0, 20.0, 15),
        new FoodDefinition(FoodType.SweetCake, "Bánh ngọt", 15.0, 30.0, 12)
    ];

    public static IReadOnlyList<FoodDefinition> All => Items;

    public static FoodDefinition Get(FoodType type)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i].Type == type)
            {
                return Items[i];
            }
        }

        throw new ArgumentOutOfRangeException(nameof(type), type, "Loại thức ăn không hợp lệ.");
    }
}
