using System.Net;
using Laneforge.Core.Common.Composition;
using Laneforge.Core.Store.Sqlite;
using Laneforge.Host.Common.Composition.Configs;
using Laneforge.Host.Common.Composition.Extensions;
using Laneforge.Host.Common.Infrastructure.Security;

namespace Laneforge.Host.Common.Composition;

internal static class LaneforgeApplication
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    public static WebApplication Build(
        string[] args,
        IEnumerable<KeyValuePair<string, string?>>? configurationOverrides = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateSlimBuilder(args);
        if (configurationOverrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(configurationOverrides);
        }

        _ = SidecarToken.Read(builder.Configuration);

        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));

        builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = ShutdownTimeout);
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.TypeInfoResolverChain.Insert(0, LaneforgeJsonContext.Default));
        builder.Services.AddProblemDetails(ProblemDetailsConfig.Config);
        builder.Services.AddCors();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services
            .AddLaneforgeCoreServices()
            .AddCoreOptions()
            .AddLaneforgeHostServices()
            .AddHostOptions()
            .AddLaneforgeMediator();
        configureServices?.Invoke(builder.Services);

        var app = builder.Build();
        app.Services.GetRequiredService<DatabaseInitializer>().Initialize();

        app.UseExceptionHandler();
        app.UseSidecarSecurity();
        app.MapEndpoints();

        return app;
    }
}
