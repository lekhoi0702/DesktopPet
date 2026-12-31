using DesktopPet.Core.Models;

namespace DesktopPet.Core.Abstractions;

public sealed record LoadResult(
    AppState State,
    bool WasRecoveredFromCorruption = false,
    string? BackupFilePath = null);

public interface IStateRepository
{
    LoadResult Load();
    void Save(AppState state);
}
