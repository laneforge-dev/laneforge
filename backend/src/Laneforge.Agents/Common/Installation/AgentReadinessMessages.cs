using System.Globalization;
using Laneforge.Agents.Texts;
using Laneforge.Common.Executables;

namespace Laneforge.Agents.Common.Installation;

internal static class AgentReadinessMessages
{
    private const string Agent = "agent";
    private const string Command = "command";

    public static DisplayText Ready(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessReady, agent, $"{agent.DisplayName} is ready.");

    public static DisplayText NotFound(AgentDescriptor agent, ExecutableLookup lookup, ExecutableQuery query) =>
        lookup.Source == ExecutableSource.ConfiguredMissing
            ? new DisplayText(
                AgentsTextCodes.ReadinessConfiguredPathMissing,
                $"The {agent.DisplayName} path in the settings does not exist: {query.ConfiguredPath}. Fix the path, then check again.",
                new ErrorValues { { Agent, agent.DisplayName }, { "path", query.ConfiguredPath } })
            : Of(AgentsTextCodes.ReadinessNotFound, agent, $"{agent.DisplayName} was not found. Install it, then check again.");

    public static DisplayText VersionUnreadable(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessVersionUnreadable, agent, $"{agent.DisplayName} did not report its version. Check again.");

    public static DisplayText TooOld(AgentDescriptor agent, AgentVersion version, AgentVersion minimum) =>
        new(
            AgentsTextCodes.ReadinessTooOld,
            $"{agent.DisplayName} {version} is too old. Update to {minimum} or newer, then check again.",
            new ErrorValues { { Agent, agent.DisplayName }, { "version", version.ToString() }, { "minimumVersion", minimum.ToString() } });

    public static DisplayText NotSignedIn(AgentDescriptor agent, string command) =>
        new(
            AgentsTextCodes.ReadinessNotSignedIn,
            $"{agent.DisplayName} is not signed in. Run {command} in a terminal, then check again.",
            new ErrorValues { { Agent, agent.DisplayName }, { Command, command } });

    public static DisplayText SignInUnreadable(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessSignInUnreadable, agent, $"Laneforge could not read the {agent.DisplayName} sign-in. Check again.");

    public static DisplayText SignInExpiresSoon(AgentDescriptor agent, DateTimeOffset expires) =>
        new(
            AgentsTextCodes.ReadinessSignInExpiresSoon,
            string.Create(CultureInfo.InvariantCulture, $"Your {agent.DisplayName} sign-in expires on {expires:yyyy-MM-dd}. Sign in again soon."),
            new ErrorValues { { Agent, agent.DisplayName }, { "expiresAt", expires.ToString("O", CultureInfo.InvariantCulture) } });

    public static DisplayText ApiKeyBilling(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessApiKeyBilling, agent, $"{agent.DisplayName} uses an API key. Usage is billed to that key.");

    public static DisplayText HooksMissing(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessHooksMissing, agent, $"The Laneforge plugin for {agent.DisplayName} is not installed. Install the plugin, then check again.");

    public static DisplayText HooksOutdated(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessHooksOutdated, agent, $"The Laneforge plugin for {agent.DisplayName} is outdated. Reinstall the plugin, then check again.");

    public static DisplayText HooksUntrusted(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessHooksUntrusted, agent, $"{agent.DisplayName} does not trust the Laneforge plugin yet. Trust the plugin, then check again.");

    public static DisplayText HooksUnreadable(AgentDescriptor agent) =>
        Of(AgentsTextCodes.ReadinessHooksUnreadable, agent, $"Laneforge could not read the {agent.DisplayName} plugins. Check again.");

    private static DisplayText Of(string code, AgentDescriptor agent, string text) =>
        new(code, text, new ErrorValues { { Agent, agent.DisplayName } });
}
