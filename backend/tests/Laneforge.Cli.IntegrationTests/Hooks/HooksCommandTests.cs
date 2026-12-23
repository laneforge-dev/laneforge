using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Hooks;

public sealed class HooksCommandTests : IDisposable
{
    private readonly FakeAgent _agent = FakeAgent.Shared("codex");
    private readonly CliHarness _cli;

    public HooksCommandTests()
    {
        _cli = new CliHarness(services => services.AddSingleton<IAgentFactory>(new FakeAgentFactory(_agent)));
    }

    [Fact]
    public async Task Trust_trusts_the_hooks_of_the_agent()
    {
        (await _cli.RunAsync("hooks", "trust", "codex")).Should().Be(new CliResult(0, "", ""));

        _agent.Hooks.Trusted.Should().BeTrue();
    }

    [Fact]
    public async Task Install_and_remove_change_the_install_state()
    {
        (await _cli.RunAsync("hooks", "remove", "codex")).ExitCode.Should().Be(0);
        _agent.Hooks.InstallState.Status.Should().Be(AgentHookInstallStatus.NotInstalled);

        (await _cli.RunAsync("hooks", "install", "codex", "--executable", "/bin/codex")).ExitCode.Should().Be(0);
        _agent.Hooks.InstallState.Status.Should().Be(AgentHookInstallStatus.Installed);
    }

    [Fact]
    public async Task Unknown_agent_is_an_error()
    {
        var result = await _cli.RunAsync("hooks", "trust", "nope");

        result.ExitCode.Should().NotBe(0);
        result.Error.Should().Contain("nope");
    }

    public void Dispose() => _cli.Dispose();
}
