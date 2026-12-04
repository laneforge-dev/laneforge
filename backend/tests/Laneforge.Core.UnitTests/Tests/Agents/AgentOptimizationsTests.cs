using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class AgentOptimizationsTests
{
    [Fact]
    public void BuildInstructions_Should_ReturnNull_When_NothingIsEnabled() =>
        AgentOptimizations.BuildInstructions(false, false, rtkAvailable: true).Should().BeNull();

    [Fact]
    public void BuildInstructions_Should_PrefixCommandsWithRtk_When_RtkIsAvailable()
    {
        var instructions = AgentOptimizations.BuildInstructions(false, true, rtkAvailable: true);

        instructions.Should().Be(AgentOptimizations.CompactCommandOutputWithRtk);
        instructions.Should().Contain("prefix external commands with `rtk`");
    }

    [Fact]
    public void BuildInstructions_Should_NotMentionRtkPrefix_When_RtkIsMissing()
    {
        var instructions = AgentOptimizations.BuildInstructions(false, true, rtkAvailable: false);

        instructions.Should().Be(AgentOptimizations.CompactCommandOutput);
        instructions.Should().NotContain("prefix external commands with `rtk`");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BuildInstructions_Should_NotAskAgentToProbeShell_When_CompactOutputIsEnabled(bool rtkAvailable) =>
        AgentOptimizations.BuildInstructions(true, true, rtkAvailable).Should().NotContain("command -v");

    [Fact]
    public void IsRtkAvailable_Should_UseExecutableSearch()
    {
        AgentOptimizations.IsRtkAvailable(Locator("rtk")).Should().BeTrue();
        AgentOptimizations.IsRtkAvailable(Locator("other")).Should().BeFalse();
    }

    private static AgentExecutableLocator Locator(string available) => new(new AgentExecutableSettings(), new StubSearch(available));

    private sealed class StubSearch(string available) : IExecutableSearch
    {
        public string? Find(string executableName) => executableName == available ? @"C:\tools\" + executableName + ".exe" : null;
    }
}
