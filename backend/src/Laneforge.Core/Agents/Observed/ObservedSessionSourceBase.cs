using System.Text.Json.Serialization.Metadata;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Observed.Models;

namespace Laneforge.Core.Agents.Observed;

internal abstract class ObservedSessionSourceBase<TLine, TState> : IObservedSessionSource
    where TLine : class
    where TState : new()
{
    public abstract AgentVendor Vendor { get; }

    protected abstract string RootPath { get; }

    protected abstract JsonTypeInfo<TLine> LineTypeInfo { get; }

    public IReadOnlyList<string> FindLogFiles(DateTimeOffset modifiedAfter)
    {
        var root = RootPath;
        if (!Directory.Exists(root))
        {
            return [];
        }

        return
        [
            .. EnumerateCandidateFiles(root)
                .Where(file => File.GetLastWriteTimeUtc(file) > modifiedAfter.UtcDateTime)
                .Order(StringComparer.Ordinal)
        ];
    }

    public ObservedLogChunk Parse(IReadOnlyList<string> lines)
    {
        var state = new TState();
        foreach (var line in lines)
        {
            if (JsonLine.TryRead(line, LineTypeInfo) is { } parsed)
            {
                Apply(state, parsed);
            }
        }

        return Build(state);
    }

    protected abstract IEnumerable<string> EnumerateCandidateFiles(string root);

    protected abstract void Apply(TState state, TLine line);

    protected abstract ObservedLogChunk Build(TState state);
}
