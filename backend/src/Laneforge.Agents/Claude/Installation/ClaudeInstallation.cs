using Laneforge.Agents.Claude.Hooks;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Installation;

namespace Laneforge.Agents.Claude.Installation;

[SingletonService]
internal sealed class ClaudeInstallation(
    ClaudeLocations locations,
    ClaudeProcessEnvironment environment,
    AgentExecutables executables,
    AgentVersionReader versions,
    ClaudeAuthReader auth,
    ClaudeHooks hooks,
    TimeProvider time) : IAgentInstallation
{
    public static readonly AgentVersion MinimumVersion = new(2, 1, 0);

    public async Task<AgentReadiness> InspectAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var builder = new AgentReadinessBuilder(ClaudeAgent.Definition, time.GetUtcNow());
        var query = locations.InstallQuery(settings);
        var lookup = await executables.FindAsync(query, cancellationToken);
        if (!lookup.Found)
        {
            return builder.Fail(AgentReadinessStep.Executable, AgentReadinessMessages.NotFound(ClaudeAgent.Definition, lookup, query));
        }

        var executable = lookup.Path!;
        builder.Executable(executable);
        if (await versions.ReadAsync(executable, environment.Probe(), cancellationToken) is not { } version)
        {
            return builder.CheckFailed(AgentReadinessMessages.VersionUnreadable(ClaudeAgent.Definition));
        }

        builder.Version(version);
        if (version < MinimumVersion)
        {
            return builder.Fail(AgentReadinessStep.Version, AgentReadinessMessages.TooOld(ClaudeAgent.Definition, version, MinimumVersion));
        }

        var status = await auth.ReadAsync(executable, cancellationToken);
        if (status is not { LoggedIn: true })
        {
            return builder.Fail(AgentReadinessStep.SignIn, "Claude Code is not signed in. Run `claude auth login`, then check again.");
        }

        builder.Login(status.ToLogin());
        if (status.ExpiresAt is { } expires && expires - builder.CheckedAt < TimeSpan.FromDays(3))
        {
            builder.Warn(AgentReadinessWarningKind.SignInExpiresSoon, $"Your Claude Code sign-in expires on {expires:yyyy-MM-dd}. Sign in again soon.");
        }

        if (status.UsesApiKey)
        {
            builder.Warn(AgentReadinessWarningKind.ApiKeyBilling, "Claude Code uses an API key. Usage is billed to that key.");
        }

        var plugin = await hooks.InspectAsync(settings, cancellationToken);
        return plugin.Status switch
        {
            AgentHookInstallStatus.Installed => builder.Ready(),
            AgentHookInstallStatus.CheckFailed => builder.CheckFailed("Laneforge could not read the Claude Code plugins. Check again."),
            AgentHookInstallStatus.Outdated => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksOutdated(ClaudeAgent.Definition)),
            _ => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksMissing(ClaudeAgent.Definition))
        };
    }
}
