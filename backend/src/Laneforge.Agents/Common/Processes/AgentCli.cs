using System.Text;

namespace Laneforge.Agents.Common.Processes;

[SingletonService]
internal sealed class AgentCli(IProcessRunner runner)
{
    public async Task<AgentCliResult> RunAsync(AgentProcessStart start, TimeSpan timeout, CancellationToken cancellationToken)
    {
        AgentsMetrics.ProcessStarted();
        try
        {
            using var result = await runner.RunAsync(
                new ProcessRequest(start.Executable, start.Arguments)
                {
                    WorkingDirectory = start.WorkingDirectory,
                    Environment = start.Environment,
                    Timeout = timeout,
                    RawOutput = true
                },
                cancellationToken);
            return new AgentCliResult(true, result.ExitCode, Encoding.UTF8.GetString(result.Output.WrittenSpan), result.StandardError, result.TimedOut);
        }
        catch (ProcessStartException exception)
        {
            return AgentCliResult.NotStarted(exception.Message);
        }
    }
}
