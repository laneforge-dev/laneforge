using System.Buffers;
using System.Text;
using System.Text.Json;
using Laneforge.Agents.Claude.Permissions;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudePermissionsTests
{
    private const string Suggestions =
        """[{"type":"addRules","behavior":"allow","rules":[{"toolName":"Bash"}],"destination":"localSettings"},{"type":"setMode","mode":"acceptEdits","destination":"session"}]""";

    [Theory]
    [InlineData("Bash", """{"command":"ls"}""", PendingInputKind.Approval, PendingInputAction.RunCommand, "ls")]
    [InlineData("Edit", """{"file_path":"a.cs"}""", PendingInputKind.Approval, PendingInputAction.EditFile, "a.cs")]
    [InlineData("Write", """{"file_path":"a.cs"}""", PendingInputKind.Approval, PendingInputAction.WriteFile, "a.cs")]
    [InlineData("WebFetch", """{"url":"https://example.com"}""", PendingInputKind.Approval, PendingInputAction.FetchPage, "https://example.com")]
    [InlineData("ExitPlanMode", """{"plan":"1. Do it"}""", PendingInputKind.Plan, PendingInputAction.ReviewPlan, "1. Do it")]
    [InlineData("mcp__x__y", """{"description":"Call it"}""", PendingInputKind.Approval, PendingInputAction.UseTool, "Call it")]
    public void Request_describes_the_tool(string tool, string input, PendingInputKind kind, PendingInputAction action, string detail)
    {
        var request = ClaudePermissions.ToRequest("r", tool, "t", Encoding.UTF8.GetBytes(input), default, null, false);

        (request.Kind, request.Action, request.Detail).Should().Be((kind, action, detail));
    }

    [Fact]
    public void Questions_keep_options_and_skip_empty_entries()
    {
        var request = ClaudePermissions.ToRequest(
            "r",
            "AskUserQuestion",
            null,
            """{"questions":[{"question":"Which?","header":"H","multiSelect":true,"options":[{"label":"A","description":"a"},{"label":""}]},{"question":""}]}"""u8,
            "[{}]"u8,
            null,
            false);

        var question = request.Questions.Should().ContainSingle().Which;
        question.MultiSelect.Should().BeTrue();
        question.Options.Should().ContainSingle().Which.Label.Should().Be("A");
    }

    [Fact]
    public void Allow_returns_the_unchanged_input()
    {
        var result = Write(ClaudePermissionChannel.Stdio, PendingInputKind.Approval, PendingInputDecision.Allow);

        result.GetProperty("behavior").GetString().Should().Be("allow");
        result.GetProperty("updatedInput").GetProperty("command").GetString().Should().Be("ls");
        result.TryGetProperty("updatedPermissions", out _).Should().BeFalse();
    }

    [Fact]
    public void Allow_for_session_never_writes_to_the_settings_of_the_user()
    {
        var updates = Write(ClaudePermissionChannel.Stdio, PendingInputKind.Approval, PendingInputDecision.AllowForSession).GetProperty("updatedPermissions");

        updates.EnumerateArray().Select(update => update.GetProperty("destination").GetString()).Should().Equal("session", "session");
    }

    [Fact]
    public void Hook_session_rules_contain_only_added_allow_rules()
    {
        var decision = Write(ClaudePermissionChannel.Hook, PendingInputKind.Approval, PendingInputDecision.AllowForSession)
            .GetProperty("hookSpecificOutput").GetProperty("decision");

        var updates = decision.GetProperty("updatedPermissions");
        updates.GetArrayLength().Should().Be(1);
        updates[0].GetProperty("type").GetString().Should().Be("addRules");
        updates[0].GetProperty("destination").GetString().Should().Be("session");
        decision.TryGetProperty("updatedInput", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(PendingInputKind.Approval, null, ClaudePermissions.DeniedMessage)]
    [InlineData(PendingInputKind.Plan, null, ClaudePermissions.KeepPlanningMessage)]
    [InlineData(PendingInputKind.Question, "", ClaudePermissions.DeclinedQuestionMessage)]
    [InlineData(PendingInputKind.Approval, "use rg", "use rg")]
    public void Deny_tells_the_agent_why(PendingInputKind kind, string? message, string expected)
    {
        var result = Write(ClaudePermissionChannel.Stdio, kind, PendingInputDecision.Deny, message);

        result.GetProperty("behavior").GetString().Should().Be("deny");
        result.GetProperty("message").GetString().Should().Be(expected);
        result.TryGetProperty("updatedInput", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(null, "acceptEdits")]
    [InlineData("default", "default")]
    public void Approved_plan_switches_the_mode_for_the_session(string? mode, string expected)
    {
        var update = Write(ClaudePermissionChannel.Stdio, PendingInputKind.Plan, PendingInputDecision.Allow, planMode: mode).GetProperty("updatedPermissions")[0];

        update.GetProperty("type").GetString().Should().Be("setMode");
        update.GetProperty("mode").GetString().Should().Be(expected);
        update.GetProperty("destination").GetString().Should().Be("session");
    }

    [Fact]
    public void Plan_cannot_be_approved_through_the_hook()
    {
        var output = new ArrayBufferWriter<byte>();
        using var writer = new Utf8JsonWriter(output);

        ClaudePermissions.WriteResult(writer, ClaudePermissionChannel.Hook, PendingInputKind.Plan, "{}"u8, default, Answer(PendingInputDecision.Allow)).Should().BeFalse();

        writer.Flush();
        output.WrittenCount.Should().Be(0);
    }

    [Fact]
    public void Answers_replace_the_ones_in_the_question_input()
    {
        var output = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(output))
        {
            ClaudePermissions.WriteResult(
                writer,
                ClaudePermissionChannel.Stdio,
                PendingInputKind.Question,
                """{"questions":[],"answers":{"old":"x"}}"""u8,
                default,
                new PendingInputAnswer(PendingInputDecision.Allow, null, null, new Dictionary<string, string> { ["Which?"] = "A" }));
        }

        using var document = JsonDocument.Parse(output.WrittenMemory);
        var input = document.RootElement.GetProperty("updatedInput");
        input.TryGetProperty("questions", out _).Should().BeTrue();
        input.GetProperty("answers").EnumerateObject().Select(answer => (answer.Name, answer.Value.GetString())).Should().Equal(("Which?", "A"));
    }

    private static PendingInputAnswer Answer(PendingInputDecision decision, string? message = null, string? planMode = null) =>
        new(decision, message, planMode, new Dictionary<string, string>());

    private static JsonElement Write(ClaudePermissionChannel channel, PendingInputKind kind, PendingInputDecision decision, string? message = null, string? planMode = null)
    {
        var output = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(output))
        {
            ClaudePermissions.WriteResult(writer, channel, kind, """{"command":"ls"}"""u8, Encoding.UTF8.GetBytes(Suggestions), Answer(decision, message, planMode)).Should().BeTrue();
        }

        using var document = JsonDocument.Parse(output.WrittenMemory);
        return document.RootElement.Clone();
    }
}
