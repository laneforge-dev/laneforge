using Laneforge.App.Abstraction.Events;
using Laneforge.App.AgentCatalog;
using Laneforge.App.Attachments.Sweep;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Events;
using Laneforge.App.Jobs;
using Laneforge.App.Live;
using Laneforge.App.Live.Channels;
using Laneforge.App.Mediator;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Maintenance;
using Laneforge.App.Persistence.Operations;
using Laneforge.App.Resets;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.PendingInputs.Prune;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.App.Tasks.Retention;
using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Lanes.Deletions;
using Laneforge.App.Workspaces.Lanes.Merged;
using Laneforge.App.Workspaces.Lanes.Publishing;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Common.Resets;
using Laneforge.Common.Settings;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App;

public static class AppServiceCollectionExtensions
{
    public static IServiceCollection AddApp(this IServiceCollection services)
    {
        services.AddLaneforgeAppServices();
        services
            .AddResettable<LiveSessions>()
            .AddResettable<PendingInputs>()
            .AddResettable<LiveChannels>()
            .AddResettable<RadarWatcher>()
            .AddResettable<RadarState>()
            .AddResettable<RadarSignals>()
            .AddResettable<LaneMergeObservations>()
            .AddResettable<UsageLimitsState>()
            .AddResettable<ClientEventStream>()
            .AddResettable<ActiveOperations>();
        services.AddSingleton<IClientEventPublisher>(static provider => provider.GetRequiredService<ClientEventStream>());
        services.AddOptions<StoreOptions>()
            .BindConfiguration(StoreOptions.Section)
            .ValidateOnStart();
        services.AddOptions<ClientEventOptions>()
            .BindConfiguration(ClientEventOptions.Section)
            .ValidateOnStart();
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.GenerateTypesAsInternal = true;
            options.PipelineBehaviors =
            [
                typeof(ObservabilityBehaviour<,>),
                typeof(ValidationBehaviour<,>)
            ];
        });
        services.AddOptions<LiveOptions>().BindConfiguration(LiveOptions.Section);
        services.AddOptions<ResetOptions>().BindConfiguration(ResetOptions.Section);
        services.AddOptions<ObservedOptions>().BindConfiguration(ObservedOptions.Section);
        services.AddSettingsGroups();
        services.AddHostedService<SettingsChangeReactions>();
        services.AddJob<AgentReadinessJob, AgentReadinessRefresher>();
        services.AddJob<AttachmentSweepJob, AttachmentSweeper>();
        services.AddJob<OperationRecoveryJob, OperationRecovery>();
        services.AddJob<StoreOptimizeJob, StoreOptimizer>();
        services.AddJob<ObservedIngestionJob, ObservedIngestion>();
        services.AddOptions<PendingInputPruneOptions>().BindConfiguration(PendingInputPruneOptions.Section).ValidateOnStart();
        services.AddJob<PruneResolvedPendingInputsJob, PruneResolvedPendingInputs>();
        services.AddOptions<UsageLimitsOptions>().BindConfiguration(UsageLimitsOptions.Section).ValidateOnStart();
        services.AddJob<UsageLimitsRefreshJob, UsageLimitsRefresher>();
        services.AddHostedService<UsageLimitUpdatesListener>();
        services.AddOptions<LaneOptions>().BindConfiguration(LaneOptions.Section).ValidateOnStart();
        services.AddOptions<RadarOptions>().BindConfiguration(RadarOptions.Section).ValidateOnStart();
        services.AddOptions<LaneDeletionOptions>().BindConfiguration(LaneDeletionOptions.Section).ValidateOnStart();
        services.AddJob<LanePublishJob, LanePublisher>();
        services.AddJob<RadarRefreshJob, RadarRefresher>();
        services.AddJob<LaneDeletionJob, LaneDeletionProcessor>();
        services.AddJob<LaneMergedJob, LaneMergeRecorder>();
        services.AddJob<TaskArchiveJob, TaskArchiver>();
        services.AddJob<TaskTrashPurgeJob, TaskTrashPurger>();
        services.AddHostedService<LiveSessionsShutdown>();
        return services;
    }
}
