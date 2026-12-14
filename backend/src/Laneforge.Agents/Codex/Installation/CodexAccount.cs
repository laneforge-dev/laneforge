using System.Text.Json;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Requests;

namespace Laneforge.Agents.Codex.Installation;

[SingletonService]
internal sealed class CodexAccount(CodexConnector connector)
{
    public async Task<CodexLoginState> ReadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            await using var client = await connector.StdioAsync(new CodexConnectRequest(settings, null, CodexTransportPreference.StdioOnly), cancellationToken);
            using var response = await client.RequestAsync(CodexMethods.AccountRead, new AccountReadParams(false), CodexJsonContext.Default.AccountReadParams, cancellationToken);
            var state = Read(response);
            await client.CloseAsync(cancellationToken);
            return state;
        }
        catch (Exception exception) when (exception is CodexRpcException or AgentStartFailedException or IOException)
        {
            return CodexLoginState.Unknown;
        }
    }

    public static CodexLoginState Read(CodexResponse response)
    {
        if (response.Read(CodexJsonContext.Default.AccountReadResult) is not { } result)
        {
            return CodexLoginState.Unknown;
        }

        if (result.Account.ValueKind == JsonValueKind.Object)
        {
            return CodexLoginState.SignedIn;
        }

        return result.RequiresOpenaiAuth switch
        {
            true => CodexLoginState.SignedOut,
            false => CodexLoginState.SignedIn,
            null => CodexLoginState.Unknown
        };
    }
}
