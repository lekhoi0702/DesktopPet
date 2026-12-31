using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed class WardrobeService
{
    public static bool CanOpenWardrobe(PetEntity? pet) =>
        pet is not null && pet.IsAlive && pet.Stage != GrowthStage.Egg;

    public static string ResolveEffectiveOutfitId(
        PetEntity? pet,
        Func<string, PetSpecies, GrowthStage, bool>? assetAvailabilityCheck = null)
    {
        if (!CanOpenWardrobe(pet))
        {
            return OutfitCatalog.DefaultOutfitId;
        }

        var normalized = OutfitCatalog.NormalizeId(pet!.OutfitId);
        if (OutfitCatalog.IsDefault(normalized))
        {
            return OutfitCatalog.DefaultOutfitId;
        }

        if (!OutfitCatalog.IsSupported(normalized, pet.Species, pet.Stage))
        {
            return OutfitCatalog.DefaultOutfitId;
        }

        if (assetAvailabilityCheck is not null && !assetAvailabilityCheck(normalized, pet.Species, pet.Stage))
        {
            return OutfitCatalog.DefaultOutfitId;
        }

        return normalized;
    }

    public WardrobeChangeResult EquipOutfit(
        PetEntity pet,
        string? outfitId,
        Func<string, PetSpecies, GrowthStage, bool>? assetAvailabilityCheck = null)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive)
        {
            return new WardrobeChangeResult(
                false,
                "PET_DEAD",
                "Pet đã mất, không thể thay trang phục.",
                OutfitCatalog.NormalizeId(pet.OutfitId));
        }

        if (pet.Stage == GrowthStage.Egg)
        {
            return new WardrobeChangeResult(
                false,
                "EGG_NO_WARDROBE",
                "Trứng chưa thể mở tủ đồ.",
                OutfitCatalog.NormalizeId(pet.OutfitId));
        }

        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (OutfitCatalog.IsDefault(normalized))
        {
            pet.OutfitId = OutfitCatalog.DefaultOutfitId;
            return new WardrobeChangeResult(
                true,
                "OUTFIT_RESET",
                $"Đã đưa {pet.Name} về trang phục mặc định.",
                OutfitCatalog.DefaultOutfitId);
        }

        if (!OutfitCatalog.TryGet(normalized, out var definition) || definition is null)
        {
            return new WardrobeChangeResult(
                false,
                "OUTFIT_NOT_FOUND",
                "Không tìm thấy bộ trang phục này.",
                OutfitCatalog.NormalizeId(pet.OutfitId));
        }

        if (!OutfitCatalog.IsSupported(definition.Id, pet.Species, pet.Stage))
        {
            return new WardrobeChangeResult(
                false,
                "OUTFIT_UNSUPPORTED",
                $"Bộ {definition.DisplayName} hiện chưa hỗ trợ loài hoặc độ tuổi này.",
                OutfitCatalog.NormalizeId(pet.OutfitId));
        }

        if (assetAvailabilityCheck is not null && !assetAvailabilityCheck(definition.Id, pet.Species, pet.Stage))
        {
            return new WardrobeChangeResult(
                false,
                "OUTFIT_ASSET_UNAVAILABLE",
                $"Bộ {definition.DisplayName} chưa đủ hình ảnh cho độ tuổi hiện tại.",
                OutfitCatalog.NormalizeId(pet.OutfitId));
        }

        pet.OutfitId = definition.Id;
        return new WardrobeChangeResult(
            true,
            "OUTFIT_EQUIPPED",
            $"Đã cho {pet.Name} mặc bộ {definition.DisplayName}!",
            definition.Id);
    }

    public WardrobeChangeResult ResetToDefault(PetEntity pet) =>
        EquipOutfit(pet, OutfitCatalog.DefaultOutfitId);
}
