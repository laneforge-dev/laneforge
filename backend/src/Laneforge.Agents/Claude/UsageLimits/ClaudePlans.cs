using Laneforge.Agents.Claude.Protocol.Auth;

namespace Laneforge.Agents.Claude.UsageLimits;

internal static class ClaudePlans
{
    public const string Max5x = "max_5x";
    public const string Max20x = "max_20x";
    public const string Max = "max";
    public const string Pro = "pro";
    public const string Team = "team";
    public const string Enterprise = "enterprise";
    public const string ApiKey = "api_key";

    private const string SubscriptionAuthMethod = "claude.ai";
    private const string FirstPartyProvider = "firstParty";

    public static string? From(ClaudeAuthStatusJson status)
    {
        if (status.LoggedIn != true)
        {
            return null;
        }

        if (status.AuthMethod is { Length: > 0 } method && method != SubscriptionAuthMethod
            || status.ApiProvider is { Length: > 0 } provider && provider != FirstPartyProvider)
        {
            return ApiKey;
        }

        return status.PlanTier switch
        {
            Max5x => Max5x,
            Max20x => Max20x,
            _ => status.SubscriptionType switch
            {
                Max => Max,
                Pro => Pro,
                Team => Team,
                Enterprise => Enterprise,
                _ => null
            }
        };
    }
}
