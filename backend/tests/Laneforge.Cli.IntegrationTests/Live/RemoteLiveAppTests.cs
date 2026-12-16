using System.Net;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.Live;
using Laneforge.Cli.Output;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Live;

public sealed class RemoteLiveAppTests : IDisposable
{
    private static readonly AgentId Claude = new("claude-code");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly string _discovery;
    private readonly ServiceProvider _provider;

    public RemoteLiveAppTests()
    {
        Directory.CreateDirectory(_root);
        _discovery = Path.Combine(_root, "hook.json");
        _provider = new ServiceCollection()
            .AddHookServices(new TerminalStreams(TextWriter.Null, TextWriter.Null, Stream.Null, Stream.Null, Stream.Null))
            .AddSingleton<IUserEnvironment>(new TestUserEnvironment(_root).With("LANEFORGE_HOOK_FILE", _discovery))
            .BuildServiceProvider();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ILiveApp Live => _provider.GetRequiredService<ILiveApp>();

    [Fact]
    public async Task Hook_reaches_the_running_server_and_follows_a_restart()
    {
        Live.Should().BeOfType<RemoteLiveApp>();
        await using (var first = NewServer())
        {
            await StartAsync(first);
            (await HookAsync()).Status.Should().Be(HookReplyStatus.Default);
        }

        await using var second = NewServer();
        await StartAsync(second);

        (await HookAsync()).Status.Should().Be(HookReplyStatus.Default);
    }

    [Fact]
    public async Task Stopped_server_is_reported_as_not_running()
    {
        await using (var server = NewServer())
        {
            await StartAsync(server);
        }

        await FluentActions.Awaiting(HookAsync).Should().ThrowAsync<LiveHostNotRunningException>();
    }

    [Fact]
    public async Task Missing_or_broken_discovery_file_is_reported_as_not_running()
    {
        await FluentActions.Awaiting(HookAsync).Should().ThrowAsync<LiveHostNotRunningException>();

        await File.WriteAllTextAsync(_discovery, "{broken", Token);

        await FluentActions.Awaiting(HookAsync).Should().ThrowAsync<LiveHostNotRunningException>();
    }

    [Fact]
    public async Task Http_status_maps_to_the_reply_status()
    {
        using var host = new Support.StubLiveHost(_discovery);
        host.Respond(HttpStatusCode.Accepted, "");
        host.Respond(HttpStatusCode.OK, "{}");
        host.Respond(HttpStatusCode.NoContent, "");

        (await HookAsync()).Status.Should().Be(HookReplyStatus.Retry);
        var answered = await HookAsync();
        answered.Status.Should().Be(HookReplyStatus.Answered);
        answered.Body!.Dispose();
        (await HookAsync()).Status.Should().Be(HookReplyStatus.Default);
        host.Requests.Should().OnlyContain(request => request.Path == "/api/hooks/claude-code/stop");
    }

    public void Dispose()
    {
        _provider.Dispose();
        TestDirectory.Delete(_root);
    }

    private Task<HookReply> HookAsync() => Live.HookAsync(Claude, AgentHookKind.Stop, """{"session_id":"unknown"}"""u8.ToArray(), Token);

    private static ServerHarness NewServer()
    {
        var agent = FakeAgent.Exclusive("claude-code");
        agent.Hooks.OnParse(AgentHookKind.Stop, new TurnStoppedHookRequest("unknown", null, false, ReadOnlyMemory<byte>.Empty));
        return new ServerHarness(AppHarness.Create().WithFakeAgent(agent));
    }

    private async Task StartAsync(ServerHarness server)
    {
        await server.InitializeAsync();
        File.Copy(server.Application.Services.GetRequiredService<ILaneforgeDirectories>().DiscoveryFile, _discovery, true);
    }
}
