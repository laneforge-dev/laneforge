namespace Laneforge.Cli.Live;

internal sealed class LiveRequestFailedException(LaneforgeErrorKind kind, string title, string errorCode, string message)
    : CliException(kind, title, errorCode, message)
{
    private const string DefaultTitle = "Request failed";

    public static LiveRequestFailedException TimedOut() =>
        new(LaneforgeErrorKind.Unavailable, DefaultTitle, CliErrorCodes.AppRequestFailed, "Laneforge did not answer in time.");

    public static LiveRequestFailedException From(int status, LaneforgeErrorKind kind, ReadOnlyMemory<byte> problem)
    {
        var message = $"Laneforge answered with status {status}.";
        try
        {
            using var document = JsonDocument.Parse(problem);
            return new LiveRequestFailedException(
                kind,
                Text(document.RootElement, "title") ?? DefaultTitle,
                Text(document.RootElement, "errorCode") ?? CliErrorCodes.AppRequestFailed,
                Text(document.RootElement, "detail") ?? message);
        }
        catch (JsonException)
        {
            return new LiveRequestFailedException(kind, DefaultTitle, CliErrorCodes.AppRequestFailed, message);
        }
    }

    private static string? Text(JsonElement problem, string name) =>
        problem.ValueKind == JsonValueKind.Object
        && problem.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
