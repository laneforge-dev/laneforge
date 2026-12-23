using System.Text.Json;
using Laneforge.Agents.Claude;
using Laneforge.Agents.Claude.Catalog;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Models.Catalog;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Testing.Fakes;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeModelSelectionTests
{
    private readonly CountingBufferPool _pool = new();

    [Fact]
    public void Arguments_pass_the_model_and_effort()
    {
        var options = new AgentSessionOptions("/work", "default", AgentSettings.Default) { Model = "opus", Effort = AgentEfforts.High };

        var arguments = ClaudeArguments.Managed(options, "session-1", ClaudeOpenMode.Resume);

        arguments.Should().ContainInConsecutiveOrder("--model", "opus");
        arguments.Should().ContainInConsecutiveOrder("--effort", "high");
        arguments.Should().ContainInConsecutiveOrder("--resume", "session-1");
    }

    [Fact]
    public void Arguments_without_a_model_keep_the_cli_default()
    {
        var arguments = ClaudeArguments.Managed(new AgentSessionOptions("/work", "default", AgentSettings.Default), null, ClaudeOpenMode.New);

        arguments.Should().NotContain("--model").And.NotContain("--effort");
    }

    [Fact]
    public void Set_model_request_uses_the_stream_json_control_shape()
    {
        using var message = ClaudeMessages.SetModelRequest(_pool, Guid.Empty, "sonnet");
        using var reset = ClaudeMessages.SetModelRequest(_pool, Guid.Empty, null);

        using var document = JsonDocument.Parse(message.Written);
        document.RootElement.GetProperty("type").GetString().Should().Be("control_request");
        var request = document.RootElement.GetProperty("request");
        request.GetProperty("subtype").GetString().Should().Be("set_model");
        request.GetProperty("model").GetString().Should().Be("sonnet");
        using var resetDocument = JsonDocument.Parse(reset.Written);
        resetDocument.RootElement.GetProperty("request").GetProperty("model").GetString().Should().Be("default");
    }

    [Fact]
    public void Effort_request_applies_the_effort_level_flag_setting()
    {
        using var message = ClaudeMessages.EffortRequest(_pool, Guid.Empty, AgentEfforts.Max);

        using var document = JsonDocument.Parse(message.Written);
        var request = document.RootElement.GetProperty("request");
        request.GetProperty("subtype").GetString().Should().Be("apply_flag_settings");
        request.GetProperty("settings").GetProperty("effortLevel").GetString().Should().Be("max");
    }

    [Fact]
    public async Task Catalog_lists_the_known_models_and_their_effort_levels()
    {
        var catalog = await new ClaudeModels().ListAsync(AgentSettings.Default, TestContext.Current.CancellationToken);

        catalog.DefaultEffortLevels.Should().Equal(AgentEfforts.All);
        catalog.Models.Select(model => model.Id).Should().Equal("fable", "opus", "sonnet", "haiku");
        catalog.Models.Select(model => model.DisplayName).Should().Equal("Fable 5.2", "Opus 5.5", "Sonnet 5.5", "Haiku 5.5");
        catalog.Models[0].EffortLevels.Should().Equal(AgentEfforts.Low, AgentEfforts.Medium, AgentEfforts.High, AgentEfforts.Max);
        catalog.Models[3].EffortLevels.Should().BeEmpty();
    }
}
