using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Claude.Transcripts;

[SingletonService]
internal sealed class ClaudeRestoredCosts(ClaudeLocations locations, ObservedLogFiles files)
{
    public async Task<double?> FindAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            return ClaudeObservedFiles.Find(locations.Projects(settings), externalSessionId) is { } source
                ? await ReadAsync(source.Key, cancellationToken)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    private async Task<double?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        var state = new ClaudeObservedState();
        var events = new List<AgentEvent>();
        var position = ObservedPosition.Start;
        ObservedRead read;
        do
        {
            read = await files.ReadAsync(path, position, new ClaudeCostStateLineParser(), state, events, cancellationToken);
            if (read.Next == position)
            {
                break;
            }

            position = read.Next;
        }
        while (read.HasMore);

        return state.TotalCost;
    }
}
