using System.Text.Json;
using System.Text.Json.Nodes;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static class ClaudePermissionResponses
{
    public const string DeniedMessage = "The user denied this in Laneforge.";
    public const string KeepPlanningMessage = "The user wants you to keep planning.";
    public const string DeclinedQuestionMessage = "The user declined to answer.";

    public static ClaudePermissionResult Create(ClaudePendingPermission pending, PendingInputAnswer answer)
    {
        if (answer.Decision == PendingInputDecision.Deny)
        {
            return new ClaudePermissionResult("deny", Message: DenyMessage(pending.Kind, answer.Message));
        }

        return pending.Kind switch
        {
            PendingInputKind.Question => new ClaudePermissionResult("allow", WithAnswers(pending.Input, answer.Answers)),
            PendingInputKind.Plan => new ClaudePermissionResult(
                "allow",
                Clone(pending.Input),
                SetMode(answer.PlanMode ?? AgentModes.AcceptEdits)),
            _ when answer.Decision == PendingInputDecision.AllowForSession
                   && pending.Suggestions.ValueKind == JsonValueKind.Array =>
                new ClaudePermissionResult("allow", Clone(pending.Input), ForSession(pending.Suggestions)),
            _ => new ClaudePermissionResult("allow", Clone(pending.Input))
        };
    }

    private static string DenyMessage(PendingInputKind kind, string? message)
    {
        if (message is { Length: > 0 } text)
        {
            return text;
        }

        return kind switch
        {
            PendingInputKind.Plan => KeepPlanningMessage,
            PendingInputKind.Question => DeclinedQuestionMessage,
            _ => DeniedMessage
        };
    }

    private static JsonElement Clone(JsonElement input) =>
        input.ValueKind == JsonValueKind.Object ? input.Clone() : ToElement(new JsonObject());

    private static JsonElement WithAnswers(JsonElement input, IReadOnlyDictionary<string, string> answers)
    {
        var node = input.ValueKind == JsonValueKind.Object
            ? JsonNode.Parse(input.GetRawText()) as JsonObject ?? []
            : [];
        JsonObject answerNode = [];
        foreach (var (question, value) in answers)
        {
            answerNode[question] = value;
        }

        node["answers"] = answerNode;
        return ToElement(node);
    }

    private static JsonElement ForSession(JsonElement suggestions)
    {
        JsonArray updates = [];
        foreach (var suggestion in suggestions.EnumerateArray())
        {
            if (JsonNode.Parse(suggestion.GetRawText()) is JsonObject update)
            {
                update["destination"] = "session";
                updates.Add((JsonNode)update);
            }
        }

        return ToElement(updates);
    }

    private static JsonElement SetMode(string mode) =>
        ToElement(new JsonArray(new JsonObject
        {
            ["type"] = "setMode",
            ["mode"] = mode,
            ["destination"] = "session"
        }));

    private static JsonElement ToElement(JsonNode node)
    {
        using var document = JsonDocument.Parse(node.ToJsonString());
        return document.RootElement.Clone();
    }
}
