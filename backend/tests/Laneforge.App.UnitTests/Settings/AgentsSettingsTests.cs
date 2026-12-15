using Laneforge.Agents.Models.Identity;
using Laneforge.App.Settings.Models;

namespace Laneforge.App.UnitTests.Settings;

public sealed class AgentsSettingsTests
{
    private static readonly AgentId Agent = new("fake-exclusive");

    [Fact]
    public void Unknown_agent_gets_the_default_settings() =>
        new AgentsSettings().For(Agent).Should().BeSameAs(AgentSettings.Default);

    [Fact]
    public void Stored_entry_carries_path_and_home()
    {
        var settings = new AgentsSettings
        {
            Agents = new Dictionary<string, AgentEntrySettings>(StringComparer.Ordinal)
            {
                [Agent.Value] = new AgentEntrySettings { ExecutablePath = "/bin/fake", HomePath = "/home/fake" }
            }
        };

        var agent = settings.For(Agent);

        agent.ExecutablePath.Should().Be("/bin/fake");
        agent.HomePath.Should().Be("/home/fake");
    }

    [Fact]
    public void Setting_a_path_returns_a_new_instance()
    {
        var settings = new AgentsSettings();

        var changed = settings.WithExecutablePath(Agent, "/bin/fake");

        changed.Should().NotBeSameAs(settings);
        changed.For(Agent).ExecutablePath.Should().Be("/bin/fake");
        settings.Agents.Should().BeEmpty();
    }

    [Fact]
    public void Clearing_a_path_returns_a_new_instance_and_keeps_the_home()
    {
        var settings = new AgentsSettings
        {
            Agents = new Dictionary<string, AgentEntrySettings>(StringComparer.Ordinal)
            {
                [Agent.Value] = new AgentEntrySettings { ExecutablePath = "/bin/fake", HomePath = "/home/fake" }
            }
        };

        var cleared = settings.WithExecutablePath(Agent, null);

        cleared.Should().NotBeSameAs(settings);
        cleared.For(Agent).ExecutablePath.Should().BeNull();
        cleared.For(Agent).HomePath.Should().Be("/home/fake");
    }

    [Fact]
    public void Unchanged_path_returns_the_same_instance()
    {
        var settings = new AgentsSettings().WithExecutablePath(Agent, "/bin/fake");

        settings.WithExecutablePath(Agent, "/bin/fake").Should().BeSameAs(settings);
    }

    [Fact]
    public void Clearing_a_missing_agent_returns_the_same_instance()
    {
        var settings = new AgentsSettings();

        settings.WithExecutablePath(Agent, null).Should().BeSameAs(settings);
    }
}
