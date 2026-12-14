using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Daemon;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Agents.Codex.Hooks;

[SingletonService]
internal sealed class CodexHookTrust(CodexConnector connector, ILaneforgeDirectories directories)
{
    public Task TrustAsync(AgentSettings settings, CancellationToken cancellationToken) => ChangeAsync(settings, true, cancellationToken);

    public Task UntrustAsync(AgentSettings settings, CancellationToken cancellationToken) => ChangeAsync(settings, false, cancellationToken);

    public async Task<IReadOnlyList<CodexPluginHook>> ListAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        await using var client = await ConnectAsync(settings, cancellationToken);
        var hooks = await ReadAsync(client, cancellationToken);
        await client.CloseAsync(cancellationToken);
        return hooks;
    }

    private async Task ChangeAsync(AgentSettings settings, bool trust, CancellationToken cancellationToken)
    {
        await using var client = await ConnectAsync(settings, cancellationToken);
        var hooks = await ReadAsync(client, cancellationToken);
        var edits = trust ? CodexPluginHooks.TrustEdits(hooks) : CodexPluginHooks.UntrustEdits(hooks);
        if (edits.Count > 0)
        {
            using var written = await client.RequestAsync(
                CodexMethods.ConfigBatchWrite, new ConfigBatchWriteParams(edits, true), CodexJsonContext.Default.ConfigBatchWriteParams, cancellationToken);
        }

        await client.CloseAsync(cancellationToken);
    }

    private Task<CodexAppServerClient> ConnectAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        connector.ConnectAsync(new CodexConnectRequest(settings, directories.UserHome, CodexTransportPreference.DaemonOrStdio), cancellationToken);

    private async Task<IReadOnlyList<CodexPluginHook>> ReadAsync(CodexAppServerClient client, CancellationToken cancellationToken)
    {
        using var listed = await client.RequestAsync(
            CodexMethods.HooksList, new HooksListParams([directories.UserHome]), CodexJsonContext.Default.HooksListParams, cancellationToken);
        return CodexPluginHooks.ReadLaneforgeHooks(listed.Read(CodexJsonContext.Default.HooksListResult));
    }
}
