using System.Runtime.CompilerServices;
using Laneforge.Agents.Claude.Attachments;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Common.Attachments;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Claude.Sessions;

internal sealed class ClaudeSession(AgentProcess process, ClaudeSessionState state, IBufferPool pool, ClaudeOptions options) : IAgentSession
{
    public string? ExternalSessionId => state.ExternalSessionId;

    public async IAsyncEnumerable<AgentEvent> Events([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var batch = new List<AgentEvent>(8);
        await foreach (var line in process.ReadLinesAsync(cancellationToken))
        {
            using (line)
            {
                ClaudeEventParser.Parse(line.WrittenSpan, state, batch);
            }

            for (var index = 0; index < batch.Count; index++)
            {
                yield return batch[index];
            }

            batch.Clear();
        }

        var exit = await process.WaitForExitAsync(cancellationToken);
        state.Permissions.Clear(batch, PendingInputStatus.SessionEnded);
        SessionEnd.From(exit, state.StopRequested, state.ExternalSessionId, ClaudeAgent.Definition, batch);
        for (var index = 0; index < batch.Count; index++)
        {
            yield return batch[index];
        }
    }

    public async Task<SentPrompt> SendAsync(AgentPrompt prompt, CancellationToken cancellationToken)
    {
        var plan = ClaudeAttachmentPlanner.Plan(prompt.Attachments, pool);
        using var message = await ClaudeMessages.UserMessageAsync(pool, prompt.Text, plan, cancellationToken);
        await process.WriteLineAsync(message.Written, ClaudeAgent.Id, cancellationToken);
        return SentPrompts.From(plan);
    }

    public async Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        var pending = state.Permissions.Take(requestId);
        using var message = ClaudeMessages.PermissionResponse(pool, requestId, pending, answer);
        await process.WriteLineAsync(message.Written, ClaudeAgent.Id, cancellationToken);
    }

    public async Task InterruptAsync(CancellationToken cancellationToken)
    {
        state.InterruptRequested = true;
        using var message = ClaudeMessages.InterruptRequest(pool, Guid.NewGuid());
        await process.TryWriteLineAsync(message.Written, cancellationToken);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        state.StopRequested = true;
        await InterruptAsync(cancellationToken);
        await process.StopAsync(options.StopTimeout, cancellationToken);
    }

    public ValueTask DisposeAsync() => process.DisposeAsync();
}
