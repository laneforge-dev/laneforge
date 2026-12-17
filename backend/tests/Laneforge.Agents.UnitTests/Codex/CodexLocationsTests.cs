using Laneforge.Agents.Codex;
using Laneforge.Testing.Environment;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexLocationsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly TestUserEnvironment _environment;

    public CodexLocationsTests()
    {
        _environment = new TestUserEnvironment(_directory);
    }

    public void Dispose() => Laneforge.Testing.Files.TestDirectory.Delete(_directory);

    [Fact]
    public void Paths_default_to_the_user_home()
    {
        var locations = new CodexLocations(_environment);
        var home = Path.Combine(_environment.Home, ".codex");

        locations.Home(AgentSettings.Default).Should().Be(home);
        locations.Sessions(AgentSettings.Default).Should().Be(Path.Combine(home, "sessions"));
        locations.ArchivedSessions(AgentSettings.Default).Should().Be(Path.Combine(home, "archived_sessions"));
        locations.ShellSnapshots(AgentSettings.Default).Should().Be(Path.Combine(home, "shell_snapshots"));
        locations.Environment(AgentSettings.Default).Should().BeEmpty();
    }

    [Fact]
    public void Home_follows_the_codex_home_variable()
    {
        var variable = Path.Combine(_environment.Home, "from-variable");
        _environment.With(CodexLocations.HomeVariable, variable);

        new CodexLocations(_environment).Home(AgentSettings.Default).Should().Be(variable);
    }

    [Fact]
    public void Configured_home_wins_over_the_variable_and_reaches_the_process()
    {
        var configured = Path.Combine(_environment.Home, "configured");
        var settings = AgentSettings.Default with { HomePath = configured };
        var locations = new CodexLocations(_environment.With(CodexLocations.HomeVariable, "ignored"));

        locations.Home(settings).Should().Be(configured);
        locations.Environment(settings).Should().Contain(CodexLocations.HomeVariable, configured);
    }

    [Fact]
    public void Install_query_uses_the_configured_executable_and_the_user_folders()
    {
        var query = new CodexLocations(_environment).InstallQuery(new AgentSettings("/opt/codex"));

        query.ConfiguredPath.Should().Be("/opt/codex");
        query.KnownDirectories.Should().Contain(Path.Combine(_environment.Home, ".local", "bin"));
    }
}
