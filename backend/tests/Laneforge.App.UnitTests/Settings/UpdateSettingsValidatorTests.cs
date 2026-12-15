using Laneforge.Agents.Models.Identity;
using Laneforge.App.Mediator;
using Laneforge.App.Settings.Update;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Testing.Agents;

namespace Laneforge.App.UnitTests.Settings;

public sealed class UpdateSettingsValidatorTests : IDisposable
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly string _executable = Path.GetTempFileName();
    private readonly UpdateSettingsValidator _validator;

    public UpdateSettingsValidatorTests()
    {
        _validator = new UpdateSettingsValidator(new FakeAgentFactory(_agent));
    }

    public void Dispose() => File.Delete(_executable);

    [Fact]
    public void Valid_command_has_no_errors() =>
        Validate(Command(preferredAgent: _agent.Descriptor.Id.Value, agents: [new AgentPathContract(_agent.Descriptor.Id.Value, _executable)]))
            .Should().BeEmpty();

    [Fact]
    public void Empty_and_cleared_paths_are_valid() =>
        Validate(Command(agents: [new AgentPathContract(_agent.Descriptor.Id.Value, null), new AgentPathContract(_agent.Descriptor.Id.Value, "  ")]))
            .Should().BeEmpty();

    [Fact]
    public void Unknown_mode_is_rejected() =>
        Validate(Command(mode: "yolo")).Should().ContainKey("defaultMode");

    [Theory]
    [InlineData(AgentModes.Default)]
    [InlineData(AgentModes.AcceptEdits)]
    [InlineData(AgentModes.Plan)]
    public void Known_modes_are_accepted(string mode) =>
        Validate(Command(mode: mode)).Should().BeEmpty();

    [Fact]
    public void Unknown_preferred_agent_is_rejected() =>
        Validate(Command(preferredAgent: "gone")).Should().ContainKey("preferredAgent")
            .WhoseValue.Should().ContainSingle().Which.Should().Contain("gone");

    [Fact]
    public void Unknown_agent_id_is_rejected_without_a_path_error() =>
        Validate(Command(agents: [new AgentPathContract("gone", "relative")])).Keys.Should().Equal("agents[0].agentId");

    [Fact]
    public void Relative_path_is_rejected() =>
        Validate(Command(agents: [new AgentPathContract(_agent.Descriptor.Id.Value, "bin/fake")])).Should().ContainKey("agents[0].executablePath")
            .WhoseValue.Should().ContainSingle().Which.Should().StartWith(_agent.Descriptor.DisplayName);

    [Fact]
    public void Missing_file_is_rejected() =>
        Validate(Command(agents: [new AgentPathContract(_agent.Descriptor.Id.Value, Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")))]))
            .Should().ContainKey("agents[0].executablePath");

    [Fact]
    public void Errors_are_grouped_per_field()
    {
        var errors = Validate(Command(
            mode: "yolo",
            preferredAgent: "gone",
            agents: [new AgentPathContract("gone", null), new AgentPathContract(_agent.Descriptor.Id.Value, "relative")]));

        errors.Keys.Should().BeEquivalentTo("defaultMode", "preferredAgent", "agents[0].agentId", "agents[1].executablePath");
        errors.Values.Should().AllSatisfy(messages => messages.Should().ContainSingle());
    }

    private IReadOnlyDictionary<string, string[]> Validate(UpdateSettingsCommand command)
    {
        var errors = new ValidationErrors();
        _validator.Validate(command, ref errors);
        return new ValidationException(errors.Failures).FieldErrors;
    }

    private static UpdateSettingsCommand Command(string mode = AgentModes.AcceptEdits, string? preferredAgent = null, IReadOnlyList<AgentPathContract>? agents = null) =>
        new(mode, preferredAgent, null, null, null, null, agents);
}
