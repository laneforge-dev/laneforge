using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Agents.Common.Transcripts;

namespace Laneforge.Agents.Codex.Transcripts;

[SingletonService]
internal sealed class CodexTranscripts(CodexLocations locations, CodexConnector connector) : IAgentTranscripts
{
    public Task<AgentTranscriptFiles> FindAsync(string? externalSessionId, IReadOnlyList<string> knownTranscripts, AgentSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TranscriptPaths.IsSafeId(externalSessionId))
        {
            return Task.FromResult(new AgentTranscriptFiles(TranscriptPaths.Existing(knownTranscripts), []));
        }

        var pattern = $"rollout-*-{externalSessionId}.jsonl";
        var rollouts = new List<string>(knownTranscripts);
        rollouts.AddRange(TranscriptPaths.FilesIn(locations.Sessions(settings), pattern, SearchOption.AllDirectories));
        rollouts.AddRange(TranscriptPaths.FilesIn(locations.ArchivedSessions(settings), pattern, SearchOption.AllDirectories));
        var leftovers = TranscriptPaths.FilesIn(locations.ShellSnapshots(settings), $"{externalSessionId}*");
        return Task.FromResult(new AgentTranscriptFiles(TranscriptPaths.Existing(rollouts), TranscriptPaths.Existing(leftovers)));
    }

    public async Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, AgentSettings settings, CancellationToken cancellationToken)
    {
        if (TranscriptPaths.IsSafeId(externalSessionId) && files.Transcripts.Count > 0)
        {
            await DeleteThreadAsync(externalSessionId!, settings, cancellationToken);
        }

        TranscriptPaths.Delete(CodexAgent.Id, externalSessionId, files.Transcripts);
        if (includeLeftovers)
        {
            TranscriptPaths.Delete(CodexAgent.Id, externalSessionId, files.Leftovers);
        }
    }

    private async Task DeleteThreadAsync(string threadId, AgentSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            await using var client = await connector.ConnectAsync(new CodexConnectRequest(settings, null, CodexTransportPreference.DaemonOrStdio), cancellationToken);
            using (await client.RequestAsync(CodexMethods.ThreadDelete, new ThreadDeleteParams(threadId), CodexJsonContext.Default.ThreadDeleteParams, cancellationToken))
            {
            }

            await client.CloseAsync(cancellationToken);
        }
        catch (CodexRpcException exception) when (exception.IsActiveWriter)
        {
            throw new AgentTranscriptDeleteException(CodexAgent.Id, threadId, TranscriptDeleteProblem.SessionOpen, $"Codex still has the thread {threadId} open. Close it in Codex and try again.");
        }
        catch (Exception exception) when (exception is CodexRpcException or AgentUnavailableException or AgentStartFailedException or IOException)
        {
        }
    }
}
