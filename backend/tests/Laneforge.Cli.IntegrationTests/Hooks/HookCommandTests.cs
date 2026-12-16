using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.IntegrationTests.Support;
using Laneforge.Cli.Live;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Hooks;

public sealed class HookCommandTests
{
    private const string Payload = """{"session_id":"s1"}""";

    [Theory]
    [InlineData("claude-code", "stop", AgentHookKind.Stop)]
    [InlineData("codex", "session-end", AgentHookKind.SessionEnd)]
    public async Task Payload_is_posted_by_agent_and_kind_and_the_answer_is_printed(string agent, string kind, AgentHookKind expected)
    {
        var live = new RecordingLiveApp().Answers("""{"ok":true}""");
        using var cli = Create(live);

        var result = await cli.RunWithInputAsync(Payload, "hook", agent, kind);

        result.Should().Be(new CliResult(0, """{"ok":true}""", ""));
        live.Hooks.Should().Equal(new HookCall(agent, expected, Payload));
    }

    [Fact]
    public async Task Default_answer_prints_nothing()
    {
        using var cli = Create(new RecordingLiveApp());

        (await cli.RunWithInputAsync(Payload, "hook", "claude-code", "stop")).Should().Be(new CliResult(0, "", ""));
    }

    [Theory]
    [InlineData("unknown-agent", "stop")]
    [InlineData("claude-code", "unknown-kind")]
    [InlineData("codex", "wait")]
    public async Task Unknown_agent_kind_or_unsupported_hook_is_ignored(string agent, string kind)
    {
        var live = new RecordingLiveApp();
        using var cli = Create(live);

        (await cli.RunWithInputAsync(Payload, "hook", agent, kind)).ExitCode.Should().Be(0);

        live.Hooks.Should().BeEmpty();
    }

    [Fact]
    public async Task No_running_app_exits_with_three()
    {
        using var cli = new CliHarness();

        var result = await cli.RunWithInputAsync(Payload, "hook", "claude-code", "stop");

        result.ExitCode.Should().Be(3);
        result.Output.Should().BeEmpty();
        result.Error.Should().Contain("Laneforge is not running");
    }

    [Fact]
    public async Task Rejected_hook_exits_with_one_and_never_with_the_blocking_code()
    {
        using var cli = Create(new RecordingLiveApp().Throws(LiveRequestFailedException.From(400, LaneforgeErrorKind.Invalid, default)));

        (await cli.RunWithInputAsync(Payload, "hook", "claude-code", "stop")).ExitCode.Should().Be(1);
    }

    [Fact]
    public async Task Wait_polls_until_it_is_answered_with_one_rented_buffer()
    {
        var live = new RecordingLiveApp().Retries().Retries().Answers("Continue with the queued message");
        var pool = new CountingBufferPool();
        using var cli = Create(live, services => services.AddSingleton<IBufferPool>(pool));

        var result = await cli.RunWithInputAsync(Payload, "hook", "claude-code", "wait");

        result.Should().Be(new CliResult(2, "", "Continue with the queued message\n"));
        live.Hooks.Should().HaveCount(3).And.OnlyContain(call => call.Payload == Payload);
        pool.TotalRented.Should().Be(1);
        pool.Outstanding.Should().Be(0);
    }

    [Fact]
    public async Task Wait_ends_after_the_configured_time()
    {
        using var cli = Create(new RecordingLiveApp());
        cli.Environment.With("LANEFORGE_HOOK_WAIT_SECONDS", "0");

        (await cli.RunWithInputAsync(Payload, "hook", "claude-code", "wait")).ExitCode.Should().Be(0);
    }

    [Fact]
    public async Task Session_start_writes_the_session_file_of_the_launcher()
    {
        using var cli = Create(new RecordingLiveApp());
        var file = Path.Combine(cli.Root, "session.json");
        cli.Environment.With("LANEFORGE_SESSION_FILE", file);

        await cli.RunWithInputAsync(Payload, "hook", "claude-code", "session-start");

        (await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken)).Should().Be(Payload);
    }

    private static CliHarness Create(RecordingLiveApp live, Action<IServiceCollection>? configure = null) => new(services =>
    {
        services.AddSingleton<ILiveApp>(live);
        configure?.Invoke(services);
    });
}
