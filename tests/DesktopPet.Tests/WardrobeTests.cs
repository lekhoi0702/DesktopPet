using DesktopPet.Core.Models;
using DesktopPet.Core.Services;
using DesktopPet.Core.Sprites;
using DesktopPet.Core.Storage;
using DesktopPet.Tests.TestDoubles;
using Xunit;

namespace DesktopPet.Tests;

public sealed class WardrobeTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _statePath;

    public WardrobeTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetWardrobeTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _statePath = Path.Combine(_tempDir, "state.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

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
    public void AC1_TwoCatsWearDifferentOutfitsAndPersistAcrossSaveReload()
    {
        var wardrobe = new WardrobeService();
        var repo = new JsonStateRepository(_statePath);

        var catA = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Adult,
            IsAlive = true
        };
        var catB = new PetEntity
        {
            Name = "Bơ",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Adult,
            IsAlive = true
        };

        var equipResult = wardrobe.EquipOutfit(catA, OutfitCatalog.AstronomerOutfitId);
        Assert.True(equipResult.Succeeded);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, equipResult.AppliedOutfitId);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, catA.OutfitId);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, catB.OutfitId);

        repo.Save(new AppState { Pets = [catA, catB] });
        var loaded = repo.Load();

        Assert.False(loaded.WasRecoveredFromCorruption);
        Assert.Equal(2, loaded.State.Pets.Count);
        var loadedA = Assert.Single(loaded.State.Pets, p => p.Id == catA.Id);
        var loadedB = Assert.Single(loaded.State.Pets, p => p.Id == catB.Id);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, loadedA.OutfitId);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, loadedB.OutfitId);
    }

    [Fact]
    public void AC1_ResetToDefaultRestoresDefaultWithoutAffectingSiblingPet()
    {
        var wardrobe = new WardrobeService();
        var catA = new PetEntity { Name = "Mochi", Species = PetSpecies.Cat, Stage = GrowthStage.Teen, IsAlive = true };
        var catB = new PetEntity { Name = "Miu", Species = PetSpecies.Cat, Stage = GrowthStage.Teen, IsAlive = true };

        Assert.True(wardrobe.EquipOutfit(catA, OutfitCatalog.AstronomerOutfitId).Succeeded);
        Assert.True(wardrobe.EquipOutfit(catB, OutfitCatalog.AstronomerOutfitId).Succeeded);

        var reset = wardrobe.ResetToDefault(catA);
        Assert.True(reset.Succeeded);
        Assert.Equal("OUTFIT_RESET", reset.Code);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, catA.OutfitId);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, catB.OutfitId);
    }

    [Fact]
    public void AC1_WardrobeBlockedForEggAndDeadPets()
    {
        var wardrobe = new WardrobeService();
        var egg = new PetEntity { Name = "Trứng", Species = PetSpecies.Cat, Stage = GrowthStage.Egg, IsAlive = true };
        var dead = new PetEntity { Name = "Cụ Mèo", Species = PetSpecies.Cat, Stage = GrowthStage.Senior, IsAlive = false };

        Assert.False(WardrobeService.CanOpenWardrobe(egg));
        Assert.False(WardrobeService.CanOpenWardrobe(dead));

        var eggRes = wardrobe.EquipOutfit(egg, OutfitCatalog.AstronomerOutfitId);
        Assert.False(eggRes.Succeeded);
        Assert.Equal("EGG_NO_WARDROBE", eggRes.Code);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, egg.OutfitId);

        var deadRes = wardrobe.EquipOutfit(dead, OutfitCatalog.AstronomerOutfitId);
        Assert.False(deadRes.Succeeded);
        Assert.Equal("PET_DEAD", deadRes.Code);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, dead.OutfitId);

        Assert.Null(OutfitSpritePathResolver.ResolveStatePath(
            OutfitCatalog.AstronomerOutfitId, PetSpecies.Cat, GrowthStage.Senior, isAlive: false, PetAnimationState.Idle, 0, 0));
        Assert.Null(OutfitSpritePathResolver.ResolveStatePath(
            OutfitCatalog.AstronomerOutfitId, PetSpecies.Cat, GrowthStage.Senior, isAlive: true, PetAnimationState.Dead, 0, 0));
    }

    [Fact]
    public void AC2_OutfitSpritePathResolverMapsDistinctCanonicalPosesForAllLivingStages()
    {
        foreach (var stage in OutfitCatalog.AllLivingStages)
        {
            var stageFolder = OutfitSpritePathResolver.GetOutfitStageFolder(stage);
            Assert.NotNull(stageFolder);
            var prefix = $"outfits/astronomer/{stageFolder}/cat/";

            Assert.Equal($"{prefix}idle.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Idle, 0, 0));
            Assert.Equal($"{prefix}walk_a.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Walk, 0, 0));
            Assert.Equal($"{prefix}walk_b.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Walk, 0, 1));
            Assert.Equal($"{prefix}walk_a.png",
                OutfitSpritePathResolver.ResolveWalkPath("astronomer", PetSpecies.Cat, stage, secondStep: false));
            Assert.Equal($"{prefix}walk_b.png",
                OutfitSpritePathResolver.ResolveWalkPath("astronomer", PetSpecies.Cat, stage, secondStep: true));
            Assert.Equal($"{prefix}happy.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Happy, 0, 0));
            // Distinct eat pose even for Baby and Adult stages
            Assert.Equal($"{prefix}eat.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Eat, 0, 0));
            Assert.Equal($"{prefix}sleep.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Sleep, 0, 0));
            Assert.Equal($"{prefix}hurt.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Hurt, 0, 0));
            Assert.Equal($"{prefix}hurt.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Sick, 0, 0));
            Assert.Equal($"{prefix}dragged.png",
                OutfitSpritePathResolver.ResolveStatePath("astronomer", PetSpecies.Cat, stage, true, PetAnimationState.Dragged, 0, 0));

            Assert.Equal($"{prefix}seated.png", OutfitSpritePathResolver.ResolveRidePosePath("astronomer", PetSpecies.Cat, stage, 1));
            Assert.Equal($"{prefix}sliding.png", OutfitSpritePathResolver.ResolveRidePosePath("astronomer", PetSpecies.Cat, stage, 2));
            Assert.Equal($"{prefix}landing.png", OutfitSpritePathResolver.ResolveRidePosePath("astronomer", PetSpecies.Cat, stage, 3));
            Assert.Equal($"{prefix}climb_a.png", OutfitSpritePathResolver.ResolveRidePosePath("astronomer", PetSpecies.Cat, stage, 4));
            Assert.Equal($"{prefix}climb_b.png", OutfitSpritePathResolver.ResolveRidePosePath("astronomer", PetSpecies.Cat, stage, 5));

            Assert.Null(OutfitSpritePathResolver.ResolveFlyingPath("astronomer", PetSpecies.Cat, stage, 0));
        }

        // Flying species resolve fly_up / fly_down on all stages except Egg and Newborn
        Assert.Null(OutfitSpritePathResolver.ResolveFlyingPath("astronomer", PetSpecies.Dragon, GrowthStage.Newborn, 0));
        Assert.Null(OutfitSpritePathResolver.ResolveFlyingPath("astronomer", PetSpecies.Dragon, GrowthStage.Egg, 0));
        foreach (var stage in new[] { GrowthStage.Baby, GrowthStage.Juvenile, GrowthStage.Teen, GrowthStage.Adult, GrowthStage.MiddleAged, GrowthStage.Senior })
        {
            var st = OutfitSpritePathResolver.GetOutfitStageFolder(stage);
            Assert.Equal($"outfits/astronomer/{st}/dragon/fly_up.png",
                OutfitSpritePathResolver.ResolveFlyingPath("astronomer", PetSpecies.Dragon, stage, 0));
            Assert.Equal($"outfits/astronomer/{st}/dragon/fly_down.png",
                OutfitSpritePathResolver.ResolveFlyingPath("astronomer", PetSpecies.Dragon, stage, 1));
        }
    }

    [Fact]
    public void AC2_EveryReleasedOutfitAssetExistsOnDiskAndIsValid256Png()
    {
        var spritesRoot = FindSpritesRoot();
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        var verifiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AssertValid256Png(string rel)
        {
            if (!verifiedFiles.Add(rel)) return;
            var fullPath = Path.Combine(spritesRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(fullPath), $"Missing outfit sprite: {rel}");

            var bytes = File.ReadAllBytes(fullPath);
            Assert.True(bytes.Length > 1000, $"Corrupt or empty outfit sprite: {rel}");
            Assert.Equal(pngMagic, bytes[..8]);

            // IHDR chunk starts at byte 16 (4-byte big-endian width, 4-byte big-endian height)
            int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            Assert.Equal(256, width);
            Assert.Equal(256, height);
        }

        // Every collection species has Default + at least 3 playable outfits, Pepe has Default + Heart Shorts,
        // Hazen has Default, AND the Default sprite must be a valid 256x256 PNG for all 17 species
        foreach (var species in Enum.GetValues<PetSpecies>())
        {
            var available = OutfitCatalog.GetAvailableFor(species, GrowthStage.Adult);
            int expectedMin = species == PetSpecies.Hazen ? 1 : species == PetSpecies.Pepe ? 2 : 4;
            Assert.True(available.Count >= expectedMin, $"Expected at least {expectedMin} outfits for {species}, found {available.Count}");

            var defaultSharedRel = OutfitSpritePathResolver.ResolveSharedIdlePath(OutfitCatalog.DefaultOutfitId, species);
            Assert.Equal($"outfits/default/shared/{LifecycleSpritePathResolver.GetSpeciesFolder(species)}/idle.png", defaultSharedRel);
            Assert.Equal(defaultSharedRel, OutfitSpritePathResolver.ResolveSharedIdlePath(null, species));
            AssertValid256Png(defaultSharedRel!);
        }

        foreach (var outfit in OutfitCatalog.All.Where(o => !o.IsDefault))
        {
            foreach (var species in outfit.SupportedSpecies)
            {
                var sharedRel = OutfitSpritePathResolver.ResolveSharedIdlePath(outfit.Id, species);
                Assert.NotNull(sharedRel);
                var sharedFull = Path.Combine(spritesRoot, sharedRel!.Replace('/', Path.DirectorySeparatorChar));
                bool hasShared = File.Exists(sharedFull);
                if (hasShared)
                {
                    AssertValid256Png(sharedRel);
                }

                foreach (var stage in outfit.SupportedStages)
                {
                    var required = OutfitSpritePathResolver.GetRequiredPosePaths(outfit.Id, species, stage);
                    Assert.NotEmpty(required);
                    bool hasStageSheet = File.Exists(Path.Combine(spritesRoot, required[0].Replace('/', Path.DirectorySeparatorChar)));

                    Assert.True(hasStageSheet || hasShared,
                        $"Outfit '{outfit.Id}' for {species}/{stage} has neither stage pose sheet nor shared sprite '{sharedRel}'.");

                    if (hasStageSheet)
                    {
                        foreach (var rel in required)
                        {
                            AssertValid256Png(rel);
                        }
                    }
                }
            }
        }

        // 16 Default polo sprites + 91 Cat Astronomer + 13 Cat Rain-Duck Newborn + 54 shared collection sprites
        // + 1 shared Pepe Heart-Shorts + 91 Pepe Heart-Shorts stage poses = 266 verified PNGs
        Assert.True(verifiedFiles.Count >= 266, $"Expected at least 266 verified outfit sprites, found {verifiedFiles.Count}");
    }

    [Fact]
    public void AC5_All15SpeciesCanEquipAndPersistCollectionOutfits()
    {
        var wardrobe = new WardrobeService();
        var repo = new JsonStateRepository(_statePath);

        var samples = new (PetSpecies Species, string OutfitId)[]
        {
            (PetSpecies.Cat, OutfitCatalog.AstronomerOutfitId),
            (PetSpecies.Dragon, OutfitCatalog.HoneyBeeOutfitId),
            (PetSpecies.Slime, OutfitCatalog.RainDuckOutfitId),
            (PetSpecies.Panda, OutfitCatalog.AoDaiTetOutfitId),
            (PetSpecies.RedPanda, OutfitCatalog.MidAutumnOutfitId),
            (PetSpecies.Capybara, OutfitCatalog.AoBaBaOutfitId),
            (PetSpecies.Dog, OutfitCatalog.LittleDetectiveOutfitId),
            (PetSpecies.Bunny, OutfitCatalog.SunflowerGardenerOutfitId),
            (PetSpecies.Fox, OutfitCatalog.LittlePostmanOutfitId),
            (PetSpecies.Frog, OutfitCatalog.LotusFairyOutfitId),
            (PetSpecies.Otter, OutfitCatalog.CoralDiverOutfitId),
            (PetSpecies.Axolotl, OutfitCatalog.PirateCaptainOutfitId),
            (PetSpecies.Bird, OutfitCatalog.CloudConductorOutfitId),
            (PetSpecies.Owl, OutfitCatalog.CloudPajamasOutfitId),
            (PetSpecies.Penguin, OutfitCatalog.AstronautOutfitId),
            (PetSpecies.Pepe, OutfitCatalog.PepeHeartShortsOutfitId)
        };

        var pets = new List<PetEntity>();
        foreach (var (species, outfitId) in samples)
        {
            var pet = new PetEntity
            {
                Name = species.ToString(),
                Species = species,
                Stage = GrowthStage.Adult,
                IsAlive = true
            };
            var res = wardrobe.EquipOutfit(pet, outfitId);
            Assert.True(res.Succeeded, $"Failed to equip {outfitId} on {species}: {res.Message}");
            Assert.Equal(outfitId, pet.OutfitId);
            pets.Add(pet);
        }

        repo.Save(new AppState { Pets = pets });
        var loaded = repo.Load();
        Assert.False(loaded.WasRecoveredFromCorruption);
        Assert.Equal(16, loaded.State.Pets.Count);
        foreach (var (species, outfitId) in samples)
        {
            var pet = Assert.Single(loaded.State.Pets, p => p.Species == species);
            Assert.Equal(outfitId, pet.OutfitId);
        }
    }

    [Fact]
    public void AC3_EquippingHasZeroStatSideEffectsAndThemePersistsAcrossEvolution()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 31, 8, 0, 0, TimeSpan.Zero));
        var care = new PetCareService(clock);
        var sim = new PetSimulationService();
        var wardrobe = new WardrobeService();

        var cat = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Newborn,
            Satiety = 64.5,
            Happiness = 71.25,
            Health = 92.0,
            Exp = 25,
            PositionX = 312.5,
            PositionY = 640.0,
            IsAlive = true,
            CreatedAtUtc = clock.UtcNow,
            LastUpdatedAtUtc = clock.UtcNow
        };

        var res = wardrobe.EquipOutfit(cat, OutfitCatalog.AstronomerOutfitId);
        Assert.True(res.Succeeded);
        Assert.Equal(64.5, cat.Satiety);
        Assert.Equal(71.25, cat.Happiness);
        Assert.Equal(92.0, cat.Health);
        Assert.Equal(25, cat.Exp);
        Assert.Equal(312.5, cat.PositionX);
        Assert.Equal(640.0, cat.PositionY);
        Assert.Equal(GrowthStage.Newborn, cat.Stage);

        // Evolve Newborn -> Baby -> Juvenile -> Teen -> Adult
        cat.Exp = PetCareService.BabyExpThreshold;
        care.Feed(cat, FoodType.FishTreat);
        Assert.Equal(GrowthStage.Baby, cat.Stage);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, cat.OutfitId);

        clock.Advance(TimeSpan.FromSeconds(10));
        cat.Exp = PetCareService.AdultExpThreshold;
        cat.Satiety = 50;
        care.Feed(cat, FoodType.FishTreat);
        Assert.Equal(GrowthStage.Adult, cat.Stage);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, cat.OutfitId);

        // Age Adult -> MiddleAged -> Senior via simulation
        var state = new AppState { Pets = [cat] };
        cat.TimeSinceAdulthood = PetSimulationService.MiddleAgeStartsAt;
        sim.SimulateAll(state, clock.UtcNow.AddMinutes(1), agePet: true);
        Assert.Equal(GrowthStage.MiddleAged, cat.Stage);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, cat.OutfitId);

        cat.TimeSinceAdulthood = PetSimulationService.SeniorAgeStartsAt;
        sim.SimulateAll(state, clock.UtcNow.AddMinutes(2), agePet: true);
        Assert.Equal(GrowthStage.Senior, cat.Stage);
        Assert.Equal(OutfitCatalog.AstronomerOutfitId, cat.OutfitId);
    }

    [Fact]
    public void AC4_LegacySaveWithoutOutfitIdLoadsDefaultAndUnknownIdFallsBackSafely()
    {
        File.WriteAllText(_statePath, """
        {
          "schemaVersion": 2,
          "pets": [
            {
              "id": "11111111-1111-1111-1111-111111111111",
              "name": "LegacyCat",
              "species": "cat",
              "stage": "adult",
              "isAlive": true
            },
            {
              "id": "22222222-2222-2222-2222-222222222222",
              "name": "BlankOutfit",
              "species": "cat",
              "stage": "teen",
              "outfitId": "   ",
              "isAlive": true
            },
            {
              "id": "33333333-3333-3333-3333-333333333333",
              "name": "RetiredOutfit",
              "species": "cat",
              "stage": "senior",
              "outfitId": "retired-winter-coat",
              "isAlive": true
            }
          ]
        }
        """);

        var repo = new JsonStateRepository(_statePath);
        var loaded = repo.Load();

        Assert.False(loaded.WasRecoveredFromCorruption);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, loaded.State.Pets[0].OutfitId);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, loaded.State.Pets[1].OutfitId);
        // Preserved on disk for future recovery, while runtime resolves safely to default
        Assert.Equal("retired-winter-coat", loaded.State.Pets[2].OutfitId);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, WardrobeService.ResolveEffectiveOutfitId(loaded.State.Pets[2]));
    }

    [Fact]
    public void AC4_MissingAssetsBlockEquipAndForceConsistentDefaultFallback()
    {
        var wardrobe = new WardrobeService();
        var cat = new PetEntity
        {
            Name = "Mochi",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Adult,
            OutfitId = OutfitCatalog.AstronomerOutfitId,
            IsAlive = true
        };

        // Simulate missing/corrupt asset check
        Assert.Equal(
            OutfitCatalog.DefaultOutfitId,
            WardrobeService.ResolveEffectiveOutfitId(cat, (_, _, _) => false));

        var otherCat = new PetEntity
        {
            Name = "Miu",
            Species = PetSpecies.Cat,
            Stage = GrowthStage.Adult,
            IsAlive = true
        };

        var failed = wardrobe.EquipOutfit(otherCat, OutfitCatalog.AstronomerOutfitId, (_, _, _) => false);
        Assert.False(failed.Succeeded);
        Assert.Equal("OUTFIT_ASSET_UNAVAILABLE", failed.Code);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, otherCat.OutfitId);

        // Unsupported species rejected cleanly
        var dog = new PetEntity { Name = "Bông", Species = PetSpecies.Dog, Stage = GrowthStage.Adult, IsAlive = true };
        var unsupported = wardrobe.EquipOutfit(dog, OutfitCatalog.AstronomerOutfitId);
        Assert.False(unsupported.Succeeded);
        Assert.Equal("OUTFIT_UNSUPPORTED", unsupported.Code);
        Assert.Equal(OutfitCatalog.DefaultOutfitId, dog.OutfitId);
    }
}
