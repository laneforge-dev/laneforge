using System.Net.Http.Headers;
using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Abstraction.Media;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git;
using Laneforge.Host.Common.Composition;
using Laneforge.Host.Common.Infrastructure.Security;
using Laneforge.Host.Features.Agents.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class HostTestServer : IAsyncDisposable
{
    public const string Token = "integration-test-token";

    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(30);

    private readonly WebApplication _app;
    private readonly string _rootPath;
    private GitTestRepository? _observedWorkspace;

    private HostTestServer(WebApplication app, string rootPath, int port, IReadOnlyDictionary<string, string?> configuration)
    {
        _app = app;
        _rootPath = rootPath;
        Port = port;
        Client = CreateClient(Token);
        ClaudeProjectsPath = configuration["ObservedSessionsOptions:ClaudeProjectsPath"]!;
        CodexSessionsPath = configuration["ObservedSessionsOptions:CodexSessionsPath"]!;
        ClaudeHomePath = configuration["ObservedSessionsOptions:ClaudeHomePath"]!;
        CodexHomePath = configuration["ObservedSessionsOptions:CodexHomePath"]!;
        DiscoveryFilePath = configuration["LiveSessionOptions:DiscoveryFilePath"]!;
    }

    public string DiscoveryFilePath { get; }

    public string ClaudeProjectsPath { get; }

    public string CodexSessionsPath { get; }

    public string ClaudeHomePath { get; }

    public string CodexHomePath { get; }

    public int Port { get; }

    public HttpClient Client { get; }

    public Uri BaseAddress => new($"http://127.0.0.1:{Port}");

    public static async Task<HostTestServer> StartAsync(
        IReadOnlyDictionary<string, string?>? settings = null,
        CancellationToken cancellationToken = default,
        Action<IServiceCollection>? configureServices = null)
    {
        var rootPath = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Dictionary<string, string?> configuration = new(StringComparer.Ordinal)
        {
            [SidecarToken.ConfigurationKey] = Token,
            ["StoreOptions:DatabasePath"] = Path.Combine(rootPath, "laneforge.db"),
            ["SidecarOptions:ExitWhenStandardInputCloses"] = "false",
            ["RadarOptions:PollInterval"] = "01:00:00",
            ["RadarOptions:WatchDebounce"] = "00:00:00.100",
            ["LaneOptions:WorktreeRoot"] = Path.Combine(rootPath, "worktrees"),
            ["ClaudeCodeOptions:ExecutablePath"] = FakeAgentExecutables.Claude,
            ["CodexOptions:ExecutablePath"] = FakeAgentExecutables.Codex,
            ["ObservedSessionsOptions:ClaudeHomePath"] = Path.Combine(rootPath, "claude"),
            ["ObservedSessionsOptions:ClaudeProjectsPath"] = Path.Combine(rootPath, "claude", "projects"),
            ["ObservedSessionsOptions:CodexHomePath"] = Path.Combine(rootPath, "codex"),
            ["ObservedSessionsOptions:CodexSessionsPath"] = Path.Combine(rootPath, "codex", "sessions"),
            ["ObservedSessionsOptions:ScanInterval"] = "00:00:00.200",
            ["LiveSessionOptions:DiscoveryFilePath"] = Path.Combine(rootPath, "hook.json"),
            ["UsageLimitsOptions:Enabled"] = "false",
            ["PluginStatusOptions:CheckOnStart"] = "false",
            ["Logging:LogLevel:Default"] = "Warning"
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            configuration[key] = value;
        }

        var app = LaneforgeApplication.Build(
            [],
            configuration,
            services =>
            {
                services.Configure<HostOptions>(options => options.ShutdownTimeout = ShutdownTimeout);
                services.TryAddSingleton<IBlobStore, RecordingBlobStore>();
                services.RemoveAll<IGitCommandRunner>();
                services.AddSingleton<IGitCommandRunner>(provider =>
                    new IsolatedGitCommandRunner(new GitCommandRunner(provider.GetRequiredService<IGitPlatformProfile>())));
                configureServices?.Invoke(services);
            });
        await app.StartAsync(cancellationToken);
        var port = app.Services.GetRequiredService<ServerAddress>().Port;
        return new HostTestServer(app, rootPath, port, configuration);
    }

    public async Task<string> ObservedWorkspaceAsync(CancellationToken cancellationToken)
    {
        if (_observedWorkspace is null)
        {
            _observedWorkspace = GitTestRepository.Create();
            await HostApi.RegisterAsync(Client, _observedWorkspace.Path, cancellationToken);
            await HostApi.SetDiscoveryAsync(Client, true, cancellationToken);
        }

        return _observedWorkspace.Path;
    }

    public Task ScanObservedSessionsAsync(CancellationToken cancellationToken) =>
        InScopeAsync(services => services.GetRequiredService<ObservedSessionIngestor>().ScanAsync(cancellationToken));

    public T GetRequiredService<T>()
        where T : notnull => _app.Services.GetRequiredService<T>();

    public async Task InScopeAsync(Func<IServiceProvider, Task> action)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        await action(scope.ServiceProvider);
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public static Action<IServiceCollection> WithTimeProvider(TimeProvider timeProvider) =>
        services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(timeProvider);
        };

    public static Action<IServiceCollection> WithMediaRegistry(ISessionMediaRegistry registry) =>
        services =>
        {
            services.RemoveAll<ISessionMediaRegistry>();
            services.AddSingleton(registry);
        };

    public HttpClient CreateClient(string? token)
    {
        var client = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(30) };
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    public ValueTask DisposeAsync() => StopAndDisposeAsync(CancellationToken.None);

    public async ValueTask StopAndDisposeAsync(CancellationToken stopToken)
    {
        Client.Dispose();
        await _app.StopAsync(stopToken);
        await _app.DisposeAsync();
        _observedWorkspace?.Dispose();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }
}
