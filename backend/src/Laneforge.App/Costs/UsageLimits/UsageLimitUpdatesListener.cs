using Laneforge.Agents.Abstraction;
using Laneforge.App.Jobs;
using Laneforge.App.Settings.Models;
using Laneforge.App.Startup;
using Laneforge.Common.Abstraction.Settings;
using Microsoft.Extensions.Hosting;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed partial class UsageLimitUpdatesListener(
    IAgentFactory agents,
    ISettings<AgentsSettings> agentSettings,
    UsageLimitsState state,
    JobTrigger<UsageLimitsRefresher> trigger,
    AppStartupGate gate,
    IOptions<UsageLimitsOptions> options,
    TimeProvider timeProvider,
    ILogger<UsageLimitUpdatesListener> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await gate.WaitAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        List<Task> readers = [];
        foreach (var agent in agents.All)
        {
            if (agent.Descriptor.HasUsageLimits)
            {
                readers.Add(ListenAsync(agent, stoppingToken));
            }
        }

        await Task.WhenAll(readers);
    }

    private async Task ListenAsync(IAgent agent, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await foreach (var update in agent.UsageLimits.Updates(agentSettings.Current.For(agent.Descriptor.Id), stoppingToken))
                {
                    state.Report(agent.Descriptor.Id, update);
                    trigger.Request();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                LogStreamFailed(exception, agent.Descriptor.Id.Value);
            }

            try
            {
                await Task.Delay(options.Value.CheckInterval, timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The usage limit stream of {AgentId} broke and restarts later")]
    private partial void LogStreamFailed(Exception exception, string agentId);
}
