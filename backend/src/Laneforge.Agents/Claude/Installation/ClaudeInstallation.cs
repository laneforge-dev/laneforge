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
        if (status is null)
        {
            return builder.CheckFailed(AgentReadinessMessages.SignInUnreadable(ClaudeAgent.Definition));
        }

        if (!status.LoggedIn)
        {
            return builder.Fail(AgentReadinessStep.SignIn, AgentReadinessMessages.NotSignedIn(ClaudeAgent.Definition, "claude auth login"));
        }

        builder.Login(status.ToLogin());
        if (status.ExpiresAt is { } expires && expires - builder.CheckedAt < TimeSpan.FromDays(3))
        {
            builder.Warn(AgentReadinessWarningKind.SignInExpiresSoon, AgentReadinessMessages.SignInExpiresSoon(ClaudeAgent.Definition, expires));
        }

        if (status.UsesApiKey)
        {
            builder.Warn(AgentReadinessWarningKind.ApiKeyBilling, AgentReadinessMessages.ApiKeyBilling(ClaudeAgent.Definition));
        }

        var plugin = await hooks.InspectAsync(settings, cancellationToken);
        builder.Hooks(plugin);
        return plugin.Status switch
        {
            AgentHookInstallStatus.Installed => builder.Ready(),
            AgentHookInstallStatus.CheckFailed => builder.CheckFailed(AgentReadinessMessages.HooksUnreadable(ClaudeAgent.Definition)),
            AgentHookInstallStatus.Outdated => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksOutdated(ClaudeAgent.Definition)),
            _ => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksMissing(ClaudeAgent.Definition))
        };
    }
}
