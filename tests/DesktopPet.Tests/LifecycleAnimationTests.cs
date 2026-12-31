using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using Xunit;

namespace DesktopPet.Tests;

public sealed class LifecycleAnimationTests
{
    private static readonly GrowthStage[] StudioAgeStages =
    [
        GrowthStage.Newborn,
        GrowthStage.Juvenile,
        GrowthStage.Teen,
        GrowthStage.MiddleAged,
        GrowthStage.Senior
    ];

    private static readonly PetSpecies[] AllSpecies = Enum.GetValues<PetSpecies>();
    private static readonly PetSpecies[] FlyingSpecies = [PetSpecies.Bird, PetSpecies.Dragon, PetSpecies.Owl];

    private static string FindSpritesRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "DesktopPet.App", "Assets", "Sprites");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate src/DesktopPet.App/Assets/Sprites from " + AppContext.BaseDirectory);
    }

    [Fact]
    public void StudioAgeStagesResolveStageSpecificAnimationsWithoutFallingBack()
    {
        foreach (var stage in StudioAgeStages)
        {
            var stagePrefix = $"ages/{LifecycleSpritePathResolver.GetStageFolder(stage)}/";
            foreach (var species in AllSpecies)
            {
                var sp = LifecycleSpritePathResolver.GetSpeciesFolder(species);

                Assert.Equal($"{stagePrefix}{sp}.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Idle, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/walk_a.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Walk, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/walk_b.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Walk, 0, 1));
                Assert.Equal($"{stagePrefix}{sp}/walk_a.png",
                    LifecycleSpritePathResolver.ResolveAgeWalkPath(species, stage, secondStep: false));
                Assert.Equal($"{stagePrefix}{sp}/walk_b.png",
                    LifecycleSpritePathResolver.ResolveAgeWalkPath(species, stage, secondStep: true));
                Assert.Equal($"{stagePrefix}{sp}/happy.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Happy, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/eat.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Eat, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/sleep.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Sleep, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/hurt.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Hurt, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/hurt.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Sick, 0, 0));
                Assert.Equal($"{stagePrefix}{sp}/dragged.png",
                    LifecycleSpritePathResolver.ResolveStatePath(species, stage, true, PetAnimationState.Dragged, 0, 0));

                Assert.Equal($"{stagePrefix}{sp}/seated.png",
                    LifecycleSpritePathResolver.ResolveRidePosePath(species, stage, 1));
                Assert.Equal($"{stagePrefix}{sp}/sliding.png",
                    LifecycleSpritePathResolver.ResolveRidePosePath(species, stage, 2));
                Assert.Equal($"{stagePrefix}{sp}/landing.png",
                    LifecycleSpritePathResolver.ResolveRidePosePath(species, stage, 3));
                Assert.Equal($"{stagePrefix}{sp}/climb_a.png",
                    LifecycleSpritePathResolver.ResolveRidePosePath(species, stage, 4));
                Assert.Equal($"{stagePrefix}{sp}/climb_b.png",
                    LifecycleSpritePathResolver.ResolveRidePosePath(species, stage, 5));
            }
        }
    }

    [Fact]
    public void FlyingSpritesResolvePerAgeStageAndExcludeNewbornAndGroundSpecies()
    {
        foreach (var species in FlyingSpecies)
        {
            Assert.Null(LifecycleSpritePathResolver.ResolveFlyingPath(species, GrowthStage.Newborn, 0));
            Assert.Null(LifecycleSpritePathResolver.ResolveFlyingPath(species, GrowthStage.Egg, 0));

            foreach (var stage in new[] { GrowthStage.Juvenile, GrowthStage.Teen, GrowthStage.MiddleAged, GrowthStage.Senior })
            {
                var st = LifecycleSpritePathResolver.GetStageFolder(stage);
                var sp = LifecycleSpritePathResolver.GetSpeciesFolder(species);
                Assert.Equal($"ages/{st}/{sp}/fly_up.png",
                    LifecycleSpritePathResolver.ResolveFlyingPath(species, stage, 0));
                Assert.Equal($"ages/{st}/{sp}/fly_down.png",
                    LifecycleSpritePathResolver.ResolveFlyingPath(species, stage, 1));
            }
        }

        Assert.Null(LifecycleSpritePathResolver.ResolveFlyingPath(PetSpecies.Cat, GrowthStage.Teen, 0));
        Assert.Equal("bird/walk.png", LifecycleSpritePathResolver.ResolveFlyingPath(PetSpecies.Bird, GrowthStage.Baby, 0));
        Assert.Equal("bird/idle.png", LifecycleSpritePathResolver.ResolveFlyingPath(PetSpecies.Bird, GrowthStage.Baby, 1));
        Assert.Equal("adult/owl/happy.png", LifecycleSpritePathResolver.ResolveFlyingPath(PetSpecies.Owl, GrowthStage.Adult, 0));
        Assert.Equal("adult/owl/idle.png", LifecycleSpritePathResolver.ResolveFlyingPath(PetSpecies.Owl, GrowthStage.Adult, 1));
    }

    [Fact]
    public void BabyAdultAndDeadSpritesPreserveExistingPaths()
    {
        Assert.Equal("cat/idle.png",
            LifecycleSpritePathResolver.ResolveStatePath(PetSpecies.Cat, GrowthStage.Baby, true, PetAnimationState.Idle, 0, 0));
        Assert.Equal("play/youngcat1.png",
            LifecycleSpritePathResolver.ResolveRidePosePath(PetSpecies.Cat, GrowthStage.Baby, 1));

        Assert.Equal("adult/cat/idle.png",
            LifecycleSpritePathResolver.ResolveStatePath(PetSpecies.Cat, GrowthStage.Adult, true, PetAnimationState.Idle, 0, 0));
        Assert.Equal("play/adultcat2.png",
            LifecycleSpritePathResolver.ResolveRidePosePath(PetSpecies.Cat, GrowthStage.Adult, 2));

        Assert.Equal("props/tombstone.png",
            LifecycleSpritePathResolver.ResolveStatePath(PetSpecies.Cat, GrowthStage.Senior, false, PetAnimationState.Idle, 0, 0));
        Assert.Equal("props/tombstone.png",
            LifecycleSpritePathResolver.ResolveStatePath(PetSpecies.Cat, GrowthStage.Senior, true, PetAnimationState.Dead, 0, 0));
    }

    [Fact]
    public void EveryResolvedLifecycleAnimationSpriteExistsOnDisk()
    {
        var spritesRoot = FindSpritesRoot();
        var checkedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var stage in StudioAgeStages)
        {
            foreach (var species in AllSpecies)
            {
                foreach (var rel in LifecycleSpritePathResolver.GetWarmupPaths(species, stage))
                {
                    checkedPaths.Add(rel);
                    var fullPath = Path.Combine(spritesRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                    Assert.True(File.Exists(fullPath), $"Missing sprite asset: {rel}");
                    Assert.True(new FileInfo(fullPath).Length > 1000, $"Corrupt/empty sprite asset: {rel}");
                }
            }
        }

        // 5 stages * 16 species * 13 poses (idle + 12 animations) + 4 flying stages * 3 flying species * 2 flight frames
        Assert.Equal(5 * 16 * 13 + 4 * 3 * 2, checkedPaths.Count);
    }
}
