using DesktopPet.Core.Models;
using DesktopPet.Core.Services;

namespace DesktopPet.Core.Sprites;

/// <summary>
/// Resolves relative sprite asset paths (under Assets/Sprites/outfits/) for dressed pets.
/// Uses canonical pose names across all 7 living stages so Baby and Adult outfits distinguish
/// every animation state cleanly without ever leaking default attire.
/// </summary>
public static class OutfitSpritePathResolver
{
    public static readonly IReadOnlyList<string> StandardPoseNames =
    [
        "idle",
        "walk_a",
        "walk_b",
        "happy",
        "eat",
        "sleep",
        "hurt",
        "dragged",
        "seated",
        "sliding",
        "landing",
        "climb_a",
        "climb_b"
    ];

    public static readonly IReadOnlyList<string> FlightPoseNames =
    [
        "fly_up",
        "fly_down"
    ];

    public static string? GetOutfitStageFolder(GrowthStage stage) => stage switch
    {
        GrowthStage.Newborn => "newborn",
        GrowthStage.Baby => "baby",
        GrowthStage.Juvenile => "juvenile",
        GrowthStage.Teen => "teen",
        GrowthStage.Adult => "adult",
        GrowthStage.MiddleAged => "middleaged",
        GrowthStage.Senior => "senior",
        _ => null
    };

    public static string? ResolveSharedIdlePath(string? outfitId, PetSpecies species)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        var speciesFolder = LifecycleSpritePathResolver.GetSpeciesFolder(species);
        return $"outfits/{normalized}/shared/{speciesFolder}/idle.png";
    }

    public static string? ResolvePosePath(string? outfitId, PetSpecies species, GrowthStage stage, string poseName)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (OutfitCatalog.IsDefault(normalized) || string.IsNullOrWhiteSpace(poseName))
        {
            return null;
        }

        var stageFolder = GetOutfitStageFolder(stage);
        if (stageFolder is null)
        {
            return null;
        }

        var speciesFolder = LifecycleSpritePathResolver.GetSpeciesFolder(species);
        return $"outfits/{normalized}/{stageFolder}/{speciesFolder}/{poseName}.png";
    }

    public static string? ResolveStatePath(
        string? outfitId,
        PetSpecies species,
        GrowthStage stage,
        bool isAlive,
        PetAnimationState state,
        double hopOffsetY,
        int animationFrameIndex)
    {
        if (!isAlive || state == PetAnimationState.Dead || stage == GrowthStage.Egg || OutfitCatalog.IsDefault(outfitId))
        {
            return null;
        }

        var poseName = state switch
        {
            PetAnimationState.Dragged => "dragged",
            PetAnimationState.Hurt => "hurt",
            PetAnimationState.Sick => "hurt",
            PetAnimationState.Sleep => "sleep",
            PetAnimationState.Happy => "happy",
            PetAnimationState.Eat => "eat",
            PetAnimationState.Walk => hopOffsetY < -1.8 || (hopOffsetY >= -0.05 && animationFrameIndex % 2 == 1)
                ? "walk_b"
                : "walk_a",
            _ => "idle"
        };

        return ResolvePosePath(outfitId, species, stage, poseName);
    }

    public static string? ResolveWalkPath(string? outfitId, PetSpecies species, GrowthStage stage, bool secondStep)
    {
        if (stage == GrowthStage.Egg || OutfitCatalog.IsDefault(outfitId))
        {
            return null;
        }

        return ResolvePosePath(outfitId, species, stage, secondStep ? "walk_b" : "walk_a");
    }

    public static string? ResolveRidePosePath(string? outfitId, PetSpecies species, GrowthStage stage, int poseIndex)
    {
        if (poseIndex <= 0 || stage == GrowthStage.Egg || OutfitCatalog.IsDefault(outfitId))
        {
            return null;
        }

        var poseName = poseIndex switch
        {
            1 => "seated",
            2 => "sliding",
            3 => "landing",
            4 => "climb_a",
            5 => "climb_b",
            _ => null
        };

        return poseName is null ? null : ResolvePosePath(outfitId, species, stage, poseName);
    }

    public static string? ResolveFlyingPath(string? outfitId, PetSpecies species, GrowthStage stage, int flapFrame)
    {
        if (OutfitCatalog.IsDefault(outfitId) ||
            !DesktopWorldEngine.CanFly(species) ||
            stage is GrowthStage.Egg or GrowthStage.Newborn)
        {
            return null;
        }

        bool wingsUp = (flapFrame & 1) == 0;
        return ResolvePosePath(outfitId, species, stage, wingsUp ? "fly_up" : "fly_down");
    }

    public static IReadOnlyList<string> GetRequiredPosePaths(string? outfitId, PetSpecies species, GrowthStage stage)
    {
        var normalized = OutfitCatalog.NormalizeId(outfitId);
        if (OutfitCatalog.IsDefault(normalized) || GetOutfitStageFolder(stage) is null)
        {
            return [];
        }

        var list = new List<string>(StandardPoseNames.Count + FlightPoseNames.Count);
        foreach (var pose in StandardPoseNames)
        {
            list.Add(ResolvePosePath(normalized, species, stage, pose)!);
        }

        if (stage != GrowthStage.Newborn && DesktopWorldEngine.CanFly(species))
        {
            foreach (var pose in FlightPoseNames)
            {
                list.Add(ResolvePosePath(normalized, species, stage, pose)!);
            }
        }

        return list;
    }
}
