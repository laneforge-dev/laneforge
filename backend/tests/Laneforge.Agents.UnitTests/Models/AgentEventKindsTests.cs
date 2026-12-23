using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.Agents.Models.Launcher;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.Agents.UnitTests.Models;

public sealed class AgentEventKindsTests
{
    public static TheoryData<AgentEvent> Samples() =>
    [
        new PromptSent("Fix it", [new DeliveredAttachment(Guid.NewGuid(), "a.png", "image/png", 3, AttachmentDelivery.Native)]),
        new TextReceived("Done", [new AgentMediaCapture(AgentMediaKind.Image, AgentMediaSources.Tool | AgentMediaSources.Written, "a.png", "image/png", ReadOnlyMemory<byte>.Empty, "/tmp/a.png", null, 3)]),
        new ThinkingReceived("Hmm"),
        new ToolStarted(new AgentToolCall("tool-1", "Bash", AgentToolCategory.Command, "ls", null)),
        new ToolFinished("tool-1", "ok", false, null, []),
        new FileChanged("/repo/a.cs", "tool-1"),
        new StatusChanged(AgentStatus.Idle, "session-1", null),
        new UsageReported(new AgentUsage("model", 1, 2, 3, 4, 5, 6, 7, 8, "message-1", DateTimeOffset.UnixEpoch, "main"), new AgentCost(0.1, 0.2, AgentCostSource.Estimated)),
        new ErrorRaised("Agent.TurnFailed", "Broken", new Dictionary<string, string> { ["agentId"] = "claude" }),
        new RetryScheduled(Detail: "overloaded"),
        new InputRequested(new PendingInputRequest("request-1", PendingInputKind.Question, PendingInputAction.AnswerQuestions, null, null, null, null, null, null, false, false,
            [new PendingInputQuestion("Which?", "Header", true, [new PendingInputOption("A", null)])])),
        new InputClosed("request-1", PendingInputStatus.AnsweredElsewhere, new PendingInputResolution(PendingInputKind.Plan, PendingInputAction.ReviewPlan, "ExitPlanMode", "1. Read", new PendingInputAnswer(PendingInputDecision.Allow, "ok", "plan", new Dictionary<string, string>()))),
        new UsageLimitsReported(new UsageLimitReading(UsageLimitState.Available, "pro",
            [new UsageLimitWindow("5h", UsageLimitWindowKind.Session, "Session", 12.5, DateTimeOffset.UnixEpoch, 300)], new UsageLimitCredits(true, false, "5"), false, null)),
        new SessionCleared(),
        new ModeChanged(AgentModes.Plan),
        new TurnInterrupted()
    ];

    [Fact]
    public void Every_event_type_is_registered()
    {
        var registered = typeof(AgentEvent).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(attribute => attribute.DerivedType);
        var declared = typeof(AgentEvent).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(AgentEvent)) && !type.IsAbstract);

        registered.Should().BeEquivalentTo(declared);
    }

    [Fact]
    public void Kinds_are_unique_and_cover_every_event_type()
    {
        var registered = typeof(AgentEvent).GetCustomAttributes<JsonDerivedTypeAttribute>().ToList();

        AgentEventKinds.All.Should().OnlyHaveUniqueItems().And.HaveCount(registered.Count);
        AgentEventKinds.All.Should().BeEquivalentTo(registered.Select(attribute => (string)attribute.TypeDiscriminator!));
    }

    [Fact]
    public void Samples_cover_every_event_type()
    {
        Samples().Select(row => row.Data.GetType()).Should().BeEquivalentTo(
            typeof(AgentEvent).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(attribute => attribute.DerivedType));
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void Kind_matches_the_json_discriminator(AgentEvent agentEvent)
    {
        var json = JsonSerializer.Serialize(agentEvent, AgentEventJsonContext.Default.AgentEvent);

        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("kind").GetString().Should().Be(AgentEventKinds.Of(agentEvent));
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void Events_round_trip_through_the_json_context(AgentEvent agentEvent)
    {
        var json = JsonSerializer.Serialize(agentEvent, AgentEventJsonContext.Default.AgentEvent);

        var restored = JsonSerializer.Deserialize(json, AgentEventJsonContext.Default.AgentEvent);

        restored.Should().BeOfType(agentEvent.GetType());
        JsonSerializer.Serialize(restored!, AgentEventJsonContext.Default.AgentEvent).Should().Be(json);
    }

    [Fact]
    public void Media_content_is_not_serialized()
    {
        var media = new AgentMediaCapture(AgentMediaKind.File, AgentMediaSources.Sent, "a.txt", null, new byte[] { 1, 2, 3 }, null, null, null);

        var json = JsonSerializer.Serialize<AgentEvent>(new TextReceived("x", [media]), AgentEventJsonContext.Default.AgentEvent);

        json.Should().NotContain("content");
    }
}
