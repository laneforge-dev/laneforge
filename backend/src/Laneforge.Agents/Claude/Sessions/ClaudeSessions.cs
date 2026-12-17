using Laneforge.Agents.Abstraction.Processes;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Processes;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Claude.Sessions;

[SingletonService]
internal sealed class ClaudeSessions(
    ClaudeLocations locations,
    ClaudeProcessEnvironment environment,
    AgentExecutables executables,
    IAgentProcessStarter starter,
    IBufferPool pool,
    IOptions<ClaudeOptions> options) : IAgentSessions
{
    public Task<IAgentSession> StartAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, null, ClaudeOpenMode.New, cancellationToken);

    public Task<IAgentSession> ResumeAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, externalSessionId, ClaudeOpenMode.Resume, cancellationToken);

    public Task<IAgentSession> ForkAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, externalSessionId, ClaudeOpenMode.Fork, cancellationToken);

    private async Task<IAgentSession> OpenAsync(
        AgentSessionOptions sessionOptions, string? externalSessionId, ClaudeOpenMode mode, CancellationToken cancellationToken)
    {
        var executable = await executables.ResolveAsync(ClaudeAgent.Definition, locations.InstallQuery(sessionOptions.Settings), cancellationToken);
        var rtk = sessionOptions.CompactCommandOutput && await executables.HasRtkAsync(cancellationToken);
        var start = new AgentProcessStart(
            executable,
            ClaudeArguments.Managed(sessionOptions, rtk, externalSessionId, mode),
            sessionOptions.WorkingDirectory,
            environment.Clean());
        AgentProcess process;
        try
        {
            process = AgentProcess.Start(starter, start);
        }
        catch (ProcessStartException exception)
        {
            throw new AgentStartFailedException(ClaudeAgent.Id, $"Claude Code could not be started: {exception.Message}", new AgentFailure(AgentFailureReason.ProcessNotStarted, exception.InnerException?.Message, exception.Executable), exception);
        }

        var resumed = mode == ClaudeOpenMode.Resume ? externalSessionId : null;
        return new ClaudeSession(process, new ClaudeSessionState(resumed, sessionOptions.WorkingDirectory), pool, options.Value);
    }
}
