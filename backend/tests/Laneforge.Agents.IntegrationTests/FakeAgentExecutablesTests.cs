namespace Laneforge.Agents.IntegrationTests;

public sealed class FakeAgentExecutablesTests
{
    [Fact]
    public void Claude_executable_exists() =>
        File.Exists(FakeAgentExecutables.Claude).Should().BeTrue();
}
