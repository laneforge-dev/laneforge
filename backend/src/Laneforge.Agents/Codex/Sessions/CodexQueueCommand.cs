using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Messages;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Codex.Sessions;

[SingletonService]
internal sealed class CodexQueueCommand(AgentExecutables executables, AgentCli cli, IOptions<CodexOptions> options)
{
    public async Task RunAsync(string threadId, QueuedMessage message, AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await executables.ResolveAsync(CodexAgent.Definition, CodexInstallLocations.Query(settings), cancellationToken);
        var text = AttachmentPromptText.Compose(message.Text, message.Attachments);
        var result = await cli.RunAsync(
            new AgentProcessStart(executable, ["queue", "--thread", threadId, "--message", text], null, CodexPaths.Environment(settings)),
            options.Value.RequestTimeout,
            cancellationToken);
        if (!result.Succeeded)
        {
            throw new AgentSendFailedException(CodexAgent.Id, $"Codex did not queue the message. {result.Error}".Trim(), null);
        }
    }
}
