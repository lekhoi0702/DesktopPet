namespace DesktopPet.Core.Abstractions;

public interface IAutoStartService
{
    bool IsEnabled();
    void SetEnabled(bool enabled);
}
