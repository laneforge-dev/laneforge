using System.Net.Http.Headers;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Git;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Common.Composition;
using Laneforge.Host.Common.Infrastructure.Security;
using Laneforge.Tests.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Benchmarks.Baseline.Server;

internal sealed class OldHost
{
    public const string Token = "benchmark-token";

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly WebApplication _app;
    private readonly string _rootPath;

    private OldHost(WebApplication app, string rootPath)
    {
        _app = app;
        _rootPath = rootPath;
        var port = app.Services.GetRequiredService<ServerAddress>().Port;
        Client = CreateClient(port, Token);
        HookClient = CreateClient(port, app.Services.GetRequiredService<HookToken>().Value);
    }

    public HttpClient Client { get; }

    public HttpClient HookClient { get; }

    public IServiceProvider Services => _app.Services;

    public string RootPath => _rootPath;

    public string ClaudeProjectsPath => Path.Combine(_rootPath, "claude", "projects");

    public static OldHost Start(Action<IServiceCollection>? configureServices = null, IReadOnlyDictionary<string, string?>? settings = null)
    {
        var rootPath = Path.Combine(Path.GetTempPath(), "laneforge-bench", Guid.NewGuid().ToString("N"));
        Dictionary<string, string?> configuration = new(StringComparer.Ordinal)
        {
            [SidecarToken.ConfigurationKey] = Token,
            ["StoreOptions:DatabasePath"] = Path.Combine(rootPath, "laneforge.db"),
            ["SidecarOptions:ExitWhenStandardInputCloses"] = "false",
            ["RadarOptions:PollInterval"] = "01:00:00",
            ["LaneOptions:WorktreeRoot"] = Path.Combine(rootPath, "worktrees"),
            ["ClaudeCodeOptions:ExecutablePath"] = "/usr/bin/false",
            ["CodexOptions:ExecutablePath"] = "/usr/bin/false",
            ["ObservedSessionsOptions:ClaudeHomePath"] = Path.Combine(rootPath, "claude"),
            ["ObservedSessionsOptions:ClaudeProjectsPath"] = Path.Combine(rootPath, "claude", "projects"),
            ["ObservedSessionsOptions:CodexHomePath"] = Path.Combine(rootPath, "codex"),
            ["ObservedSessionsOptions:CodexSessionsPath"] = Path.Combine(rootPath, "codex", "sessions"),
            ["ObservedSessionsOptions:ScanInterval"] = "01:00:00",
            ["LiveSessionOptions:DiscoveryFilePath"] = Path.Combine(rootPath, "hook.json"),
            ["UsageLimitsOptions:Enabled"] = "false",
            ["PluginStatusOptions:CheckOnStart"] = "false",
            ["Logging:LogLevel:Default"] = "Warning"
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            configuration[key] = value;
        }

        Directory.CreateDirectory(Path.Combine(rootPath, "claude", "projects"));
        Directory.CreateDirectory(Path.Combine(rootPath, "codex", "sessions"));
        var app = LaneforgeApplication.Build(
            [],
            configuration,
            services =>
            {
                services.RemoveAll<IGitCommandRunner>();
                services.AddSingleton<IGitCommandRunner>(provider =>
                    new IsolatedGitCommandRunner(new GitCommandRunner(provider.GetRequiredService<IGitPlatformProfile>())));
                configureServices?.Invoke(services);
            });
        app.StartAsync().GetAwaiter().GetResult();
        return new OldHost(app, rootPath);
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public void Commit(Action<ILaneforgeDatabase> change)
    {
        using var scope = _app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ILaneforgeDatabase>();
        change(database);
        database.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    public StoredRepository AddRepository(string path)
    {
        var repository = new StoredRepository(Guid.NewGuid(), path, Path.GetFileName(path), "main", Now);
        Commit(database => database.Repositories.Add(repository));
        return repository;
    }

    public AgentSession AddObservedClaudeSession(string externalSessionId, string cwd)
    {
        var repository = AddRepository(cwd);
        var lane = new StoredLane(Guid.NewGuid(), repository.Id, "lane", "lane", cwd, Now);
        var session = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Observed,
            AgentVendor.ClaudeCode,
            repository.Id,
            lane.Id,
            externalSessionId,
            cwd,
            null,
            AgentSessionStatus.Running,
            null,
            null,
            Now,
            Now);
        Commit(database =>
        {
            database.Lanes.Add(lane);
            database.AgentSessions.Add(session);
        });
        return session;
    }

    public void Dispose()
    {
        Client.Dispose();
        HookClient.Dispose();
        _app.StopAsync().GetAwaiter().GetResult();
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    private static HttpClient CreateClient(int port, string token)
    {
        var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
