using System.Text.Json;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.IntegrationTests.Fakes;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Settings.Get;
using Laneforge.App.Settings.Update;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Events;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Settings;

public sealed class SettingsTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly FakeAgent _other = FakeAgent.Shared();
    private readonly AppHarness _harness;

    public SettingsTests()
    {
        _harness = AppHarness.Create().WithFakeAgent(_agent).WithFakeAgent(_other).Build();
    }

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string SettingsFolder => _harness.Services.GetRequiredService<ILaneforgeDirectories>().Settings;

    private string GeneralFile => Path.Combine(SettingsFolder, "general.json");

    private string AgentsFile => Path.Combine(SettingsFolder, "agents.json");

    [Fact]
    public async Task Defaults_apply_without_files()
    {
        var settings = await _harness.QueryAsync(new GetSettingsQuery());

        settings.Should().BeEquivalentTo(new
        {
            DefaultMode = AgentModes.AcceptEdits,
            Editor = (string?)null,
            DiscoverSessions = false
        });
        settings.Agents.Should().Equal(new AgentPathContract(_agent.Descriptor.Id.Value, null), new AgentPathContract(_other.Descriptor.Id.Value, null));
        File.Exists(GeneralFile).Should().BeFalse();
        File.Exists(AgentsFile).Should().BeFalse();
    }

    [Fact]
    public async Task Update_writes_both_files_in_the_documented_shape()
    {
        var executable = Executable();

        var saved = await _harness.SendAsync(new UpdateSettingsCommand(
            AgentModes.Plan,
            " code ",
            true,
            [new AgentPathContract(_agent.Descriptor.Id.Value, executable)]));

        saved.Should().BeEquivalentTo(new
        {
            DefaultMode = AgentModes.Plan,
            Editor = "code",
            DiscoverSessions = true
        });
        saved.Agents.Should().Contain(new AgentPathContract(_agent.Descriptor.Id.Value, executable));
        using var general = JsonDocument.Parse(await File.ReadAllBytesAsync(GeneralFile, Token));
        general.RootElement.GetProperty("defaultMode").GetString().Should().Be(AgentModes.Plan);
        general.RootElement.TryGetProperty("preferredAgent", out _).Should().BeFalse();
        general.RootElement.TryGetProperty("conciseResponses", out _).Should().BeFalse();
        general.RootElement.TryGetProperty("compactCommandOutput", out _).Should().BeFalse();
        general.RootElement.GetProperty("editor").GetString().Should().Be("code");
        general.RootElement.GetProperty("discoverSessions").GetBoolean().Should().BeTrue();
        using var agents = JsonDocument.Parse(await File.ReadAllBytesAsync(AgentsFile, Token));
        var entry = agents.RootElement.GetProperty("agents").GetProperty(_agent.Descriptor.Id.Value);
        entry.GetProperty("executablePath").GetString().Should().Be(executable);
        entry.TryGetProperty("homePath", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Model_defaults_round_trip_per_agent()
    {
        var empty = await _harness.QueryAsync(new GetSettingsQuery());
        empty.AgentModels.Should().Equal(
            new AgentModelDefaultContract(_agent.Descriptor.Id.Value, null, null),
            new AgentModelDefaultContract(_other.Descriptor.Id.Value, null, null));

        await _harness.SendAsync(new UpdateSettingsCommand(null, null, null, null, [new AgentModelDefaultContract(_agent.Descriptor.Id.Value, " opus ", "high")]));
        var saved = await _harness.QueryAsync(new GetSettingsQuery());

        saved.AgentModels.Should().Equal(
            new AgentModelDefaultContract(_agent.Descriptor.Id.Value, "opus", "high"),
            new AgentModelDefaultContract(_other.Descriptor.Id.Value, null, null));
        using var agents = JsonDocument.Parse(await File.ReadAllBytesAsync(AgentsFile, Token));
        var entry = agents.RootElement.GetProperty("agents").GetProperty(_agent.Descriptor.Id.Value);
        entry.GetProperty("defaultModel").GetString().Should().Be("opus");
        entry.GetProperty("defaultEffort").GetString().Should().Be("high");

        var cleared = await _harness.SendAsync(new UpdateSettingsCommand(null, null, null, null, [new AgentModelDefaultContract(_agent.Descriptor.Id.Value, null, null)]));
        cleared.AgentModels![0].Should().Be(new AgentModelDefaultContract(_agent.Descriptor.Id.Value, null, null));
    }

    [Fact]
    public async Task Model_defaults_with_an_unknown_effort_are_rejected()
    {
        var act = () => _harness.SendAsync(new UpdateSettingsCommand(null, null, null, null, [new AgentModelDefaultContract(_agent.Descriptor.Id.Value, "opus", "extreme")]));

        await act.Should().ThrowAsync<Laneforge.App.Mediator.ValidationException>();
    }

    [Fact]
    public async Task Update_without_a_default_mode_keeps_the_stored_mode()
    {
        await _harness.SendAsync(new UpdateSettingsCommand(AgentModes.Plan, null, null, null));

        var saved = await _harness.SendAsync(new UpdateSettingsCommand(null, "code", null, null));

        saved.DefaultMode.Should().Be(AgentModes.Plan);
        saved.Editor.Should().Be("code");
    }

    [Fact]
    public async Task Agents_left_out_keep_their_path_and_null_clears()
    {
        var executable = Executable();
        await _harness.SendAsync(Update([new AgentPathContract(_agent.Descriptor.Id.Value, executable)]));

        var kept = await _harness.SendAsync(Update([new AgentPathContract(_other.Descriptor.Id.Value, null)]));
        var cleared = await _harness.SendAsync(Update([new AgentPathContract(_agent.Descriptor.Id.Value, null)]));

        kept.Agents.Should().Contain(new AgentPathContract(_agent.Descriptor.Id.Value, executable));
        cleared.Agents.Should().Contain(new AgentPathContract(_agent.Descriptor.Id.Value, null));
    }

    [Fact]
    public async Task Empty_editor_clears_and_null_keeps()
    {
        await _harness.SendAsync(Update(editor: "code"));

        var kept = await _harness.SendAsync(Update(editor: null));
        var cleared = await _harness.SendAsync(Update(editor: ""));

        kept.Editor.Should().Be("code");
        cleared.Editor.Should().BeNull();
    }

    [Fact]
    public async Task Unchanged_update_writes_nothing()
    {
        var executable = Executable();
        await _harness.SendAsync(Update([new AgentPathContract(_agent.Descriptor.Id.Value, executable)], editor: "code"));
        File.Delete(GeneralFile);
        File.Delete(AgentsFile);

        await _harness.SendAsync(Update([new AgentPathContract(_agent.Descriptor.Id.Value, executable)], editor: "code"));

        File.Exists(GeneralFile).Should().BeFalse();
        File.Exists(AgentsFile).Should().BeFalse();
    }

    [Fact]
    public async Task Settings_changed_is_published_once_per_changed_group()
    {
        await _harness.SendAsync(Update(editor: "code"));

        _harness.ClientEvents.Published<SettingsChangedEvent>().Select(change => change.Group).Should().Equal("general");

        await _harness.SendAsync(Update([new AgentPathContract(_agent.Descriptor.Id.Value, Executable())], editor: "vim"));

        _harness.ClientEvents.Published<SettingsChangedEvent>().Select(change => change.Group).Should().Equal("general", "agents", "general");

        await _harness.SendAsync(Update(editor: "vim"));

        _harness.ClientEvents.Published<SettingsChangedEvent>().Should().HaveCount(3);
    }

    [Fact]
    public async Task General_file_with_removed_keys_still_loads()
    {
        var store = await TestStore.CreateAsync(Token);
        Directory.CreateDirectory(Path.Combine(store.DataRoot, "settings"));
        await File.WriteAllTextAsync(
            Path.Combine(store.DataRoot, "settings", "general.json"),
            """{ "defaultMode": "plan", "conciseResponses": true, "compactCommandOutput": true, "preferredAgent": "gone", "editor": "code" }""",
            Token);
        var harness = AppHarness.Create().WithStore(store).WithFakeAgent(FakeAgent.Exclusive()).Build();
        await using (store)
        {
            await harness.InitializeAsync();
            try
            {
                var settings = await harness.QueryAsync(new GetSettingsQuery());

                settings.DefaultMode.Should().Be(AgentModes.Plan);
                settings.Editor.Should().Be("code");
            }
            finally
            {
                await harness.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task Invalid_file_falls_back_to_defaults_with_a_warning()
    {
        var store = await TestStore.CreateAsync(Token);
        Directory.CreateDirectory(Path.Combine(store.DataRoot, "settings"));
        await File.WriteAllTextAsync(Path.Combine(store.DataRoot, "settings", "general.json"), "{ not json", Token);
        var log = new RecordingLoggerProvider();
        var harness = AppHarness.Create()
            .WithStore(store)
            .WithFakeAgent(FakeAgent.Exclusive())
            .WithServices(services => services.AddSingleton<Microsoft.Extensions.Logging.ILoggerProvider>(log))
            .Build();
        await using (store)
        {
            await harness.InitializeAsync();
            try
            {
                var settings = await harness.QueryAsync(new GetSettingsQuery());

                settings.DefaultMode.Should().Be(AgentModes.AcceptEdits);
                settings.Editor.Should().BeNull();
                log.Warnings.Should().Contain(warning => warning.Contains("general.json", StringComparison.Ordinal));
            }
            finally
            {
                await harness.DisposeAsync();
            }
        }
    }

    private string Executable()
    {
        var path = Path.Combine(_harness.DataRoot, $"agent-{Guid.NewGuid():N}.exe");
        File.WriteAllText(path, "fake");
        return path;
    }

    private static UpdateSettingsCommand Update(IReadOnlyList<AgentPathContract>? agents = null, string? editor = null) =>
        new(AgentModes.AcceptEdits, editor, null, agents);
}
