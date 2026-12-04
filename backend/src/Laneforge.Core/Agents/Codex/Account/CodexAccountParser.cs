using System.Text.Json;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexAccountParser
{
    public static CodexLoginStatus Parse(JsonRpcMessage? response)
    {
        if (response is null
            || response.Error is not null
            || JsonLine.TryRead(response.Result, CodexJsonContext.Default.AccountReadResult) is not { } result)
        {
            return CodexLoginStatus.Unknown;
        }

        if (result.Account.ValueKind == JsonValueKind.Object)
        {
            return CodexLoginStatus.LoggedIn;
        }

        return result.RequiresOpenaiAuth switch
        {
            true => CodexLoginStatus.NotLoggedIn,
            false => CodexLoginStatus.LoggedIn,
            null => CodexLoginStatus.Unknown
        };
    }
}
