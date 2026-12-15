using Laneforge.Agents;
using Laneforge.App;
using Laneforge.App.Abstraction;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Live;
using Laneforge.Common;
using Laneforge.Git;
using Laneforge.Testing.Events;
using Laneforge.Testing.Store;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Laneforge.Testing.Hosting;

public sealed class AppHarness : IAsyncLifetime
{
    private readonly AppHarnessBuilder? _builder;
    private readonly IServiceProvider? _attached;
    private IHost? _host;
    private TestStore? _store;
    private bool _ownsStore;
    private ClientEventRecorder? _recorder;

    public AppHarness()
        : this(new AppHarnessBuilder())
    {
    }

    internal AppHarness(AppHarnessBuilder builder)
    {
        _builder = builder;
    }

    private AppHarness(IServiceProvider services, FakeTimeProvider time)
    {
        _attached = services;
        Time = time;
    }

    public IServiceProvider Services => _attached ?? _host?.Services ?? throw new InvalidOperationException("The harness is not initialized.");

    public ILiveApp Live => Services.GetRequiredService<ILiveApp>();

    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));

    public IClientEventStream ClientEvents => Services.GetRequiredService<IClientEventStream>();

    public string DataRoot => _store?.DataRoot ?? throw new InvalidOperationException("The harness has no own store.");

    public static AppHarnessBuilder Create() => new();

    internal static AppHarness Attach(IServiceProvider services, FakeTimeProvider time) => new(services, time);

    public async ValueTask InitializeAsync()
    {
        if (_attached is not null)
        {
            _recorder = ClientEventRecorder.Start(ClientEvents);
            return;
        }

        _ownsStore = _builder!.Store is null;
        _store = _builder.Store ?? await TestStore.CreateAsync(CancellationToken.None);
        _builder!.SetUpDatabase(_store.DatabasePath);
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = Environments.Development,
            DisableDefaults = true
        });
        builder.Configuration.AddInMemoryCollection(_builder!.Configuration);
        builder.Services
            .AddLogging()
            .AddCommon()
            .AddGit()
            .AddAgents()
            .AddApp();
        _builder.ConfigureServices(builder.Services, _store.DataRoot, Time);
        _host = builder.Build();
        _recorder = ClientEventRecorder.Start(ClientEvents);
        await _host.Services.GetRequiredService<IAppStartup>().StartAsync(CancellationToken.None);
        await _host.StartAsync(CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        _recorder?.Dispose();
        if (_host is not null)
        {
            await _host.StopAsync(CancellationToken.None);
            _host.Dispose();
        }

        if (_store is not null && _ownsStore)
        {
            await _store.DisposeAsync();
        }
    }
}
