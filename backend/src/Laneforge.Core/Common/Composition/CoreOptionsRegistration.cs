using Laneforge.Core.Agents.Claude;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Core.Lanes.Options;
using Laneforge.Core.Store.Options;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Core.Common.Composition;

internal static class CoreOptionsRegistration
{
    internal static IServiceCollection AddCoreOptions(this IServiceCollection services)
    {
        services.AddOptions<ClaudeCodeOptions>().BindConfiguration(ClaudeCodeOptions.Section).ValidateOnStart();
        services.AddOptions<CodexOptions>().BindConfiguration(CodexOptions.Section).ValidateOnStart();
        services.AddOptions<ObservedSessionsOptions>().BindConfiguration(ObservedSessionsOptions.Section).ValidateOnStart();
        services.AddOptions<LaneOptions>().BindConfiguration(LaneOptions.Section).ValidateOnStart();
        services.AddOptions<StoreOptions>().BindConfiguration(StoreOptions.Section).ValidateOnStart();
        return services;
    }
}
