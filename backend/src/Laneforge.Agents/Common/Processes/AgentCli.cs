using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Laneforge.Agents.Common.Processes;

[SingletonService]
internal sealed partial class AgentCli(IProcessRunner runner, ILogger<AgentCli> logger)
{
    public async Task<AgentCliResult> RunAsync(AgentProcessStart start, TimeSpan timeout, CancellationToken cancellationToken)
    {
        AgentsMetrics.ProcessStarted();
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var result = await runner.RunAsync(
                new ProcessRequest(start.Executable, start.Arguments)
                {
                    WorkingDirectory = start.WorkingDirectory,
                    Environment = start.Environment,
                    Timeout = timeout,
                    RawOutput = true,
                    EndsWithHost = true
                },
                cancellationToken);
            LogProbe(start.Executable, string.Join(' ', start.Arguments), result.ExitCode, result.TimedOut, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return new AgentCliResult(true, result.ExitCode, Encoding.UTF8.GetString(result.Output.WrittenSpan), result.StandardError, result.TimedOut);
        }
        catch (ProcessStartException exception)
        {
            return AgentCliResult.NotStarted(exception.Message);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Executable} {Arguments} exited with {ExitCode} (timed out: {TimedOut}) after {ElapsedMs:F0} ms")]
    private partial void LogProbe(string executable, string arguments, int exitCode, bool timedOut, double elapsedMs);
}
