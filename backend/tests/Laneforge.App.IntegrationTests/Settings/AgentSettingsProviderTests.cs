using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Settings;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Settings.Models;
using Laneforge.App.Settings.Update;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Settings;

public sealed class AgentSettingsProviderTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly AppHarness _harness;

    public AgentSettingsProviderTests()
    {
        _harness = AppHarness.Create().WithFakeAgent(_agent).Build();
    }

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private IAgentSettingsProvider Provider => _harness.Services.GetRequiredService<IAgentSettingsProvider>();

    [Fact]
    public void Agent_without_settings_gets_the_default() =>
        Provider.For(_agent.Descriptor.Id).Should().BeSameAs(AgentSettings.Default);

    [Fact]
    public async Task Saved_path_is_returned()
    {
        var executable = Path.Combine(_harness.DataRoot, "fake.exe");
        await File.WriteAllTextAsync(executable, "fake", TestContext.Current.CancellationToken);

        await _harness.SendAsync(new UpdateSettingsCommand(AgentModes.AcceptEdits, null, null, null, null, null, [new AgentPathContract(_agent.Descriptor.Id.Value, executable)]));

        Provider.For(_agent.Descriptor.Id).ExecutablePath.Should().Be(executable);
    }

    [Fact]
    public async Task Stored_home_is_returned()
    {
        var settings = new AgentsSettings
        {
            Agents = new Dictionary<string, AgentEntrySettings>(StringComparer.Ordinal)
            {
                [_agent.Descriptor.Id.Value] = new AgentEntrySettings { ExecutablePath = "/bin/fake", HomePath = "/home/fake" }
            }
        };

        await _harness.Services.GetRequiredService<ISettings<AgentsSettings>>().SaveAsync(settings, TestContext.Current.CancellationToken);

        Provider.For(_agent.Descriptor.Id).Should().Be(new AgentSettings("/bin/fake") { HomePath = "/home/fake" });
    }
}
