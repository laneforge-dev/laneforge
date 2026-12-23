using System.Text.Json;

namespace Laneforge.Agents.Claude.Launcher;

internal sealed record ClaudeSessionFile(string SessionId, string Cwd)
{
    public const string Variable = "LANEFORGE_SESSION_FILE";

    public static async Task<ClaudeSessionFile?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
            return JsonLine.TryRead(bytes, ClaudeToolsJsonContext.Default.ClaudeSessionFileJson, out var file)
                   && file.SessionId is { } sessionId && Guid.TryParse(sessionId, out _)
                   && file.Cwd is { } cwd
                ? new ClaudeSessionFile(sessionId, cwd)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
