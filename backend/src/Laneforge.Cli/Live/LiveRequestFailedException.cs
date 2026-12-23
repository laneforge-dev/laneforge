namespace Laneforge.Cli.Live;

internal sealed class LiveRequestFailedException(
    LaneforgeErrorKind kind,
    string title,
    string errorCode,
    string message,
    IReadOnlyDictionary<string, string>? values = null)
    : CliException(kind, title, errorCode, message)
{
    private const string DefaultTitle = "Request failed";

    public override IReadOnlyDictionary<string, string> Values { get; } = values ?? ErrorValues.Empty;

    public static LiveRequestFailedException TimedOut() =>
        new(LaneforgeErrorKind.Unavailable, DefaultTitle, CliErrorCodes.AppRequestFailed, "Laneforge did not answer in time. Try again.");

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
                Text(document.RootElement, "detail") ?? message,
                TextMap(document.RootElement, "values"));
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

    private static ErrorValues TextMap(JsonElement problem, string name)
    {
        var values = new ErrorValues();
        if (problem.ValueKind == JsonValueKind.Object
            && problem.TryGetProperty(name, out var map)
            && map.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in map.EnumerateObject())
            {
                values[property.Name] = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString()! : property.Value.GetRawText();
            }
        }

        return values;
    }
}
