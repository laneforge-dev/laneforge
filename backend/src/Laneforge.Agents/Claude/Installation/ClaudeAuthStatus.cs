namespace Laneforge.Agents.Claude.Installation;

internal sealed record ClaudeAuthStatus(bool LoggedIn, AgentLoginMethod Method, string? Account, DateTimeOffset? ExpiresAt)
{
    public bool UsesApiKey => Method == AgentLoginMethod.ApiKey;

    public AgentLogin ToLogin() => new(Method, Account, ExpiresAt);
}
