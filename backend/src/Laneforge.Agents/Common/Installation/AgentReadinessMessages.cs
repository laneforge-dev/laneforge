using Laneforge.Common.Executables;

namespace Laneforge.Agents.Common.Installation;

internal static class AgentReadinessMessages
{
    public static string Ready(AgentDescriptor agent) => $"{agent.DisplayName} is ready.";

    public static string NotFound(AgentDescriptor agent, ExecutableLookup lookup, ExecutableQuery query) => lookup.Source == ExecutableSource.ConfiguredMissing
        ? $"The {agent.DisplayName} path in the settings does not exist: {query.ConfiguredPath}. Fix the path, then check again."
        : $"{agent.DisplayName} was not found. Install it, then check again.";

    public static string VersionUnreadable(AgentDescriptor agent) => $"{agent.DisplayName} did not report its version. Check again.";

    public static string TooOld(AgentDescriptor agent, AgentVersion version, AgentVersion minimum) =>
        $"{agent.DisplayName} {version} is too old. Update to {minimum} or newer, then check again.";

    public static string HooksMissing(AgentDescriptor agent) => $"The Laneforge hooks for {agent.DisplayName} are not installed. Install them, then check again.";

    public static string HooksOutdated(AgentDescriptor agent) => $"The Laneforge hooks for {agent.DisplayName} are outdated. Install them again, then check again.";
}
