using Laneforge.Agents.Abstraction.Processes;
using Laneforge.Agents.Codex.Daemon;
using Laneforge.Agents.Codex.Installation;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Processes;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.AppServer;

[SingletonService]
internal sealed class CodexConnector(
    CodexLocations locations,
    AgentExecutables executables,
    IAgentProcessStarter starter,
    CodexDaemon daemon,
    IBufferPool pool,
    TimeProvider time,
    IOptions<CodexOptions> options)
{
    public async Task<CodexAppServerClient> ConnectAsync(CodexConnectRequest request, CancellationToken cancellationToken)
    {
        var codex = options.Value;
        if (codex.UseDaemon && request.Preference != CodexTransportPreference.StdioOnly)
        {
            var status = await daemon.StatusAsync(request.Settings, cancellationToken);
            if (status.Usable)
            {
                try
                {
                    var transport = await CodexDaemonTransport.ConnectAsync(status.SocketPath!, pool, codex.DaemonConnectTimeout, cancellationToken);
                    return await CodexAppServerClient.OpenAsync(transport, pool, time, codex, cancellationToken);
                }
                catch (CodexDaemonUnavailableException)
                {
                    daemon.MarkUnavailable(request.Settings);
                }
            }

            if (request.Preference == CodexTransportPreference.DaemonOnly)
            {
                throw new AgentLiveUnavailableException(CodexAgent.Id, CodexReadinessMessages.DaemonProblem.Text, new AgentFailure(AgentFailureReason.DaemonUnavailable));
            }

            daemon.ReportFallback(request.Settings, status);
        }
        else if (request.Preference == CodexTransportPreference.DaemonOnly)
        {
            throw new AgentLiveUnavailableException(CodexAgent.Id, CodexReadinessMessages.DaemonProblem.Text, new AgentFailure(AgentFailureReason.DaemonUnavailable));
        }

        return await StdioAsync(request, cancellationToken);
    }

    public async Task<CodexAppServerClient> StdioAsync(CodexConnectRequest request, CancellationToken cancellationToken)
    {
        var executable = await executables.ResolveAsync(CodexAgent.Definition, locations.InstallQuery(request.Settings), cancellationToken);
        AgentProcess process;
        try
        {
            process = AgentProcess.Start(starter, new AgentProcessStart(executable, ["app-server"], request.WorkingDirectory, locations.Environment(request.Settings)));
        }
        catch (ProcessStartException exception)
        {
            throw new AgentStartFailedException(CodexAgent.Id, $"Codex could not be started: {exception.Message}", new AgentFailure(AgentFailureReason.ProcessNotStarted, exception.InnerException?.Message, exception.Executable), exception);
        }

        return await CodexAppServerClient.OpenAsync(new CodexStdioTransport(process), pool, time, options.Value, cancellationToken);
    }
}
