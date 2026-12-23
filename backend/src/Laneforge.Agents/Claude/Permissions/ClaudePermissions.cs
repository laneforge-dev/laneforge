using System.Text;
using System.Text.Json;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Protocol.Permissions;
using Laneforge.Agents.Common.Json;
using Laneforge.Agents.Common.Media;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Claude.Permissions;

internal static class ClaudePermissions
{
    public const string AskUserQuestionTool = "AskUserQuestion";
    public const string ExitPlanModeTool = "ExitPlanMode";
    public const string DeniedMessage = "The user denied this in Laneforge.";
    public const string KeepPlanningMessage = "The user wants you to keep planning.";
    public const string DeclinedQuestionMessage = "The user declined to answer.";
    public const string HookDeclinedMessage = "The user declined in Laneforge.";

    public static PendingInputKind KindOf(string toolName) => toolName switch
    {
        AskUserQuestionTool => PendingInputKind.Question,
        ExitPlanModeTool => PendingInputKind.Plan,
        _ => PendingInputKind.Approval
    };

    public static PendingInputRequest ToRequest(
        string requestId,
        string toolName,
        string? toolUseId,
        ReadOnlySpan<byte> input,
        ReadOnlySpan<byte> suggestions,
        string? decisionReason,
        bool isSubagent)
    {
        if (!JsonLine.TryRead(input, ClaudeJsonContext.Default.ClaudePermissionToolInput, out var toolInput))
        {
            toolInput = new ClaudePermissionToolInput();
        }

        var kind = KindOf(toolName);
        var questions = kind == PendingInputKind.Question ? Questions(toolInput) : [];
        var description = Describe(toolName, toolInput, input);
        return new PendingInputRequest(
            requestId,
            kind,
            description.Action,
            description.Detail,
            decisionReason ?? (description.Detail == toolInput.Description ? null : toolInput.Description),
            null,
            toolName,
            toolUseId,
            JsonLine.LooksLikeObject(JsonLine.Trim(input)) ? Encoding.UTF8.GetString(input) : null,
            kind == PendingInputKind.Approval && HasEntries(suggestions),
            isSubagent,
            questions)
        {
            CanAllowWholeTool = kind == PendingInputKind.Approval && AllowsWholeTool(suggestions, toolName)
        };
    }

    public static bool WriteResult(
        Utf8JsonWriter writer,
        ClaudePermissionChannel channel,
        PendingInputKind kind,
        ReadOnlySpan<byte> input,
        ReadOnlySpan<byte> suggestions,
        PendingInputAnswer answer)
    {
        var allowed = answer.Decision != PendingInputDecision.Deny;
        if (channel == ClaudePermissionChannel.Hook)
        {
            if (allowed && kind == PendingInputKind.Plan)
            {
                return false;
            }

            writer.WriteStartObject();
            writer.WriteStartObject("hookSpecificOutput"u8);
            writer.WriteString("hookEventName"u8, "PermissionRequest"u8);
            writer.WritePropertyName("decision"u8);
        }

        writer.WriteStartObject();
        writer.WriteString("behavior"u8, allowed ? "allow"u8 : "deny"u8);
        if (!allowed)
        {
            writer.WriteString("message"u8, channel == ClaudePermissionChannel.Hook && UserDenial.Reason(answer) is null
                ? HookDeclinedMessage
                : DenyMessage(kind, answer));
        }
        else if (kind == PendingInputKind.Question)
        {
            writer.WriteStartObject("updatedInput"u8);
            JsonCopy.WritePropertiesExcept(writer, input, "answers"u8);
            writer.WriteStartObject("answers"u8);
            foreach (var (question, value) in answer.Answers)
            {
                writer.WriteString(question, value);
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }
        else if (channel == ClaudePermissionChannel.Stdio)
        {
            writer.WritePropertyName("updatedInput"u8);
            WriteInput(writer, input);
            if (kind == PendingInputKind.Plan)
            {
                writer.WriteStartArray("updatedPermissions"u8);
                writer.WriteStartObject();
                writer.WriteString("type"u8, "setMode"u8);
                writer.WriteString("mode"u8, answer.PlanMode ?? AgentModes.AcceptEdits);
                writer.WriteString("destination"u8, "session"u8);
                writer.WriteEndObject();
                writer.WriteEndArray();
            }
            else if (answer.Decision == PendingInputDecision.AllowForSession && IsArray(suggestions))
            {
                WriteSessionSuggestions(writer, suggestions, onlyAddRules: false);
            }
        }
        else if (answer.Decision == PendingInputDecision.AllowForSession && IsArray(suggestions))
        {
            WriteSessionSuggestions(writer, suggestions, onlyAddRules: true);
        }

        writer.WriteEndObject();
        if (channel == ClaudePermissionChannel.Hook)
        {
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return true;
    }

    private static string DenyMessage(PendingInputKind kind, PendingInputAnswer answer)
    {
        if (UserDenial.Reason(answer) is { } reason)
        {
            return UserDenial.Frame(kind, reason);
        }

        return kind switch
        {
            PendingInputKind.Plan => KeepPlanningMessage,
            PendingInputKind.Question => DeclinedQuestionMessage,
            _ => DeniedMessage
        };
    }

    private static void WriteInput(Utf8JsonWriter writer, ReadOnlySpan<byte> input)
    {
        if (JsonLine.LooksLikeObject(JsonLine.Trim(input)))
        {
            writer.WriteRawValue(input, skipInputValidation: true);
            return;
        }

        writer.WriteStartObject();
        writer.WriteEndObject();
    }

    private static void WriteSessionSuggestions(Utf8JsonWriter writer, ReadOnlySpan<byte> suggestions, bool onlyAddRules)
    {
        using var document = JsonDocument.Parse(suggestions.ToArray());
        writer.WriteStartArray("updatedPermissions"u8);
        foreach (var suggestion in document.RootElement.EnumerateArray())
        {
            if (suggestion.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (onlyAddRules && !IsAllowRule(suggestion))
            {
                continue;
            }

            writer.WriteStartObject();
            foreach (var property in suggestion.EnumerateObject())
            {
                if (!property.NameEquals("destination"u8))
                {
                    property.WriteTo(writer);
                }
            }

            writer.WriteString("destination"u8, "session"u8);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static bool IsArray(ReadOnlySpan<byte> json)
    {
        var trimmed = JsonLine.Trim(json);
        return trimmed.Length > 0 && trimmed[0] == (byte)'[';
    }

    private static string? SharedPath(ReadOnlySpan<byte> input)
    {
        if (!JsonLine.LooksLikeObject(JsonLine.Trim(input)))
        {
            return null;
        }

        using var document = JsonDocument.Parse(input.ToArray());
        return SharedMediaResults.PathArgument(document.RootElement);
    }

    private static bool AllowsWholeTool(ReadOnlySpan<byte> suggestions, string toolName)
    {
        if (!IsArray(suggestions))
        {
            return false;
        }

        using var document = JsonDocument.Parse(suggestions.ToArray());
        foreach (var suggestion in document.RootElement.EnumerateArray())
        {
            if (suggestion.ValueKind != JsonValueKind.Object
                || !IsAllowRule(suggestion)
                || !suggestion.TryGetProperty("rules", out var rules)
                || rules.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var rule in rules.EnumerateArray())
            {
                if (rule.ValueKind == JsonValueKind.Object
                    && JsonElementReader.String(rule, "toolName") == toolName
                    && !rule.TryGetProperty("ruleContent", out _))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsAllowRule(JsonElement suggestion) =>
        JsonElementReader.String(suggestion, "type") == "addRules" && JsonElementReader.String(suggestion, "behavior") == "allow";

    private static bool HasEntries(ReadOnlySpan<byte> json)
    {
        if (!IsArray(json))
        {
            return false;
        }

        var reader = new Utf8JsonReader(json);
        return reader.Read() && reader.Read() && reader.TokenType != JsonTokenType.EndArray;
    }

    private static ClaudePermissionDescription Describe(string toolName, ClaudePermissionToolInput input, ReadOnlySpan<byte> rawInput) =>
        toolName switch
        {
            AskUserQuestionTool => new(PendingInputAction.AnswerQuestions, null),
            ExitPlanModeTool => new(PendingInputAction.ReviewPlan, input.Plan),
            "Bash" => new(PendingInputAction.RunCommand, input.Command),
            "Edit" or "MultiEdit" => new(PendingInputAction.EditFile, input.FilePath),
            "Write" => new(PendingInputAction.WriteFile, input.FilePath),
            "NotebookEdit" => new(PendingInputAction.EditFile, input.NotebookPath),
            "WebFetch" => new(PendingInputAction.FetchPage, input.Url),
            "WebSearch" => new(PendingInputAction.SearchWeb, input.Query),
            _ when SharedMediaResults.IsOwnShareFileTool(toolName) => new(PendingInputAction.UseTool, SharedPath(rawInput)),
            _ => new(PendingInputAction.UseTool, input.Description)
        };

    private static List<PendingInputQuestion> Questions(ClaudePermissionToolInput input)
    {
        var questions = new List<PendingInputQuestion>();
        if (input.Questions is not { } source)
        {
            return questions;
        }

        foreach (var question in source)
        {
            if (question.Question is not { Length: > 0 } text)
            {
                continue;
            }

            var options = new List<PendingInputOption>();
            if (question.Options is { } choices)
            {
                foreach (var option in choices)
                {
                    if (option.Label is { Length: > 0 } label)
                    {
                        options.Add(new PendingInputOption(label, option.Description));
                    }
                }
            }

            questions.Add(new PendingInputQuestion(text, question.Header, question.MultiSelect == true, options));
        }

        return questions;
    }
}
