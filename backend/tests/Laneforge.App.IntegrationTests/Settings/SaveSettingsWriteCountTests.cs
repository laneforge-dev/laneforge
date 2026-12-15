using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Fakes;
using Laneforge.App.Settings.Models;
using Laneforge.App.Settings.Update;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Hosting;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Settings;

public sealed class SaveSettingsWriteCountTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly AppHarness _harness;

    public SaveSettingsWriteCountTests()
    {
        _harness = AppHarness.Create()
            .WithFakeAgent(_agent)
            .WithServices(services =>
            {
                CountingSettings<GeneralSettings>.Decorate(services);
                CountingSettings<AgentsSettings>.Decorate(services);
                CountingUnitOfWorkFactory.Decorate(services);
            })
            .Build();
    }

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private CountingSettings<GeneralSettings> General => (CountingSettings<GeneralSettings>)_harness.Services.GetRequiredService<ISettings<GeneralSettings>>();

    private CountingSettings<AgentsSettings> Agents => (CountingSettings<AgentsSettings>)_harness.Services.GetRequiredService<ISettings<AgentsSettings>>();

    private int Writes => General.Saves + Agents.Saves;

    private string SettingsFolder => _harness.Services.GetRequiredService<ILaneforgeDirectories>().Settings;

    [Fact]
    public async Task Changing_only_general_writes_one_file()
    {
        var commits = await SendAsync(Update(editor: "code"));

        Writes.Should().Be(1);
        General.Saves.Should().Be(1);
        File.Exists(Path.Combine(SettingsFolder, "general.json")).Should().BeTrue();
        File.Exists(Path.Combine(SettingsFolder, "agents.json")).Should().BeFalse();
        commits.Should().Be(0);
    }

    [Fact]
    public async Task Changing_general_and_one_agent_path_writes_two_files()
    {
        var commits = await SendAsync(Update(editor: "code", agents: [new AgentPathContract(_agent.Descriptor.Id.Value, Executable())]));

        Writes.Should().Be(2);
        General.Saves.Should().Be(1);
        Agents.Saves.Should().Be(1);
        commits.Should().Be(0);
    }

    [Fact]
    public async Task Unchanged_update_writes_nothing()
    {
        var executable = Executable();
        await SendAsync(Update(editor: "code", agents: [new AgentPathContract(_agent.Descriptor.Id.Value, executable)]));
        var writesBefore = Writes;

        var commits = await SendAsync(Update(editor: "code", agents: [new AgentPathContract(_agent.Descriptor.Id.Value, executable)]));

        Writes.Should().Be(writesBefore);
        commits.Should().Be(0);
    }

    private async Task<int> SendAsync(UpdateSettingsCommand command)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, TestContext.Current.CancellationToken);
        return ((CountingUnitOfWorkFactory)scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>()).Commits;
    }

    private string Executable()
    {
        var path = Path.Combine(_harness.DataRoot, $"agent-{Guid.NewGuid():N}.exe");
        File.WriteAllText(path, "fake");
        return path;
    }

    private static UpdateSettingsCommand Update(string? editor = null, IReadOnlyList<AgentPathContract>? agents = null) =>
        new(AgentModes.AcceptEdits, null, null, null, editor, null, agents);
}
