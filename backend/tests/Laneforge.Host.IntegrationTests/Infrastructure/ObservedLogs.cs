using System.Text.Json;
using System.Text.RegularExpressions;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class ObservedLogs
{
    public static string ClaudeLogPath(string projectsPath, string cwd, string sessionId)
    {
        var folder = Path.Combine(projectsPath, Regex.Replace(cwd, "[^A-Za-z0-9]", "-"));
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{sessionId}.jsonl");
    }

    /// <summary>
    /// Writes a log that is already old when the host first sees it: the content goes to a name the scanner ignores,
    /// gets its timestamp, and only then moves into place, so no scan can import it with a fresh write time.
    /// </summary>
    public static async Task WriteOldLogAsync(string path, string content, TimeSpan age, CancellationToken cancellationToken)
    {
        var staging = path + ".staging";
        await File.WriteAllTextAsync(staging, content, cancellationToken);
        File.SetLastWriteTimeUtc(staging, DateTime.UtcNow - age);
        File.Move(staging, path);
    }

    public static string ClaudeUser(string sessionId, string cwd, string text) =>
        $$$$"""{"type":"user","cwd":"{{{{Escape(cwd)}}}}","sessionId":"{{{{sessionId}}}}","isSidechain":false,"message":{"role":"user","content":"{{{{text}}}}"}}""" + "\n";

    public static string ClaudeStopHookFeedback(string sessionId, string cwd, string reason) =>
        JsonSerializer.Serialize(
            new Dictionary<string, object>
            {
                ["type"] = "user",
                ["cwd"] = cwd,
                ["sessionId"] = sessionId,
                ["isMeta"] = true,
                ["message"] = new Dictionary<string, string> { ["role"] = "user", ["content"] = $"Stop hook feedback:\n{reason}" }
            },
            ObservedLogJsonContext.Default.DictionaryStringObject) + "\n";

    public static string ClaudeAssistant(string sessionId, string cwd, string text) =>
        $$$$"""{"type":"assistant","cwd":"{{{{Escape(cwd)}}}}","sessionId":"{{{{sessionId}}}}","isSidechain":false,"message":{"role":"assistant","content":[{"type":"text","text":"{{{{text}}}}"}]}}""" + "\n";

    public static string ClaudeFinalAssistant(string sessionId, string cwd, string text) =>
        $$$$"""{"type":"assistant","cwd":"{{{{Escape(cwd)}}}}","sessionId":"{{{{sessionId}}}}","isSidechain":false,"message":{"role":"assistant","content":[{"type":"text","text":"{{{{text}}}}"}],"stop_reason":"end_turn"}}""" + "\n";

    public static string ClaudeBash(string sessionId, string cwd, string toolUseId, string command) =>
        $$$$"""{"type":"assistant","cwd":"{{{{Escape(cwd)}}}}","sessionId":"{{{{sessionId}}}}","isSidechain":false,"message":{"role":"assistant","content":[{"type":"tool_use","id":"{{{{toolUseId}}}}","name":"Bash","input":{"command":"{{{{command}}}}"}}]}}""" + "\n";

    public static string ClaudeToolResult(string sessionId, string cwd, string toolUseId, bool isError, string content = "done") =>
        $$$$"""{"type":"user","cwd":"{{{{Escape(cwd)}}}}","sessionId":"{{{{sessionId}}}}","isSidechain":false,"message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"{{{{toolUseId}}}}","content":"{{{{content}}}}","is_error":{{{{(isError ? "true" : "false")}}}}}]}}""" + "\n";

    public static string ClaudeCost(string sessionId, double cost) =>
        "{\"type\":\"cost-state\",\"totalCostUSD\":" + cost.ToString(System.Globalization.CultureInfo.InvariantCulture)
        + ",\"sessionId\":\"" + sessionId + "\"}\n";

    public static string CodexRolloutPath(string sessionsPath, string threadId)
    {
        var folder = Path.Combine(sessionsPath, "2026", "11", "22");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"rollout-2026-11-22T10-00-00-{threadId}.jsonl");
    }

    public static string CodexMeta(string threadId, string cwd) =>
        $$$$"""{"timestamp":"2026-11-22T10:00:00Z","type":"session_meta","ordinal":0,"payload":{"id":"{{{{threadId}}}}","cwd":"{{{{Escape(cwd)}}}}","cli_version":"0.171.0"}}""" + "\n";

    public static string CodexMessage(string role, string text)
    {
        var serializedText = JsonSerializer.Serialize(text, ObservedLogJsonContext.Default.String);
        return $$$$"""{"timestamp":"t","type":"response_item","ordinal":1,"payload":{"type":"message","role":"{{{{role}}}}","content":[{"type":"{{{{(role == "user" ? "input_text" : "output_text")}}}}","text":{{{{serializedText}}}}}]}}""" + "\n";
    }

    public static string CodexTaskComplete() =>
        """{"timestamp":"t","type":"event_msg","ordinal":2,"payload":{"type":"task_complete","turn_id":"turn-1"}}""" + "\n";

    private static string Escape(string value) => JsonEncodedText.Encode(value).Value;
}
