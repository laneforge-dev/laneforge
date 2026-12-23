using Laneforge.Agents.Abstraction;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Agents;

public sealed class AgentsCommandTests : IDisposable
{
    private readonly CliHarness _cli = new(services =>
        services.AddSingleton<IAgentFactory>(new FakeAgentFactory(FakeAgent.Exclusive("one"), FakeAgent.Shared("two"))));

    [Fact]
    public async Task Every_agent_is_listed_without_a_running_app()
    {
        var result = await _cli.RunAsync("agents");

        result.ExitCode.Should().Be(0, result.Error);
        result.Output.Should().StartWith("ID\tNAME\tSTATE\tVERSION\tACCOUNT\tMESSAGE").And.Contain("\none\t").And.Contain("\ntwo\t");
    }

    [Fact]
    public async Task Json_prints_the_readiness_as_text()
    {
        var result = await _cli.RunAsync("agents", "--json");

        using var json = JsonDocument.Parse(result.Output);
        json.RootElement.EnumerateArray().Select(agent => agent.GetProperty("id").GetString()).Should().Equal("one", "two");
        json.RootElement[0].GetProperty("state").GetString().Should().Be("ready");
    }

    public void Dispose() => _cli.Dispose();
}
