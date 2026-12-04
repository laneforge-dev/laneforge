using Laneforge.Contracts.Features.PendingInputs.Endpoints.AnswerPendingInput;
using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class PendingInputApi
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    public static string Route(string template, Guid pendingInputId) =>
        template.Replace("{pendingInputId}", pendingInputId.ToString());

    public static async Task<IReadOnlyList<PendingInputContract>> ListAsync(HttpClient client, CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(
            ApiRoutes.PendingInputs.Collection,
            LaneforgeJsonContext.Default.IReadOnlyListPendingInputContract,
            cancellationToken))!;

    public static async Task<PendingInputContract> WaitForAsync(
        HttpClient client,
        Guid sessionId,
        PendingInputKindContract kind,
        CancellationToken cancellationToken)
    {
        var inputs = await Eventually.WaitForAsync(
            () => ListAsync(client, cancellationToken),
            list => list.Any(input => input.SessionId == sessionId && input.Kind == kind),
            list => $"No {kind} request appeared in time: {string.Join(", ", list.Select(input => $"{input.Kind}:{input.Title}"))}",
            WaitTimeout,
            TimeSpan.FromMilliseconds(50),
            cancellationToken);
        return inputs.First(input => input.SessionId == sessionId && input.Kind == kind);
    }

    public static Task<HttpResponseMessage> PostAnswerAsync(
        HttpClient client,
        Guid pendingInputId,
        AnswerPendingInputRequest request,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            Route(ApiRoutes.PendingInputs.Answer, pendingInputId),
            request,
            LaneforgeJsonContext.Default.AnswerPendingInputRequest,
            cancellationToken);

    public static async Task<PendingInputContract> AnswerAsync(
        HttpClient client,
        Guid pendingInputId,
        AnswerPendingInputRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await PostAnswerAsync(client, pendingInputId, request, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.PendingInputContract, cancellationToken))!;
    }

    public static Task<HttpResponseMessage> PostDismissAsync(HttpClient client, Guid pendingInputId, CancellationToken cancellationToken) =>
        client.PostAsync(Route(ApiRoutes.PendingInputs.Dismiss, pendingInputId), null, cancellationToken);
}
