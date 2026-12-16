using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Messages;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Codex.Sessions;

[SingletonService]
internal sealed class CodexQueueCommand(CodexLocations locations, AgentExecutables executables, AgentCli cli, IOptions<CodexOptions> options)
{
    public async Task RunAsync(string threadId, QueuedMessage message, AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await executables.ResolveAsync(CodexAgent.Definition, locations.InstallQuery(settings), cancellationToken);
        var text = AttachmentPromptText.Compose(message.Text, message.Attachments);
        var result = await cli.RunAsync(
            new AgentProcessStart(executable, ["queue", "--thread", threadId, "--message", text], null, locations.Environment(settings)),
            options.Value.RequestTimeout,
            cancellationToken);
        if (!result.Succeeded)
        {
            throw new AgentSendFailedException(CodexAgent.Id, $"Codex did not queue the message. {result.Error}".Trim(), new AgentFailure(AgentFailureReason.CommandFailed, result.Error));
        }
    }
}
