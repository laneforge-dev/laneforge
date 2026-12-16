using Laneforge.Agents.Claude;
using Laneforge.Testing.Environment;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeLocationsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly TestUserEnvironment _environment;

    public ClaudeLocationsTests()
    {
        _environment = new TestUserEnvironment(_directory);
    }

    public void Dispose() => Laneforge.Testing.Files.TestDirectory.Delete(_directory);

    [Fact]
    public void Paths_default_to_the_user_home()
    {
        var locations = new ClaudeLocations(_environment);
        var home = Path.Combine(_environment.Home, ".claude");

        locations.Home(AgentSettings.Default).Should().Be(home);
        locations.Projects(AgentSettings.Default).Should().Be(Path.Combine(home, "projects"));
        locations.Sessions(AgentSettings.Default).Should().Be(Path.Combine(home, "sessions"));
        locations.Settings(AgentSettings.Default).Should().Be(Path.Combine(home, "settings.json"));
        locations.Credentials(AgentSettings.Default).Should().Be(Path.Combine(home, ".credentials.json"));
    }

    [Fact]
    public void Paths_follow_the_configured_home()
    {
        var configured = Path.Combine(_environment.Home, "other-claude");

        new ClaudeLocations(_environment).Projects(AgentSettings.Default with { HomePath = configured })
            .Should().Be(Path.Combine(configured, "projects"));
    }

    [Fact]
    public void Install_query_uses_the_configured_executable_and_the_user_folders()
    {
        var query = new ClaudeLocations(_environment).InstallQuery(new AgentSettings("/opt/claude"));

        query.ConfiguredPath.Should().Be("/opt/claude");
        query.KnownDirectories.Should().Contain(Path.Combine(_environment.Home, ".local", "bin"));
        query.KnownDirectories.Should().Contain(Path.Combine(_environment.Home, ".claude", "local"));
    }
}
