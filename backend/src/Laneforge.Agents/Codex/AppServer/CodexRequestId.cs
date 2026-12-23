using System.Text;

namespace Laneforge.Agents.Codex.AppServer;

internal readonly record struct CodexRequestId(string Raw)
{
    public static CodexRequestId From(ReadOnlySpan<byte> rawJson) => new(Encoding.UTF8.GetString(rawJson));
}
