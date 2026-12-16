using Laneforge.Agents.Texts;

namespace Laneforge.Agents.Common.UsageLimits;

internal static class UsageLimitTexts
{
    private const string Agent = "agent";
    private const string Account = "account";

    public static DisplayText StartFailed(string agent) =>
        Of(AgentsTextCodes.UsageLimitsStartFailed, agent, $"{agent} could not be started.");

    public static DisplayText TimedOut(string agent) =>
        Of(AgentsTextCodes.UsageLimitsTimedOut, agent, $"{agent} did not answer the usage request in time.");

    public static DisplayText NoAnswer(string agent) =>
        Of(AgentsTextCodes.UsageLimitsNoAnswer, agent, $"{agent} did not answer the usage request.");

    public static DisplayText RateLimited(string agent) =>
        Of(AgentsTextCodes.UsageLimitsRateLimited, agent, $"{agent} is rate limiting usage requests. Laneforge retries later.");

    public static DisplayText ReadFailed(string agent) =>
        Of(AgentsTextCodes.UsageLimitsReadFailed, agent, $"{agent} could not read usage limits.");

    public static DisplayText Unsupported(string agent) =>
        Of(AgentsTextCodes.UsageLimitsUnsupported, agent, $"{agent} did not report usage limits for this account.");

    public static DisplayText Unreadable(string agent) =>
        Of(AgentsTextCodes.UsageLimitsUnreadable, agent, $"{agent} returned usage limits Laneforge cannot read.");

    public static DisplayText Stopped(string agent) =>
        Of(AgentsTextCodes.UsageLimitsStopped, agent, $"{agent} reported model usage while reading limits. Laneforge stopped reading its limits until Laneforge restarts.");

    public static DisplayText SignedOut(string agent) =>
        Of(AgentsTextCodes.UsageLimitsSignedOut, agent, $"Sign in to {agent} to see usage limits.");

    public static DisplayText ApiKey(string agent, string account) =>
        new(
            AgentsTextCodes.UsageLimitsApiKey,
            $"{agent} uses an API key. Usage limits are only available when you sign in with your {account} account.",
            new ErrorValues { { Agent, agent }, { Account, account } });

    private static DisplayText Of(string code, string agent, string text) => new(code, text, new ErrorValues { { Agent, agent } });
}
