using DesktopPet.Core.Models;
using DesktopPet.Core.Services;

namespace DesktopPet.Core.Sprites;

/// <summary>
/// Resolves relative sprite asset paths (under Assets/Sprites/) for every growth stage,
/// species, animation state, ride pose, ladder frame, walk stride, and flight wingbeat.
/// </summary>
public static class LifecycleSpritePathResolver
{
    public static bool HasAgePoseSuite(GrowthStage stage) =>
        stage is GrowthStage.Newborn or GrowthStage.Juvenile or GrowthStage.Teen
            or GrowthStage.MiddleAged or GrowthStage.Senior;

    public static string GetStageFolder(GrowthStage stage) => stage switch
    {
        GrowthStage.Newborn => "newborn",
        GrowthStage.Juvenile => "juvenile",
        GrowthStage.Teen => "teen",
        GrowthStage.MiddleAged => "middleaged",
        GrowthStage.Senior => "senior",
        _ => stage.ToString().ToLowerInvariant()
    };

    public static string GetSpeciesFolder(PetSpecies species) => species switch
    {
        PetSpecies.Cat => "cat",
        PetSpecies.Dog => "dog",
        PetSpecies.Bunny => "bunny",
        PetSpecies.Fox => "fox",
        PetSpecies.Capybara => "capybara",
        PetSpecies.Dragon => "dragon",
        PetSpecies.Panda => "panda",
        PetSpecies.Penguin => "penguin",
        PetSpecies.Bird => "bird",
        PetSpecies.Slime => "slime",
        PetSpecies.Otter => "otter",
        PetSpecies.RedPanda => "redpanda",
        PetSpecies.Frog => "frog",
        PetSpecies.Axolotl => "axolotl",
        PetSpecies.Owl => "owl",
        PetSpecies.Pepe => "pepe",
        PetSpecies.Hazen => "hazen",
        _ => "cat"
    };

    public static string? ResolveAgePortraitPath(PetSpecies species, GrowthStage stage)
    {
        if (!HasAgePoseSuite(stage))
        {
            return null;
        }

        return $"ages/{GetStageFolder(stage)}/{GetSpeciesFolder(species)}.png";
    }

    public static string? ResolveAgePosePath(PetSpecies species, GrowthStage stage, string poseName)
    {
        if (!HasAgePoseSuite(stage))
        {
            return null;
        }

        return $"ages/{GetStageFolder(stage)}/{GetSpeciesFolder(species)}/{poseName}.png";
    }

    public static string? ResolveAgeWalkPath(PetSpecies species, GrowthStage stage, bool secondStep)
    {
        if (!HasAgePoseSuite(stage))
        {
            return null;
        }

        return ResolveAgePosePath(species, stage, secondStep ? "walk_b" : "walk_a");
    }

    public static string? ResolveRidePosePath(PetSpecies species, GrowthStage stage, int poseIndex)
    {
        if (poseIndex <= 0)
        {
            return null;
        }

        if (HasAgePoseSuite(stage))
        {
            var poseName = poseIndex switch
            {
                1 => "seated",
                2 => "sliding",
                3 => "landing",
                4 => "climb_a",
                5 => "climb_b",
                _ => null
            };
            return poseName is null ? null : ResolveAgePosePath(species, stage, poseName);
        }

        var group = PetCareService.UsesAdultSprites(stage) ? "adult" : "young";
        return $"play/{group}{GetSpeciesFolder(species)}{poseIndex}.png";
    }

    public static string? ResolveFlyingPath(PetSpecies species, GrowthStage stage, int flapFrame)
    {
        if (!DesktopWorldEngine.CanFly(species) || stage is GrowthStage.Egg or GrowthStage.Newborn)
        {
            return null;
        }

        bool wingsUp = (flapFrame & 1) == 0;
        if (HasAgePoseSuite(stage))
        {
            return ResolveAgePosePath(species, stage, wingsUp ? "fly_up" : "fly_down");
        }

        if (PetCareService.UsesAdultSprites(stage))
        {
            return $"adult/{GetSpeciesFolder(species)}/{(wingsUp ? "happy" : "idle")}.png";
        }

        return species switch
        {
            PetSpecies.Owl => wingsUp ? "play/owl2.png" : "owl/idle.png",
            PetSpecies.Bird => wingsUp ? "bird/walk.png" : "bird/idle.png",
            PetSpecies.Dragon => wingsUp ? "dragon/walk.png" : "dragon/idle.png",
            _ => null
        };
    }

    public static string ResolveStatePath(
        PetSpecies species,
        GrowthStage stage,
        bool isAlive,
        PetAnimationState state,
        double hopOffsetY,
        int animationFrameIndex)
    {
        if (!isAlive || state == PetAnimationState.Dead)
        {
            return "props/tombstone.png";
        }

        if (HasAgePoseSuite(stage))
        {
            return state switch
            {
                PetAnimationState.Dragged => ResolveAgePosePath(species, stage, "dragged")!,
                PetAnimationState.Hurt => ResolveAgePosePath(species, stage, "hurt")!,
                PetAnimationState.Sick => ResolveAgePosePath(species, stage, "hurt")!,
                PetAnimationState.Sleep => ResolveAgePosePath(species, stage, "sleep")!,
                PetAnimationState.Happy => ResolveAgePosePath(species, stage, "happy")!,
                PetAnimationState.Eat => ResolveAgePosePath(species, stage, "eat")!,
                PetAnimationState.Walk => ResolveAgeWalkPath(
                    species,
                    stage,
                    secondStep: hopOffsetY < -1.8 || (hopOffsetY >= -0.05 && animationFrameIndex % 2 == 1))!,
                _ => ResolveAgePortraitPath(species, stage)!
            };
        }

        var folder = GetSpeciesFolder(species);
        var pose = state switch
        {
            PetAnimationState.Dragged => "dragged",
            PetAnimationState.Hurt => "hurt",
            PetAnimationState.Sick => "hurt",
            PetAnimationState.Sleep => "sleep",
            PetAnimationState.Happy => "happy",
            PetAnimationState.Eat => "happy",
            PetAnimationState.Walk => hopOffsetY < -1.8 || (hopOffsetY >= -0.05 && animationFrameIndex % 2 == 1)
                ? "walk"
                : "idle",
            _ => "idle"
        };

        if (PetCareService.UsesAdultSprites(stage))
        {
            return $"adult/{folder}/{pose}.png";
        }

        return $"{folder}/{pose}.png";
    }

    public static IReadOnlyList<string> GetWarmupPaths(PetSpecies species, GrowthStage stage)
    {
        if (HasAgePoseSuite(stage))
        {
            var list = new List<string>
            {
                ResolveAgePortraitPath(species, stage)!,
                ResolveAgePosePath(species, stage, "walk_a")!,
                ResolveAgePosePath(species, stage, "walk_b")!,
                ResolveAgePosePath(species, stage, "happy")!,
                ResolveAgePosePath(species, stage, "eat")!,
                ResolveAgePosePath(species, stage, "sleep")!,
                ResolveAgePosePath(species, stage, "hurt")!,
                ResolveAgePosePath(species, stage, "dragged")!,
                ResolveAgePosePath(species, stage, "seated")!,
                ResolveAgePosePath(species, stage, "sliding")!,
                ResolveAgePosePath(species, stage, "landing")!,
                ResolveAgePosePath(species, stage, "climb_a")!,
                ResolveAgePosePath(species, stage, "climb_b")!
            };
            if (stage != GrowthStage.Newborn && DesktopWorldEngine.CanFly(species))
            {
                list.Add(ResolveAgePosePath(species, stage, "fly_up")!);
                list.Add(ResolveAgePosePath(species, stage, "fly_down")!);
            }
            return list;
        }

        var folder = GetSpeciesFolder(species);
        if (PetCareService.UsesAdultSprites(stage))
        {
            return
            [
                $"adult/{folder}/body.png",
                $"adult/{folder}/left.png",
                $"adult/{folder}/right.png",
                $"play/adult{folder}1.png",
                $"play/adult{folder}2.png",
                $"play/adult{folder}3.png",
                $"play/adult{folder}4.png",
                $"play/adult{folder}5.png"
            ];
        }

        return
        [
            $"play/{folder}0.png",
            $"play/{folder}1.png",
            $"play/{folder}2.png",
            $"play/young{folder}1.png",
            $"play/young{folder}2.png",
            $"play/young{folder}3.png",
            $"play/young{folder}4.png",
            $"play/young{folder}5.png"
        ];
    }
}
