using System.Collections.Frozen;

namespace Laneforge.Common.Processes;

public sealed record ProcessRequest(string Executable, IReadOnlyList<string> Arguments)
{
    public string? WorkingDirectory { get; init; }
    public IReadOnlyDictionary<string, string?> Environment { get; init; } = FrozenDictionary<string, string?>.Empty;
    public IReadOnlyList<string> RemoveEnvironmentPrefixes { get; init; } = [];
    public TimeSpan? Timeout { get; init; }
    public ReadOnlyMemory<byte> Input { get; init; }
    public int? MaxLineBytes { get; init; }
    public bool RawOutput { get; init; }
    public long? MaxOutputBytes { get; init; }
    public ProcessLaunch Launch { get; init; } = ProcessLaunch.Attached;
    public bool EndsWithHost { get; init; }
}
