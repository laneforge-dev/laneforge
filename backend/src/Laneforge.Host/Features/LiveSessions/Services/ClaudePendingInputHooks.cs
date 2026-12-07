using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Core.PendingInputs.Models;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Options;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.LiveSessions.Services;

[ScopedService]
internal sealed class ClaudePendingInputHooks(
    ILaneforgeDatabase database,
    ObservedSessionIngestor ingestor,
    PendingInputService pendingInputs,
    IOptions<LiveSessionOptions> options)
{
    public async Task<string?> HandleAsync(ClaudePendingInputHookContract hook, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(hook.SessionId))
        {
            return null;
        }

        var session = await database.AgentSessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, hook.SessionId, cancellationToken);
        if (session is null && hook.Event is "PermissionRequest" or "Elicitation" or "Notification")
        {
            await ingestor.ScanAsync(cancellationToken);
            session = await database.AgentSessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, hook.SessionId, cancellationToken);
        }

        if (session is not { Kind: AgentSessionKind.Observed })
        {
            return null;
        }

        switch (hook.Event)
        {
            case "PermissionRequest":
                return await RequestPermissionAsync(session.Id, hook, cancellationToken);
            case "PostToolUse":
            case "PostToolUseFailure":
            case "PermissionDenied":
                await ResolveToolAsync(session.Id, hook);
                break;
            case "Elicitation":
                await RegisterNoticeAsync(session.Id, hook, PendingInputKind.Elicitation, "MCP server needs input");
                break;
            case "ElicitationResult":
                await ResolveAsync(session.Id, PendingInputStatus.AnsweredElsewhere,
                    request => request.Kind == PendingInputKind.Elicitation && request.RequestId == NoticeId(hook));
                break;
            case "Notification" when hook.NotificationType == "idle_prompt":
                await RegisterNoticeAsync(session.Id, hook, PendingInputKind.Idle, "Claude is waiting for a prompt");
                break;
            case "UserPromptSubmit":
            case "Stop":
                await ResolveAsync(session.Id, PendingInputStatus.AnsweredElsewhere, _ => true);
                break;
            case "SessionEnd":
                await ResolveAsync(session.Id, PendingInputStatus.SessionEnded, _ => true);
                break;
        }

        return null;
    }

    private async Task<string?> RequestPermissionAsync(
        Guid sessionId,
        ClaudePendingInputHookContract hook,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(hook.ToolName) || hook.ToolInput.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var kind = hook.ToolName switch
        {
            "AskUserQuestion" => PendingInputKind.Question,
            "ExitPlanMode" => PendingInputKind.Plan,
            _ => PendingInputKind.Approval
        };
        var questions = kind == PendingInputKind.Question ? ReadQuestions(hook.ToolInput) : [];
        if (kind == PendingInputKind.Question && questions.Count == 0)
        {
            return null;
        }

        var canAllowForSession = kind == PendingInputKind.Approval
                                 && hook.PermissionSuggestions.ValueKind == JsonValueKind.Array
                                 && hook.PermissionSuggestions.EnumerateArray().Any(IsSessionSuggestion);
        var request = new PendingInputRequest(
            hook.ToolUseId ?? Guid.NewGuid().ToString("N"),
            kind,
            kind switch
            {
                PendingInputKind.Question => "Claude has a question",
                PendingInputKind.Plan => "Review Claude's plan",
                _ => $"Allow {hook.ToolName}?"
            },
            Detail: kind == PendingInputKind.Plan ? StringField(hook.ToolInput, "plan") : null,
            ToolName: hook.ToolName,
            ToolUseId: hook.ToolUseId,
            ToolInput: hook.ToolInput.GetRawText(),
            CanAllowForSession: canAllowForSession,
            IsSubagent: hook.AgentId is not null)
        {
            Questions = questions
        };
        var pending = await pendingInputs.RegisterAsync(sessionId, PendingInputSource.Hook, request);
        try
        {
            var answer = await pendingInputs.WaitForAnswerAsync(pending.Id, options.Value.PendingInputTimeout, cancellationToken);
            return answer is null ? null : FormatDecision(hook, kind, answer);
        }
        finally
        {
            await pendingInputs.ResolveAsync(pending.Id, PendingInputStatus.Cancelled);
        }
    }

    private async Task RegisterNoticeAsync(Guid sessionId, ClaudePendingInputHookContract hook, PendingInputKind kind, string title)
    {
        var id = NoticeId(hook);
        if (pendingInputs.OpenFor(sessionId).Any(entry =>
                entry.Source == PendingInputSource.Hook && entry.Request.Kind == kind && entry.Request.RequestId == id))
        {
            return;
        }

        await pendingInputs.RegisterAsync(sessionId, PendingInputSource.Hook, new PendingInputRequest(id, kind, title, hook.Message));
    }

    private static string NoticeId(ClaudePendingInputHookContract hook) =>
        hook.ElicitationId ?? hook.McpServerName ?? "idle";

    private async Task ResolveToolAsync(Guid sessionId, ClaudePendingInputHookContract hook)
    {
        var entry = pendingInputs.OpenFor(sessionId).FirstOrDefault(entry =>
            entry.Source == PendingInputSource.Hook && entry.Request.ToolName == hook.ToolName
            && (entry.Request.ToolUseId is { } toolUseId
                ? toolUseId == hook.ToolUseId
                : SameInput(entry.Request.ToolInput, hook.ToolInput)));
        if (entry is not null)
        {
            await pendingInputs.ResolveAsync(entry.Id, PendingInputStatus.AnsweredElsewhere);
        }
    }

    private async Task ResolveAsync(Guid sessionId, PendingInputStatus status, Func<PendingInputRequest, bool> matches)
    {
        foreach (var entry in pendingInputs.OpenFor(sessionId).Where(entry =>
                     entry.Source == PendingInputSource.Hook && matches(entry.Request)))
        {
            await pendingInputs.ResolveAsync(entry.Id, status);
        }
    }

    private static bool SameInput(string? original, JsonElement current)
    {
        if (original is null || current.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        using var parsed = JsonDocument.Parse(original);
        return JsonElement.DeepEquals(parsed.RootElement, current);
    }

    private static IReadOnlyList<PendingInputQuestion> ReadQuestions(JsonElement input)
    {
        if (!input.TryGetProperty("questions", out var questions) || questions.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return [.. questions.EnumerateArray()
            .Where(question => StringField(question, "question") is not null)
            .Select(question => new PendingInputQuestion(
                StringField(question, "question")!,
                StringField(question, "header"),
                question.TryGetProperty("multiSelect", out var multi) && multi.ValueKind == JsonValueKind.True,
                question.TryGetProperty("options", out var choices) && choices.ValueKind == JsonValueKind.Array
                    ? [.. choices.EnumerateArray()
                        .Where(choice => StringField(choice, "label") is not null)
                        .Select(choice => new PendingInputOption(StringField(choice, "label")!, StringField(choice, "description")))]
                    : []))];
    }

    private static string? FormatDecision(
        ClaudePendingInputHookContract hook,
        PendingInputKind kind,
        PendingInputAnswer answer)
    {
        var allowed = answer.Decision != PendingInputDecision.Deny;
        if (allowed && kind == PendingInputKind.Plan)
        {
            return null;
        }

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteStartObject("hookSpecificOutput");
            writer.WriteString("hookEventName", "PermissionRequest");
            writer.WriteStartObject("decision");
            writer.WriteString("behavior", allowed ? "allow" : "deny");
            if (!allowed)
            {
                writer.WriteString("message", answer.Message ?? "The user declined in Laneforge.");
            }
            else if (kind == PendingInputKind.Question)
            {
                var updated = JsonNode.Parse(hook.ToolInput.GetRawText())!.AsObject();
                var answers = new JsonObject();
                foreach (var (question, value) in answer.Answers)
                {
                    answers[question] = value;
                }

                updated["answers"] = answers;
                writer.WritePropertyName("updatedInput");
                updated.WriteTo(writer);
            }
            else if (answer.Decision == PendingInputDecision.AllowForSession
                     && hook.PermissionSuggestions.ValueKind == JsonValueKind.Array)
            {
                writer.WriteStartArray("updatedPermissions");
                foreach (var suggestion in hook.PermissionSuggestions.EnumerateArray().Where(IsSessionSuggestion))
                {
                    writer.WriteStartObject();
                    foreach (var property in suggestion.EnumerateObject().Where(property => property.Name != "destination"))
                    {
                        property.WriteTo(writer);
                    }

                    writer.WriteString("destination", "session");
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }

    private static bool IsSessionSuggestion(JsonElement suggestion) =>
        StringField(suggestion, "type") == "addRules" && StringField(suggestion, "behavior") == "allow";

    private static string? StringField(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
