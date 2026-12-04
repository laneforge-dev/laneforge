namespace Laneforge.Cli.Features.Claude;

internal sealed record ClaudeSession(string SessionId, string Cwd)
{
    public static async Task<ClaudeSession?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path, cancellationToken));
            return document.RootElement is { ValueKind: JsonValueKind.Object } root
                   && root.TryGetProperty("session_id", out var id) && id.ValueKind == JsonValueKind.String
                   && Guid.TryParse(id.GetString(), out _)
                   && root.TryGetProperty("cwd", out var cwd) && cwd.ValueKind == JsonValueKind.String
                ? new ClaudeSession(id.GetString()!, cwd.GetString()!)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
