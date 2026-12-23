namespace Laneforge.Common.Executables;

public readonly record struct ExecutableLookup(string? Path, ExecutableSource Source)
{
    public bool Found => Path is not null;
}
