using System.Text.Json;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed record ProblemResponse(int Status, string? ErrorCode, IReadOnlyList<string> ErrorFields, string? Detail = null)
{
    public static async Task<ProblemResponse> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        return new ProblemResponse(
            root.GetProperty("status").GetInt32(),
            root.TryGetProperty("errorCode", out var errorCode) ? errorCode.GetString() : null,
            root.TryGetProperty("errors", out var errors)
                ? [.. errors.EnumerateObject().Select(property => property.Name)]
                : [],
            root.TryGetProperty("detail", out var detail) ? detail.GetString() : null);
    }
}
