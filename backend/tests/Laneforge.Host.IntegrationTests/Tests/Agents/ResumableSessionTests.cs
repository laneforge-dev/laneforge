using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class ResumableSessionTests : IDisposable
{
    private readonly string _shared = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string ClaudeProjectsPath => Path.Combine(_shared, "projects");

    private Dictionary<string, string?> Settings => new(StringComparer.Ordinal)
    {
        ["StoreOptions:DatabasePath"] = Path.Combine(_shared, "laneforge.db"),
        ["LaneOptions:WorktreeRoot"] = Path.Combine(_shared, "worktrees"),
        ["ObservedSessionsOptions:ClaudeProjectsPath"] = ClaudeProjectsPath,
        ["ObservedSessionsOptions:CodexSessionsPath"] = Path.Combine(_shared, "codex")
    };

    public void Dispose()
    {
        if (Directory.Exists(_shared))
        {
            Directory.Delete(_shared, recursive: true);
        }
    }

    [Fact]
    public async Task Restart_Should_MarkIdleManagedSessionResumableAndResumeIt_When_HostStartsAgain()
    {
        using var repository = GitTestRepository.Create();
        AgentSessionContract idle;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            var registered = await HostApi.RegisterAsync(first.Client, repository.Path, Token);
            var started = await AgentApi.StartAsync(first.Client, registered.Id, "resumable", "hello", Token);
            await AgentApi.WaitForEventsAsync(first.Client, started.Id, list => AgentApi.IdleCount(list) == 1, Token);
            idle = await AgentApi.GetSessionAsync(first.Client, started.Id, Token);
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        var restored = await AgentApi.GetSessionAsync(second.Client, idle.Id, Token);
        using var response = await AgentApi.PostMessageAsync(second.Client, idle.Id, "keep going", Token);
        await AgentApi.WaitForEventsAsync(second.Client, idle.Id, list => AgentApi.IdleCount(list) == 2, Token);
        var resumed = await AgentApi.GetSessionAsync(second.Client, idle.Id, Token);

        idle.Status.Should().Be(AgentSessionStatusContract.Idle);
        restored.Status.Should().Be(AgentSessionStatusContract.Resumable);
        restored.ExternalSessionId.Should().Be(idle.ExternalSessionId);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        resumed.Status.Should().Be(AgentSessionStatusContract.Idle);
        resumed.ExternalSessionId.Should().Be(idle.ExternalSessionId);
    }

    [Fact]
    public async Task Restart_Should_KeepTakenOverSessionResumable_When_HostStartsAgain()
    {
        using var repository = GitTestRepository.Create();
        var sessionId = Guid.NewGuid().ToString();
        AgentSessionContract continued;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            await HostApi.RegisterAsync(first.Client, repository.Path, Token);
            await HostApi.SetDiscoveryAsync(first.Client, true, Token);
            var log = ObservedLogs.ClaudeLogPath(ClaudeProjectsPath, repository.Path, sessionId);
            await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, repository.Path, "Earlier work"), Token);
            File.SetLastWriteTimeUtc(log, DateTime.UtcNow.AddMinutes(-30));
            var observed = await AgentApi.WaitForSessionAsync(
                first.Client,
                candidate => candidate.ExternalSessionId == sessionId && candidate.Status == AgentSessionStatusContract.Stopped,
                Token);
            using var response = await AgentApi.PostContinueAsync(first.Client, observed.Id, false, Token);
            continued = await AgentApi.GetSessionAsync(first.Client, observed.Id, Token);
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        var restored = await AgentApi.GetSessionAsync(second.Client, continued.Id, Token);

        continued.Status.Should().Be(AgentSessionStatusContract.Resumable);
        restored.Kind.Should().Be(AgentSessionKindContract.Managed);
        restored.Status.Should().Be(AgentSessionStatusContract.Resumable);
    }

    [Fact]
    public async Task Restart_Should_MarkRunningSessionResumable_When_HostShutsDownGracefully()
    {
        using var repository = GitTestRepository.Create();
        Guid id;
        AgentSessionContract running;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            var registered = await HostApi.RegisterAsync(first.Client, repository.Path, Token);
            var started = await AgentApi.StartAsync(first.Client, registered.Id, "running-at-shutdown", "SLOW", Token);
            running = await AgentApi.WaitForSessionAsync(
                first.Client,
                candidate => candidate.Id == started.Id && candidate.Status == AgentSessionStatusContract.Running,
                Token);
            id = started.Id;
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        var restored = await AgentApi.GetSessionAsync(second.Client, id, Token);

        running.Status.Should().Be(AgentSessionStatusContract.Running);
        restored.Status.Should().Be(AgentSessionStatusContract.Resumable);
        restored.ExternalSessionId.Should().NotBeNull();
    }

    [Fact]
    public async Task Restart_Should_MarkRunningSessionStopped_When_HostCrashedDuringATurn()
    {
        var now = DateTimeOffset.UtcNow;
        var crashed = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            null,
            null,
            "external-crashed",
            _shared,
            null,
            AgentSessionStatus.Running,
            "Crashed mid-turn",
            null,
            now,
            now);
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            await first.InScopeAsync(services => services.GetRequiredService<AgentSessionWriter>().AddAsync(crashed, Token));
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        var restored = await AgentApi.GetSessionAsync(second.Client, crashed.Id, Token);

        restored.Status.Should().Be(AgentSessionStatusContract.Stopped);
    }

    [Fact]
    public async Task StopAgent_Should_StopResumableSession()
    {
        using var repository = GitTestRepository.Create();
        Guid id;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            var registered = await HostApi.RegisterAsync(first.Client, repository.Path, Token);
            var started = await AgentApi.StartAsync(first.Client, registered.Id, "stop-resumable", "hello", Token);
            await AgentApi.WaitForEventsAsync(first.Client, started.Id, list => AgentApi.IdleCount(list) == 1, Token);
            id = started.Id;
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        var resumable = await AgentApi.GetSessionAsync(second.Client, id, Token);
        var stopped = await AgentApi.StopAsync(second.Client, id, Token);

        resumable.Status.Should().Be(AgentSessionStatusContract.Resumable);
        stopped.Status.Should().Be(AgentSessionStatusContract.Stopped);
    }
}
