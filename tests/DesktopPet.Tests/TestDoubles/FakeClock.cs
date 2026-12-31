using DesktopPet.Core.Abstractions;

namespace DesktopPet.Tests.TestDoubles;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; private set; }

    public FakeClock(DateTimeOffset initialUtc)
    {
        UtcNow = initialUtc;
    }

    public void Advance(TimeSpan delta)
    {
        UtcNow = UtcNow.Add(delta);
    }

    public void Set(DateTimeOffset newUtc)
    {
        UtcNow = newUtc;
    }
}
