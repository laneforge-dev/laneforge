namespace Laneforge.Common.Files;

public sealed record AtomicFileOptions(UnixFileMode? UnixMode)
{
    public static AtomicFileOptions Default { get; } = new((UnixFileMode?)null);
    public static AtomicFileOptions OwnerOnly { get; } = new(UnixFileMode.UserRead | UnixFileMode.UserWrite);
}
