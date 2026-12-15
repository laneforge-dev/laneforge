using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Laneforge.Agents.Models.Identity;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Contracts.Settings.Requests;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Settings;

public sealed class SettingsEndpointsTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly ServerHarness _server;

    public SettingsEndpointsTests()
    {
        _server = new ServerHarness(AppHarness.Create().WithFakeAgent(_agent));
    }

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Get_returns_the_defaults()
    {
        var settings = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Settings.Root, ContractsJsonContext.Default.SettingsContract, Token);

        settings.Should().BeEquivalentTo(new SettingsContract(
            AgentModes.AcceptEdits,
            _agent.Descriptor.Id.Value,
            null,
            false,
            false,
            null,
            false,
            [new AgentPathContract(_agent.Descriptor.Id.Value, null)]));
    }

    [Fact]
    public async Task Put_stores_the_settings()
    {
        var executable = Path.Combine(_server.DataRoot, "fake.exe");
        await File.WriteAllTextAsync(executable, "fake", Token);
        var request = new UpdateSettingsRequest(AgentModes.Plan, _agent.Descriptor.Id.Value, true, true, "code", true, [new AgentPathContract(_agent.Descriptor.Id.Value, executable)]);

        using var put = await _server.Ui.Http.PutAsJsonAsync(ApiRoutes.Settings.Root, request, ContractsJsonContext.Default.UpdateSettingsRequest, Token);
        var stored = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Settings.Root, ContractsJsonContext.Default.SettingsContract, Token);

        put.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await put.Content.ReadFromJsonAsync(ContractsJsonContext.Default.SettingsContract, Token);
        saved.Should().BeEquivalentTo(stored);
        stored.Should().BeEquivalentTo(new SettingsContract(
            AgentModes.Plan,
            _agent.Descriptor.Id.Value,
            null,
            true,
            true,
            "code",
            true,
            [new AgentPathContract(_agent.Descriptor.Id.Value, executable)]));
    }

    [Fact]
    public async Task Invalid_put_is_a_validation_problem_with_field_errors()
    {
        var request = new UpdateSettingsRequest("yolo", "gone", Agents: [new AgentPathContract(_agent.Descriptor.Id.Value, "relative/fake")]);

        using var response = await _server.Ui.Http.PutAsJsonAsync(ApiRoutes.Settings.Root, request, ContractsJsonContext.Default.UpdateSettingsRequest, Token);

        response.Should().BeProblem(LaneforgeErrorKind.Invalid, ErrorCodes.ValidationFailed);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        problem.RootElement.GetProperty("errors").EnumerateObject().Select(field => field.Name)
            .Should().BeEquivalentTo("defaultMode", "preferredAgent", "agents[0].executablePath");
    }

    [Fact]
    public async Task Put_streams_settings_changed()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);

        using var put = await _server.Ui.Http.PutAsJsonAsync(ApiRoutes.Settings.Root, new UpdateSettingsRequest(AgentModes.Plan), ContractsJsonContext.Default.UpdateSettingsRequest, Token);

        var message = await reader.Should().ReceiveEventAsync(ClientEventTypes.SettingsChanged, TestTimeouts.Default);
        message.Data.Should().Contain("\"group\":\"general\"");
    }

    [Fact]
    public async Task Tools_route_is_gone()
    {
        using var response = await _server.Ui.GetAsync(ApiRoutes.Settings.Tools, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
