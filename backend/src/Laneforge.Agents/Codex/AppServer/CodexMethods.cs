using System.Text.Json;

namespace Laneforge.Agents.Codex.AppServer;

internal static class CodexMethods
{
    public const string Initialize = "initialize";
    public const string Initialized = "initialized";
    public const string ThreadStart = "thread/start";
    public const string ThreadResume = "thread/resume";
    public const string ThreadFork = "thread/fork";
    public const string ThreadDelete = "thread/delete";
    public const string ThreadUnsubscribe = "thread/unsubscribe";
    public const string ThreadLoadedList = "thread/loaded/list";
    public const string TurnStart = "turn/start";
    public const string TurnInterrupt = "turn/interrupt";
    public const string AccountRead = "account/read";
    public const string RateLimitsRead = "account/rateLimits/read";
    public const string HooksList = "hooks/list";
    public const string ConfigBatchWrite = "config/batchWrite";
    public const string ModelList = "model/list";

    public static CodexMethod Parse(ReadOnlySpan<byte> name) => name switch
    {
        _ when name.SequenceEqual("turn/started"u8) => CodexMethod.TurnStarted,
        _ when name.SequenceEqual("turn/completed"u8) => CodexMethod.TurnCompleted,
        _ when name.SequenceEqual("item/started"u8) => CodexMethod.ItemStarted,
        _ when name.SequenceEqual("item/completed"u8) => CodexMethod.ItemCompleted,
        _ when name.SequenceEqual("thread/tokenUsage/updated"u8) => CodexMethod.ThreadTokenUsageUpdated,
        _ when name.SequenceEqual("error"u8) => CodexMethod.Error,
        _ when name.SequenceEqual("account/rateLimits/updated"u8) => CodexMethod.AccountRateLimitsUpdated,
        _ when name.SequenceEqual("thread/status/changed"u8) => CodexMethod.ThreadStatusChanged,
        _ when name.SequenceEqual("thread/closed"u8) => CodexMethod.ThreadClosed,
        _ when name.SequenceEqual("item/commandExecution/requestApproval"u8) => CodexMethod.CommandExecutionRequestApproval,
        _ when name.SequenceEqual("item/fileChange/requestApproval"u8) => CodexMethod.FileChangeRequestApproval,
        _ when name.SequenceEqual("item/permissions/requestApproval"u8) => CodexMethod.PermissionsRequestApproval,
        _ when name.SequenceEqual("applyPatchApproval"u8) => CodexMethod.ApplyPatchApproval,
        _ when name.SequenceEqual("execCommandApproval"u8) => CodexMethod.ExecCommandApproval,
        _ => CodexMethod.Unknown
    };

    public static string ReadName(ReadOnlySpan<byte> message)
    {
        try
        {
            var reader = new Utf8JsonReader(message);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return string.Empty;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var isMethod = reader.ValueTextEquals("method"u8);
                reader.Read();
                if (isMethod && reader.TokenType == JsonTokenType.String)
                {
                    return reader.GetString() ?? string.Empty;
                }

                reader.Skip();
            }
        }
        catch (JsonException)
        {
        }

        return string.Empty;
    }
}
