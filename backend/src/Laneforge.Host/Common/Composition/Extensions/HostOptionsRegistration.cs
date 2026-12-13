using Laneforge.Host.Common.Composition.Options;
using Laneforge.Host.Features.Health.Options;
using Laneforge.Host.Features.LaneDeletions.Options;
using Laneforge.Host.Features.LiveSessions.Options;
using Laneforge.Host.Features.Plugins.Options;
using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Features.Settings.Options;
using Laneforge.Host.Features.UsageLimits.Options;

namespace Laneforge.Host.Common.Composition.Extensions;

internal static class HostOptionsRegistration
{
    internal static IServiceCollection AddHostOptions(this IServiceCollection services)
    {
        services.AddOptions<SidecarOptions>().BindConfiguration(SidecarOptions.Section).ValidateOnStart();
        services.AddOptions<HealthOptions>().BindConfiguration(HealthOptions.Section).ValidateOnStart();
        services.AddOptions<LaneDeletionOptions>().BindConfiguration(LaneDeletionOptions.Section).ValidateOnStart();
        services.AddOptions<LiveSessionOptions>().BindConfiguration(LiveSessionOptions.Section).ValidateOnStart();
        services.AddOptions<PluginStatusOptions>().BindConfiguration(PluginStatusOptions.Section).ValidateOnStart();
        services.AddOptions<RadarOptions>().BindConfiguration(RadarOptions.Section).ValidateOnStart();
        services.AddOptions<GitHubCliOptions>().BindConfiguration(GitHubCliOptions.Section).ValidateOnStart();
        services.AddOptions<UsageLimitsOptions>().BindConfiguration(UsageLimitsOptions.Section).ValidateOnStart();
        return services;
    }
}
