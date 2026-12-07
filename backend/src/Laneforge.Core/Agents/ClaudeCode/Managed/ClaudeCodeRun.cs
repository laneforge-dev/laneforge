using System.Diagnostics;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed class ClaudeCodeRun : AgentProcessRun
{
    private readonly ClaudeCodeEventParser _parser = new();

    public ClaudeCodeRun(Process process, TimeSpan stopTimeout, string? resumeSessionId)
        : base(process, stopTimeout)
    {
        ExternalSessionIdFallback = resumeSessionId;
        StartPump();
    }

    public override string? ExternalSessionId => _parser.ExternalSessionId ?? ExternalSessionIdFallback;

    protected override string ExitedWithCodePrefix => "The agent exited with code";

    protected override string NotRunningMessage => "The agent process is not running.";

    private string? ExternalSessionIdFallback { get; }

    public override async Task SendAsync(AgentPrompt prompt, CancellationToken cancellationToken)
    {
        var attachments = await ClaudeAttachmentBlocks.ReadAsync(prompt.NativeAttachments, cancellationToken);
        await WriteLineAsync(ClaudeCodeMessages.UserMessage(prompt.AgentText, attachments), cancellationToken);
    }

    public override async Task InterruptAsync(CancellationToken cancellationToken)
    {
        await TryWriteLineAsync(
            () =>
            {
                _parser.InterruptRequested = true;
                return ClaudeCodeMessages.InterruptRequest($"laneforge-interrupt-{Guid.NewGuid():N}");
            },
            cancellationToken);
    }

    public override Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        var pending = _parser.TakePending(requestId)
            ?? throw new InvalidOperationException("The agent already closed this input request.");
        return WriteLineAsync(
            ClaudeCodeMessages.PermissionResponse(requestId, ClaudePermissionResponses.Create(pending, answer)),
            cancellationToken);
    }

    protected override async Task InterruptOnStopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await InterruptAsync(cancellationToken);
        }
        catch (IOException)
        {
        }
    }

    protected override Task HandleLineAsync(string line)
    {
        return EmitAllAsync(_parser.Parse(line));
    }

    private async Task EmitAllAsync(IEnumerable<AgentEvent> events)
    {
        foreach (var agentEvent in events)
        {
            await EmitAsync(agentEvent);
        }
    }
}
