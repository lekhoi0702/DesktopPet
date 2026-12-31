namespace DesktopPet.Core.Models;

public sealed class MemorialRecord
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public PetSpecies Species { get; set; }
    public GrowthStage HighestStage { get; set; }
    public int TotalExp { get; set; }
    public DateTimeOffset AdoptedAtUtc { get; set; }
    public DateTimeOffset DiedAtUtc { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}
