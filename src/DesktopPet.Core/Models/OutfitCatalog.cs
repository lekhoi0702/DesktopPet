using System.Collections.Frozen;

namespace DesktopPet.Core.Models;

public sealed record OutfitDefinition(
    string Id,
    string DisplayName,
    string Description,
    string AccentHex,
    IReadOnlySet<PetSpecies> SupportedSpecies,
    IReadOnlySet<GrowthStage> SupportedStages,
    bool IsDefault = false,
    string CollectionName = "Cơ bản");

public static class OutfitCatalog
{
    public const string DefaultOutfitId = "default";

    // Bộ sưu tập Gốc (Mèo, Rồng, Slime)
    public const string RainDuckOutfitId = "rain-duck";
    public const string BerryBakerOutfitId = "berry-baker";
    public const string AstronomerOutfitId = "astronomer";

    // Việt Nam thân thương (Gấu trúc, Gấu mèo đỏ, Capybara)
    public const string AoDaiTetOutfitId = "ao-dai-tet";
    public const string MidAutumnOutfitId = "mid-autumn";
    public const string AoBaBaOutfitId = "ao-ba-ba";

    // Ngôi làng nhỏ (Cún, Thỏ, Cáo)
    public const string LittlePostmanOutfitId = "little-postman";
    public const string SunflowerGardenerOutfitId = "sunflower-gardener";
    public const string LittleDetectiveOutfitId = "little-detective";

    // Bí mật đầm sen (Ếch, Rái cá, Axolotl)
    public const string CoralDiverOutfitId = "coral-diver";
    public const string LotusFairyOutfitId = "lotus-fairy";
    public const string PirateCaptainOutfitId = "pirate-captain";

    // Hành trình trên mây (Chim, Cú mèo, Chim cánh cụt)
    public const string CloudConductorOutfitId = "cloud-conductor";
    public const string CloudPajamasOutfitId = "cloud-pajamas";
    public const string AstronautOutfitId = "astronaut";

    // Vương quốc phép thuật (Mèo, Rồng, Slime)
    public const string MushroomWitchOutfitId = "mushroom-witch";
    public const string HoneyBeeOutfitId = "honey-bee";
    public const string FrostRoyalOutfitId = "frost-royal";

    // Bộ sưu tập riêng của Ếch Suy (Pepe)
    public const string PepeHeartShortsOutfitId = "pepe-heart-shorts";

    public static readonly IReadOnlySet<PetSpecies> AllSpecies =
        Enum.GetValues<PetSpecies>().ToFrozenSet();

    public static readonly IReadOnlySet<GrowthStage> AllLivingStages =
        new GrowthStage[]
        {
            GrowthStage.Newborn,
            GrowthStage.Baby,
            GrowthStage.Juvenile,
            GrowthStage.Teen,
            GrowthStage.Adult,
            GrowthStage.MiddleAged,
            GrowthStage.Senior
        }.ToFrozenSet();

    private static readonly IReadOnlySet<PetSpecies> TrioClassicMagic =
        new[] { PetSpecies.Cat, PetSpecies.Dragon, PetSpecies.Slime }.ToFrozenSet();

    private static readonly IReadOnlySet<PetSpecies> TrioVietnam =
        new[] { PetSpecies.Panda, PetSpecies.RedPanda, PetSpecies.Capybara }.ToFrozenSet();

    private static readonly IReadOnlySet<PetSpecies> TrioVillage =
        new[] { PetSpecies.Dog, PetSpecies.Bunny, PetSpecies.Fox }.ToFrozenSet();

    private static readonly IReadOnlySet<PetSpecies> TrioLagoon =
        new[] { PetSpecies.Frog, PetSpecies.Otter, PetSpecies.Axolotl }.ToFrozenSet();

    private static readonly IReadOnlySet<PetSpecies> TrioSky =
        new[] { PetSpecies.Bird, PetSpecies.Owl, PetSpecies.Penguin }.ToFrozenSet();

    private static readonly IReadOnlySet<PetSpecies> SoloPepe =
        new[] { PetSpecies.Pepe }.ToFrozenSet();

    private static readonly IReadOnlyList<OutfitDefinition> CatalogItems =
    [
        new OutfitDefinition(
            Id: DefaultOutfitId,
            DisplayName: "Mặc định",
            Description: "Đồng phục áo polo xanh trắng mặc định cho toàn bộ pet.",
            AccentHex: "#1D4ED8",
            SupportedSpecies: AllSpecies,
            SupportedStages: AllLivingStages,
            IsDefault: true,
            CollectionName: "Đồng phục"),

        // Bộ sưu tập Gốc
        new OutfitDefinition(
            Id: AstronomerOutfitId,
            DisplayName: "Nhà thiên văn",
            Description: "Mũ nồi xanh đêm trăng vàng, áo choàng thêu chòm sao & ghim sao ngọc.",
            AccentHex: "#384B84",
            SupportedSpecies: TrioClassicMagic,
            SupportedStages: AllLivingStages,
            CollectionName: "Kinh điển"),
        new OutfitDefinition(
            Id: RainDuckOutfitId,
            DisplayName: "Mưa vịt vàng",
            Description: "Áo mưa vàng mật ong, khóa xanh ngọc, mũ chống nước & túi vịt nhỏ.",
            AccentHex: "#F0B429",
            SupportedSpecies: TrioClassicMagic,
            SupportedStages: AllLivingStages,
            CollectionName: "Kinh điển"),
        new OutfitDefinition(
            Id: BerryBakerOutfitId,
            DisplayName: "Tiệm bánh dâu",
            Description: "Mũ đầu bếp bông trắng gắn dâu tây & tạp dề caro hồng viền ren.",
            AccentHex: "#E86F82",
            SupportedSpecies: TrioClassicMagic,
            SupportedStages: AllLivingStages,
            CollectionName: "Kinh điển"),

        // Vương quốc phép thuật
        new OutfitDefinition(
            Id: MushroomWitchOutfitId,
            DisplayName: "Phù thủy nấm đỏ",
            Description: "Mũ nấm đỏ chấm trắng điểm hoa rừng & áo choàng lá xanh rêu.",
            AccentHex: "#C94C4C",
            SupportedSpecies: TrioClassicMagic,
            SupportedStages: AllLivingStages,
            CollectionName: "Phép thuật"),
        new OutfitDefinition(
            Id: HoneyBeeOutfitId,
            DisplayName: "Ong mật đáng yêu",
            Description: "Mũ râu ong bông mềm, áo len sọc vàng nâu, cánh trong & hũ mật ngọt.",
            AccentHex: "#E6A22E",
            SupportedSpecies: TrioClassicMagic,
            SupportedStages: AllLivingStages,
            CollectionName: "Phép thuật"),
        new OutfitDefinition(
            Id: FrostRoyalOutfitId,
            DisplayName: "Hoàng gia băng tuyết",
            Description: "Vương miện pha lê tuyết & áo choàng nhung xanh viền lông trắng.",
            AccentHex: "#4E7AC7",
            SupportedSpecies: TrioClassicMagic,
            SupportedStages: AllLivingStages,
            CollectionName: "Phép thuật"),

        // Việt Nam thân thương
        new OutfitDefinition(
            Id: AoDaiTetOutfitId,
            DisplayName: "Áo dài Tết",
            Description: "Áo dài đỏ thêu hoa mai vàng rực rỡ kèm khăn đóng truyền thống.",
            AccentHex: "#D63A3A",
            SupportedSpecies: TrioVietnam,
            SupportedStages: AllLivingStages,
            CollectionName: "Việt Nam"),
        new OutfitDefinition(
            Id: MidAutumnOutfitId,
            DisplayName: "Trung thu đèn ông sao",
            Description: "Áo gấm xanh ngọc họa tiết trăng thỏ cùng chiếc đèn ông sao đỏ.",
            AccentHex: "#2F7D63",
            SupportedSpecies: TrioVietnam,
            SupportedStages: AllLivingStages,
            CollectionName: "Việt Nam"),
        new OutfitDefinition(
            Id: AoBaBaOutfitId,
            DisplayName: "Áo bà ba miền Tây",
            Description: "Nón lá, khăn rằn, áo bà ba nâu mộc mạc ôm bó lúa chín vàng.",
            AccentHex: "#8C6239",
            SupportedSpecies: TrioVietnam,
            SupportedStages: AllLivingStages,
            CollectionName: "Việt Nam"),

        // Ngôi làng nhỏ
        new OutfitDefinition(
            Id: LittlePostmanOutfitId,
            DisplayName: "Bưu tá tí hon",
            Description: "Mũ bưu điện, áo choàng đỏ & túi da đeo chéo đựng thư gửi bạn.",
            AccentHex: "#B84A39",
            SupportedSpecies: TrioVillage,
            SupportedStages: AllLivingStages,
            CollectionName: "Ngôi làng nhỏ"),
        new OutfitDefinition(
            Id: SunflowerGardenerOutfitId,
            DisplayName: "Làm vườn hướng dương",
            Description: "Mũ rơm cài hoa hướng dương, yếm xanh & giỏ dụng cụ chăm cây.",
            AccentHex: "#E3A82B",
            SupportedSpecies: TrioVillage,
            SupportedStages: AllLivingStages,
            CollectionName: "Ngôi làng nhỏ"),
        new OutfitDefinition(
            Id: LittleDetectiveOutfitId,
            DisplayName: "Thám tử nhí",
            Description: "Mũ caro thám tử, áo khoác nâu cổ điển & kính lúp soi manh mối.",
            AccentHex: "#8E5B3E",
            SupportedSpecies: TrioVillage,
            SupportedStages: AllLivingStages,
            CollectionName: "Ngôi làng nhỏ"),

        // Bí mật đầm sen
        new OutfitDefinition(
            Id: CoralDiverOutfitId,
            DisplayName: "Thợ lặn san hô",
            Description: "Kính lặn đồng cổ, bộ đồ lặn xanh ngọc & bình dưỡng khí thám hiểm.",
            AccentHex: "#2E8B8B",
            SupportedSpecies: TrioLagoon,
            SupportedStages: AllLivingStages,
            CollectionName: "Đầm sen"),
        new OutfitDefinition(
            Id: LotusFairyOutfitId,
            DisplayName: "Tiên hoa sen",
            Description: "Vương miện búp sen hồng, áo cánh lá xanh & đôi cánh mỏng lấp lánh.",
            AccentHex: "#E38AA6",
            SupportedSpecies: TrioLagoon,
            SupportedStages: AllLivingStages,
            CollectionName: "Đầm sen"),
        new OutfitDefinition(
            Id: PirateCaptainOutfitId,
            DisplayName: "Thuyền trưởng hải tặc",
            Description: "Mũ hải tặc lông vũ mỏ neo, áo khoác đỏ đô & bản đồ kho báu.",
            AccentHex: "#7D3044",
            SupportedSpecies: TrioLagoon,
            SupportedStages: AllLivingStages,
            CollectionName: "Đầm sen"),

        // Hành trình trên mây
        new OutfitDefinition(
            Id: CloudConductorOutfitId,
            DisplayName: "Trưởng tàu mây",
            Description: "Mũ trưởng tàu cánh vàng, áo choàng xanh đêm & đồng hồ quả quýt.",
            AccentHex: "#2D3E66",
            SupportedSpecies: TrioSky,
            SupportedStages: AllLivingStages,
            CollectionName: "Trên mây"),
        new OutfitDefinition(
            Id: CloudPajamasOutfitId,
            DisplayName: "Giấc ngủ bồng bềnh",
            Description: "Mũ ngủ sọc tím gắn sao, áo choàng bông ấm áp ôm gối mây êm.",
            AccentHex: "#9E82C9",
            SupportedSpecies: TrioSky,
            SupportedStages: AllLivingStages,
            CollectionName: "Trên mây"),
        new OutfitDefinition(
            Id: AstronautOutfitId,
            DisplayName: "Phi hành gia",
            Description: "Bộ đồ du hành vũ trụ trắng tinh khôi cùng ba lô tên lửa mini.",
            AccentHex: "#E07A3F",
            SupportedSpecies: TrioSky,
            SupportedStages: AllLivingStages,
            CollectionName: "Trên mây"),

        // Bộ sưu tập riêng của Ếch Suy (Pepe)
        new OutfitDefinition(
            Id: PepeHeartShortsOutfitId,
            DisplayName: "Quần trái tim nguyên bản",
            Description: "Chiếc quần trái tim kinh điển của Pepe với đủ tư thế đi bộ, ngồi ôm gối suy & nằm ngủ.",
            AccentHex: "#C93B4B",
            SupportedSpecies: SoloPepe,
            SupportedStages: AllLivingStages,
            CollectionName: "Ếch Suy")
    ];

    private static readonly FrozenDictionary<string, OutfitDefinition> ById =
        CatalogItems.ToFrozenDictionary(o => o.Id, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<OutfitDefinition> All => CatalogItems;

    public static OutfitDefinition Default => CatalogItems[0];

    public static string NormalizeId(string? outfitId)
    {
        if (string.IsNullOrWhiteSpace(outfitId))
        {
            return DefaultOutfitId;
        }

        return outfitId.Trim().ToLowerInvariant();
    }

    public static bool IsDefault(string? outfitId) =>
        string.Equals(NormalizeId(outfitId), DefaultOutfitId, StringComparison.OrdinalIgnoreCase);

    public static bool TryGet(string? outfitId, out OutfitDefinition? definition)
    {
        var normalized = NormalizeId(outfitId);
        return ById.TryGetValue(normalized, out definition);
    }

    public static OutfitDefinition GetOrDefault(string? outfitId) =>
        TryGet(outfitId, out var def) && def is not null ? def : Default;

    public static bool IsSupported(string? outfitId, PetSpecies species, GrowthStage stage)
    {
        if (!TryGet(outfitId, out var def) || def is null)
        {
            return false;
        }

        return def.SupportedSpecies.Contains(species) && def.SupportedStages.Contains(stage);
    }

    public static IReadOnlyList<OutfitDefinition> GetAvailableFor(PetSpecies species, GrowthStage stage) =>
        CatalogItems
            .Where(o => o.SupportedSpecies.Contains(species) && o.SupportedStages.Contains(stage))
            .ToArray();
}
