namespace Laneforge.Agents.Claude.Installation;

internal sealed record ClaudeAuthStatus(bool LoggedIn, AgentLoginMethod Method, string? Account, DateTimeOffset? ExpiresAt, string? Plan)
{
    public bool UsesApiKey => Method == AgentLoginMethod.ApiKey;

    public AgentLogin ToLogin() => new(Method, Account, ExpiresAt);
}
