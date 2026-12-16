using Laneforge.Agents.Codex.Daemon;
using Laneforge.Agents.Codex.Hooks;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Installation;

namespace Laneforge.Agents.Codex.Installation;

[SingletonService]
internal sealed class CodexInstallation(
    CodexLocations locations,
    AgentExecutables executables,
    AgentVersionReader versions,
    CodexAccount account,
    CodexDaemon daemon,
    CodexHooks hooks,
    TimeProvider time,
    IOptions<CodexOptions> options) : IAgentInstallation
{
    public static readonly AgentVersion MinimumVersion = new(0, 177, 0);

    public async Task<AgentReadiness> InspectAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var builder = new AgentReadinessBuilder(CodexAgent.Definition, time.GetUtcNow());
        var query = locations.InstallQuery(settings);
        var lookup = await executables.FindAsync(query, cancellationToken);
        if (!lookup.Found)
        {
            return builder.Fail(AgentReadinessStep.Executable, AgentReadinessMessages.NotFound(CodexAgent.Definition, lookup, query));
        }

        var executable = lookup.Path!;
        builder.Executable(executable);
        if (await versions.ReadAsync(executable, locations.Environment(settings), cancellationToken) is not { } version)
        {
            return builder.CheckFailed(AgentReadinessMessages.VersionUnreadable(CodexAgent.Definition));
        }

        builder.Version(version);
        if (version < MinimumVersion)
        {
            return builder.Fail(AgentReadinessStep.Version, AgentReadinessMessages.TooOld(CodexAgent.Definition, version, MinimumVersion));
        }

        var login = await account.ReadAsync(settings, cancellationToken);
        if (login == CodexLoginState.Unknown)
        {
            return builder.CheckFailed(AgentReadinessMessages.SignInUnreadable(CodexAgent.Definition));
        }

        if (login == CodexLoginState.SignedOut)
        {
            return builder.Fail(AgentReadinessStep.SignIn, AgentReadinessMessages.NotSignedIn(CodexAgent.Definition, CodexReadinessMessages.LoginCommand));
        }

        if (options.Value.UseDaemon)
        {
            var status = await daemon.StatusAsync(settings, cancellationToken);
            if (!status.Running)
            {
                builder.Warn(AgentReadinessWarningKind.DaemonNotRunning, CodexReadinessMessages.DaemonProblem);
            }
            else if (status.Outdated)
            {
                builder.Warn(AgentReadinessWarningKind.DaemonOutdated, CodexReadinessMessages.DaemonProblem);
            }
            else if (!status.SignedIn)
            {
                builder.Warn(AgentReadinessWarningKind.DaemonSignedOut, CodexReadinessMessages.DaemonProblem);
            }
            else if (!status.HooksExecutable)
            {
                builder.Warn(AgentReadinessWarningKind.HooksNotExecutable, CodexReadinessMessages.DaemonProblem);
            }
        }

        var plugin = await hooks.InspectAsync(settings, cancellationToken);
        builder.Hooks(plugin);
        return plugin.Status switch
        {
            AgentHookInstallStatus.Installed => builder.Ready(),
            AgentHookInstallStatus.CheckFailed => builder.CheckFailed(AgentReadinessMessages.HooksUnreadable(CodexAgent.Definition)),
            AgentHookInstallStatus.Untrusted => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksUntrusted(CodexAgent.Definition)),
            AgentHookInstallStatus.Outdated => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksOutdated(CodexAgent.Definition)),
            _ => builder.Fail(AgentReadinessStep.Hooks, AgentReadinessMessages.HooksMissing(CodexAgent.Definition))
        };
    }
}
