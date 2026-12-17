using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.IntegrationTests.Support;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Launch;

public sealed class LaunchCommandTests
{
    [Fact]
    public async Task Arguments_go_to_the_agent_unchanged_and_the_exit_code_comes_back()
    {
        var agent = FakeAgent.Exclusive("claude-code");
        agent.Launcher.Returns(7);
        var live = new RecordingLiveApp { Decision = AgentLaunchDecision.Moved };
        using var cli = Create(agent, live);

        var result = await cli.RunAsync("launch", "claude-code", "--model", "a b", "--json", "--help");

        result.ExitCode.Should().Be(7);
        agent.Launcher.Requests.Should().ContainSingle().Which.Arguments.Should().Equal("--model", "a b", "--json", "--help");
        agent.Launcher.Decisions.Should().OnlyContain(decision => decision == AgentLaunchDecision.Moved);
        live.Reports.Select(report => report.Phase).Should().Equal(AgentLaunchPhase.Running, AgentLaunchPhase.Exited);
    }

    [Fact]
    public async Task Without_a_running_app_the_agent_just_runs()
    {
        var agent = FakeAgent.Exclusive("claude-code");
        using var cli = Create(agent, null);

        (await cli.RunAsync("launch", "claude-code")).ExitCode.Should().Be(0);

        agent.Launcher.Decisions.Should().OnlyContain(decision => decision == AgentLaunchDecision.Run);
    }

    [Fact]
    public async Task Codex_needs_no_launcher()
    {
        using var cli = new CliHarness();

        (await cli.RunAsync("launch", "codex")).ExitCode.Should().Be(2);
    }

    [Fact]
    public async Task Unknown_agent_is_an_error()
    {
        using var cli = new CliHarness();

        var result = await cli.RunAsync("launch", "nope");

        result.ExitCode.Should().NotBe(0);
        result.Error.Should().Contain("nope");
    }

    private static CliHarness Create(FakeAgent agent, ILiveApp? live) => new(services =>
    {
        services.AddSingleton<IAgentFactory>(new FakeAgentFactory(agent));
        if (live is not null)
        {
            services.AddSingleton(live);
        }
    });
}
