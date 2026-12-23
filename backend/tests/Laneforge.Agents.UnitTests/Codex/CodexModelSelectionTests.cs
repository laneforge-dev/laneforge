using System.Text.Json;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Catalog;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Models.Catalog;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexModelSelectionTests
{
    [Fact]
    public void Model_list_maps_visible_models_and_their_effort_levels()
    {
        var list = Map();

        list.Catalog.Models.Select(model => model.Id).Should().Equal("gpt-6.3-astra", "gpt-6-luna", "codex-mini");
        list.Catalog.DefaultEffortLevels.Should().Equal(AgentEfforts.All);
        list.Catalog.Models[1].EffortLevels.Should().Equal(AgentEfforts.All);
        list.Catalog.Models[2].EffortLevels.Should().BeEmpty();
    }

    [Fact]
    public void Max_maps_to_max_when_supported_and_to_xhigh_otherwise()
    {
        var list = Map();

        list.ToCodexEffort("gpt-6.3-astra", AgentEfforts.Max).Should().Be("max");
        list.ToCodexEffort("gpt-6-luna", AgentEfforts.Max).Should().Be("xhigh");
        list.ToCodexEffort(null, AgentEfforts.Max).Should().Be("max");
        list.ToCodexEffort("gpt-6-luna", AgentEfforts.High).Should().Be("high");
    }

    [Fact]
    public void Turns_after_an_override_return_to_the_default_model_and_its_default_effort()
    {
        var list = Map();

        list.ForTurn(null, null, overridden: true).Should().Be(new CodexTurnModel("gpt-6.3-astra", "low"));
        list.ForTurn(null, null, overridden: false).Should().Be(new CodexTurnModel(null, null));
        list.ForTurn("gpt-6-luna", AgentEfforts.Max, overridden: true).Should().Be(new CodexTurnModel("gpt-6-luna", "xhigh"));
    }

    [Fact]
    public void Thread_and_turn_params_carry_the_model_and_effort()
    {
        var options = new AgentSessionOptions("/work", "default", AgentSettings.Default) { Model = "gpt-6-luna" };

        var thread = JsonSerializer.Serialize(CodexMessages.ThreadStart(options), CodexJsonContext.Default.ThreadParams);
        var turn = JsonSerializer.Serialize(CodexMessages.TurnStart("thread-1", "hi", [], "gpt-6-luna", "xhigh"), CodexJsonContext.Default.TurnStartParams);

        using var threadDocument = JsonDocument.Parse(thread);
        threadDocument.RootElement.GetProperty("model").GetString().Should().Be("gpt-6-luna");
        using var turnDocument = JsonDocument.Parse(turn);
        turnDocument.RootElement.GetProperty("model").GetString().Should().Be("gpt-6-luna");
        turnDocument.RootElement.GetProperty("effort").GetString().Should().Be("xhigh");
    }

    [Fact]
    public void Params_without_a_model_omit_it()
    {
        var thread = JsonSerializer.Serialize(CodexMessages.ThreadStart(new AgentSessionOptions("/work", "default", AgentSettings.Default)), CodexJsonContext.Default.ThreadParams);
        var turn = JsonSerializer.Serialize(CodexMessages.TurnStart("thread-1", "hi", []), CodexJsonContext.Default.TurnStartParams);

        using var threadDocument = JsonDocument.Parse(thread);
        threadDocument.RootElement.TryGetProperty("model", out _).Should().BeFalse();
        using var turnDocument = JsonDocument.Parse(turn);
        turnDocument.RootElement.TryGetProperty("model", out _).Should().BeFalse();
        turnDocument.RootElement.TryGetProperty("effort", out _).Should().BeFalse();
    }

    private static CodexModelList Map()
    {
        using var document = JsonDocument.Parse(Golden.Text("Codex/model-list-0.178.0.json"));
        var result = document.RootElement.GetProperty("result").Deserialize(CodexJsonContext.Default.ModelListResult);
        return CodexModelMapper.Map(result!.Data!);
    }
}
