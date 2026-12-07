using Laneforge.Host.Features.Agents.BackgroundServices;
using Laneforge.Host.Features.Agents.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentSessionShutdownTests : IAsyncLifetime
{
    private static readonly TimeSpan StillRunningWindow = TimeSpan.FromMilliseconds(200);

    private HostTestServer _server = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _server = await HostTestServer.StartAsync(cancellationToken: Token);

    public async ValueTask DisposeAsync() => await _server.DisposeAsync();

    [Fact]
    public async Task StopAsync_Should_WaitForBackgroundWork_When_WorkIsStillRunning()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var work = Scopes().Start(() => release.Task);

        var stopping = Lifecycle().StopAsync(Token);
        var first = await Task.WhenAny(stopping, Task.Delay(StillRunningWindow, Token));

        first.Should().NotBeSameAs(stopping);
        release.SetResult();
        await stopping;
        work.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task StopAsync_Should_Return_When_ShutdownTimeoutExpires()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Scopes().Start(() => release.Task);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Token);
        timeout.CancelAfter(StillRunningWindow);

        await Lifecycle().StopAsync(timeout.Token);

        timeout.IsCancellationRequested.Should().BeTrue();
        release.SetResult();
    }

    [Fact]
    public async Task StopAsync_Should_WaitForWorkStartedByRunningWork_When_BothAreTracked()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scopes = Scopes();
        Task? inner = null;
        _ = scopes.Start(() =>
        {
            inner = scopes.Start(() => release.Task);
            return Task.CompletedTask;
        });

        var stopping = Lifecycle().StopAsync(Token);
        var first = await Task.WhenAny(stopping, Task.Delay(StillRunningWindow, Token));

        first.Should().NotBeSameAs(stopping);
        release.SetResult();
        await stopping;
        inner!.IsCompletedSuccessfully.Should().BeTrue();
    }

    private AgentSessionScopes Scopes() => _server.GetRequiredService<AgentSessionScopes>();

    private AgentSessionLifecycleService Lifecycle() =>
        _server.GetRequiredService<IEnumerable<IHostedService>>().OfType<AgentSessionLifecycleService>().Single();
}
