namespace Laneforge.Agents.Codex.AppServer;

internal static class CodexRpcErrors
{
    public const int InvalidRequest = -32600;
    public const int MethodNotFound = -32601;

    public static bool IsNoActiveTurn(CodexRpcException exception) => exception.Code == InvalidRequest;

    public static bool IsActiveWriter(CodexRpcException exception) =>
        exception.Message.Contains("active writer", StringComparison.OrdinalIgnoreCase);

    public static bool IsNoRolloutFound(CodexRpcException exception) =>
        exception.Message.Contains("no rollout found", StringComparison.OrdinalIgnoreCase);

    public static bool IsTurnActive(CodexRpcException exception) =>
        exception.Message.Contains("turn already", StringComparison.OrdinalIgnoreCase);
}
