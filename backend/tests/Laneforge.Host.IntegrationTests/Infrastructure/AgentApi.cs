using Laneforge.Contracts.Features.Agents.Endpoints.ChangeAgentMode;
using Laneforge.Contracts.Features.Agents.Endpoints.ContinueAgent;
using Laneforge.Contracts.Features.Agents.Endpoints.SendAgentMessage;
using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class AgentApi
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    public static string Route(string template, Guid agentId) => template.Replace("{agentId}", agentId.ToString());

    public static Task<HttpResponseMessage> PostStartAsync(
        HttpClient client,
        StartAgentRequest request,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            ApiRoutes.Agents.Collection,
            request,
            LaneforgeJsonContext.Default.StartAgentRequest,
            cancellationToken);

    public static async Task<AgentSessionContract> StartAsync(
        HttpClient client,
        Guid repositoryId,
        string laneName,
        string prompt,
        CancellationToken cancellationToken,
        AgentVendorContract vendor = AgentVendorContract.ClaudeCode)
    {
        using var response = await PostStartAsync(
            client,
            new StartAgentRequest(vendor, repositoryId, laneName, prompt),
            cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, cancellationToken))!;
    }

    public static Task<HttpResponseMessage> PostMessageAsync(
        HttpClient client,
        Guid agentId,
        string prompt,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            Route(ApiRoutes.Agents.Messages, agentId),
            new SendAgentMessageRequest(prompt),
            LaneforgeJsonContext.Default.SendAgentMessageRequest,
            cancellationToken);

    public static Task<HttpResponseMessage> PostContinueAsync(
        HttpClient client,
        Guid agentId,
        bool terminalClosed,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            Route(ApiRoutes.Agents.Continue, agentId),
            new ContinueAgentRequest(terminalClosed),
            LaneforgeJsonContext.Default.ContinueAgentRequest,
            cancellationToken);

    public static async Task<AgentSessionContract> InterruptAsync(HttpClient client, Guid agentId, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsync(Route(ApiRoutes.Agents.Interrupt, agentId), null, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, cancellationToken))!;
    }

    public static async Task<AgentSessionContract> ClearAsync(HttpClient client, Guid agentId, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsync(Route(ApiRoutes.Agents.Clear, agentId), null, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, cancellationToken))!;
    }

    public static Task<HttpResponseMessage> PostModeAsync(
        HttpClient client,
        Guid agentId,
        string mode,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            Route(ApiRoutes.Agents.Mode, agentId),
            new ChangeAgentModeRequest(mode),
            LaneforgeJsonContext.Default.ChangeAgentModeRequest,
            cancellationToken);

    public static async Task<AgentSessionContract> StopAsync(HttpClient client, Guid agentId, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsync(Route(ApiRoutes.Agents.Stop, agentId), null, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, cancellationToken))!;
    }

    public static async Task<IReadOnlyList<AgentEventContract>> GetEventsAsync(
        HttpClient client,
        Guid agentId,
        CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(
            Route(ApiRoutes.Agents.Events, agentId),
            LaneforgeJsonContext.Default.IReadOnlyListAgentEventContract,
            cancellationToken))!;

    public static Task<IReadOnlyList<AgentEventContract>> WaitForEventsAsync(
        HttpClient client,
        Guid agentId,
        Func<IReadOnlyList<AgentEventContract>, bool> predicate,
        CancellationToken cancellationToken) =>
        Eventually.WaitForAsync(
            () => GetEventsAsync(client, agentId, cancellationToken),
            predicate,
            events => $"Events did not match in time: {string.Join(", ", events.Select(agentEvent => $"{agentEvent.Kind}:{agentEvent.Status}:{agentEvent.Text}"))}",
            WaitTimeout,
            TimeSpan.FromMilliseconds(50),
            cancellationToken);

    public static async Task<IReadOnlyList<AgentSessionContract>> ListSessionsAsync(HttpClient client, CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(
            ApiRoutes.Agents.Collection,
            LaneforgeJsonContext.Default.IReadOnlyListAgentSessionContract,
            cancellationToken))!;

    public static async Task<AgentSessionContract> WaitForSessionAsync(
        HttpClient client,
        Func<AgentSessionContract, bool> predicate,
        CancellationToken cancellationToken)
    {
        var sessions = await Eventually.WaitForAsync(
            () => ListSessionsAsync(client, cancellationToken),
            list => list.Any(predicate),
            _ => "The observed session did not appear in time.",
            WaitTimeout,
            TimeSpan.FromMilliseconds(100),
            cancellationToken);
        return sessions.First(predicate);
    }

    public static async Task<AgentSessionContract> GetSessionAsync(HttpClient client, Guid agentId, CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(Route(ApiRoutes.Agents.ById, agentId), LaneforgeJsonContext.Default.AgentSessionContract, cancellationToken))!;

    public static Task<HttpResponseMessage> PostReadAsync(HttpClient client, Guid agentId, CancellationToken cancellationToken) =>
        client.PostAsync(Route(ApiRoutes.Agents.Read, agentId), null, cancellationToken);

    public static async Task<AgentSessionContract> MarkReadAsync(HttpClient client, Guid agentId, CancellationToken cancellationToken)
    {
        using var response = await PostReadAsync(client, agentId, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, cancellationToken))!;
    }

    public static Task<AgentSessionContract> WaitForResponseStateAsync(
        HttpClient client,
        Guid agentId,
        Func<AgentSessionContract, bool> predicate,
        CancellationToken cancellationToken) =>
        Eventually.WaitForAsync(
            () => GetSessionAsync(client, agentId, cancellationToken),
            predicate,
            session => $"Response state did not match in time: last {session.LastResponseSequence}, reviewed {session.ReviewedSequence}",
            WaitTimeout,
            TimeSpan.FromMilliseconds(50),
            cancellationToken);

    public static bool IsUnread(AgentSessionContract session) =>
        session.LastResponseSequence is { } last && last > (session.ReviewedSequence ?? 0);

    public static int IdleCount(IReadOnlyList<AgentEventContract> events) =>
        events.Count(agentEvent => agentEvent.Status == AgentSessionStatusContract.Idle);
}
