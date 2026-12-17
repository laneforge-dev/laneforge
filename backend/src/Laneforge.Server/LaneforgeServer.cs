using System.Net;
using Laneforge.Agents;
using Laneforge.App;
using Laneforge.Common;
using Laneforge.Contracts.Json;
using Laneforge.Git;
using Laneforge.Server.Diagnostics;
using Laneforge.Server.Endpoints;
using Laneforge.Server.Security;

namespace Laneforge.Server;

internal static class LaneforgeServer
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    public static WebApplication Build(
        string[] args,
        IEnumerable<KeyValuePair<string, string?>>? configurationOverrides = null,
        Action<IServiceCollection>? configureServices = null,
        Action<IEndpointRouteBuilder>? mapEndpoints = null)
    {
        var builder = WebApplication.CreateSlimBuilder(args);
        if (configurationOverrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(configurationOverrides);
        }

        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = ShutdownTimeout);
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.TypeInfoResolverChain.Insert(0, ContractsJsonContext.Default));
        builder.Host.UseDefaultServiceProvider(options =>
        {
            var validate = builder.Environment.IsDevelopment();
            options.ValidateScopes = validate;
            options.ValidateOnBuild = validate;
        });

        builder.Services
            .AddCommon()
            .AddGit()
            .AddAgents()
            .AddApp()
            .AddServer();
        configureServices?.Invoke(builder.Services);

        var app = builder.Build();
        app.Services.GetRequiredService<MetricsCollector>();
        app.UseExceptionHandler();
        app.UseLaneforgeCors();
        app.UseMiddleware<HostHeaderMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TokenMiddleware>();
        app.MapLaneforgeEndpoints(mapEndpoints);
        return app;
    }
}
