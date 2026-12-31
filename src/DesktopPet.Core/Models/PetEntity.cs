namespace DesktopPet.Core.Models;

public sealed class PetEntity
{
    public Guid? FriendId { get; set; }
    public int Meetings { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public PetSpecies Species { get; set; }
    public GrowthStage Stage { get; set; } = GrowthStage.Egg;
    public string OutfitId { get; set; } = OutfitCatalog.DefaultOutfitId;
    public double Satiety { get; set; } = 80.0;
    public double Happiness { get; set; } = 80.0;
    public double Health { get; set; } = 100.0;
    public int Exp { get; set; }
    public double PassiveExpRemainder { get; set; }
    public bool IsSick { get; set; }
    public bool IsAlive { get; set; } = true;
    public bool IsInHouse { get; set; }
    public bool IsOnSleepBed { get; set; }
    public double ZeroSatietyMinutes { get; set; }
    public double PositionX { get; set; }
    public double PositionY { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset LastUpdatedAtUtc { get; set; }
    public TimeSpan TimeSinceAdulthood { get; set; }
    public bool DiedOfOldAge { get; set; }
    public DateTimeOffset? DiedAtUtc { get; set; }
    public DateTimeOffset? LastFedAtUtc { get; set; }
    public DateTimeOffset? LastPettedAtUtc { get; set; }
    public DateTimeOffset? LastBallRewardAtUtc { get; set; }
    public DateTimeOffset? LastBathRewardAtUtc { get; set; }
    public DateTimeOffset? LastLaserRewardAtUtc { get; set; }
    public DateTimeOffset? LastStackRewardAtUtc { get; set; }
}
