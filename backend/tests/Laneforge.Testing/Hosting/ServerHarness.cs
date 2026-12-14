using System.Globalization;
using Laneforge.App.Abstraction;
using Laneforge.Server;
using Laneforge.Server.Discovery;
using Laneforge.Server.Security;
using Laneforge.Testing.Store;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Laneforge.Testing.Hosting;

public sealed class ServerHarness : IAsyncLifetime
{
    private readonly AppHarnessBuilder _builder;
    private readonly Action<IEndpointRouteBuilder>? _endpoints;
    private readonly FakeTimeProvider _time = new(DateTimeOffset.Parse("2026-01-01T00:00:00Z", CultureInfo.InvariantCulture));
    private WebApplication? _app;
    private TestStore? _store;

    public ServerHarness()
        : this(new AppHarnessBuilder())
    {
    }

    public ServerHarness(AppHarnessBuilder builder, Action<IEndpointRouteBuilder>? endpoints = null)
    {
        _builder = builder;
        _endpoints = endpoints;
        UiToken = Convert.ToHexStringLower(Guid.NewGuid().ToByteArray());
    }

    public AppHarness App { get; private set; } = null!;

    public WebApplication Application => _app ?? throw new InvalidOperationException("The harness is not initialized.");

    public Uri BaseAddress { get; private set; } = null!;

    public string UiToken { get; }

    public string CliToken { get; private set; } = "";

    public ServerHttpClient Ui { get; private set; } = null!;

    public ServerHttpClient Cli { get; private set; } = null!;

    public ServerHttpClient Anonymous { get; private set; } = null!;

    public string DataRoot => _store?.DataRoot ?? throw new InvalidOperationException("The harness is not initialized.");

    public SseReader OpenEvents(string? lastEventId = null) => new(BaseAddress, UiToken, lastEventId);

    public async ValueTask InitializeAsync()
    {
        _store = await TestStore.CreateAsync(CancellationToken.None);
        _builder.SetUpDatabase(_store.DatabasePath);
        var configuration = new Dictionary<string, string?>(_builder.Configuration, StringComparer.Ordinal)
        {
            [ClientTokens.UiTokenVariable] = UiToken,
            ["Laneforge:Server:Sidecar:ExitWhenStandardInputCloses"] = "false"
        };
        _app = LaneforgeServer.Build(
            ["--environment", "Development"],
            configuration,
            services => _builder.ConfigureServices(services, _store.DataRoot, _time),
            _endpoints);
        App = AppHarness.Attach(_app.Services, _time);
        await App.InitializeAsync();
        await _app.Services.GetRequiredService<IAppStartup>().StartAsync(CancellationToken.None);
        await _app.StartAsync();
        _app.Services.GetRequiredService<DiscoveryFileWriter>().Write();
        var address = _app.Services.GetRequiredService<ServerAddress>();
        BaseAddress = new Uri($"http://{address.ExpectedHost}/");
        CliToken = _app.Services.GetRequiredService<ClientTokens>().CliToken;
        Ui = new ServerHttpClient(BaseAddress, UiToken);
        Cli = new ServerHttpClient(BaseAddress, CliToken);
        Anonymous = new ServerHttpClient(BaseAddress, null);
    }

    public async ValueTask DisposeAsync()
    {
        Ui?.Dispose();
        Cli?.Dispose();
        Anonymous?.Dispose();
        if (App is not null)
        {
            await App.DisposeAsync();
        }

        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }

        if (_store is not null)
        {
            await _store.DisposeAsync();
        }
    }
}
