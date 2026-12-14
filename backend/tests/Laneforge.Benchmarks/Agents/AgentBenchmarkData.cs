using System.Text;

namespace Laneforge.Benchmarks.Agents;

internal static class AgentBenchmarkData
{
    public const int MessageCount = 10_000;
    public const int TranscriptSize = 20 * 1024 * 1024;

    private static readonly string LargeOutput = Escape(string.Join('\n', Enumerable.Range(0, 400).Select(index => $"line {index}: {new string('x', 40)}")));

    public static IReadOnlyList<string> ClaudeStream()
    {
        var lines = new List<string>(MessageCount);
        for (var index = 0; lines.Count < MessageCount; index++)
        {
            lines.Add($$$$$"""{"type":"assistant","message":{"id":"msg_{{{{{index}}}}}","role":"assistant","model":"claude-sonnet-5-5","content":[{"type":"text","text":"Working on step {{{{{index}}}}} of the change."}]},"session_id":"s"}""");
            lines.Add($$$$$"""{"type":"assistant","message":{"id":"msg_{{{{{index}}}}}t","role":"assistant","model":"claude-sonnet-5-5","content":[{"type":"tool_use","id":"toolu_{{{{{index}}}}}","name":"Bash","input":{"command":"ls -la src/{{{{{index}}}}}","description":"List files"}}]},"session_id":"s"}""");
            lines.Add($$$$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{index}}}}}","content":"{{{{{LargeOutput}}}}}","is_error":false}]},"session_id":"s"}""");
            lines.Add($$$$$"""{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.01,"usage":{"input_tokens":10,"output_tokens":5,"cache_read_input_tokens":1000},"result":"done","session_id":"s"}""");
        }

        return lines;
    }

    public static IReadOnlyList<string> CodexMessages()
    {
        var lines = new List<string>(MessageCount);
        for (var index = 0; lines.Count < MessageCount; index++)
        {
            for (var delta = 0; delta < 7; delta++)
            {
                lines.Add($$$$$"""{"method":"item/agentMessage/delta","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","itemId":"m-{{{{{index}}}}}","delta":"word {{{{{delta}}}}} "}}""");
            }

            lines.Add($$$$$"""{"method":"item/completed","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","item":{"type":"agentMessage","id":"m-{{{{{index}}}}}","text":"Finished step {{{{{index}}}}}."}}}""");
            lines.Add($$$$$"""{"method":"item/completed","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","item":{"type":"commandExecution","id":"cmd-{{{{{index}}}}}","command":"ls -la","cwd":"/repo","status":"completed","aggregatedOutput":"{{{{{LargeOutput}}}}}","exitCode":0,"durationMs":12,"commandActions":[]}}}""");
            lines.Add($$$$$"""{"method":"thread/tokenUsage/updated","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","tokenUsage":{"total":{"inputTokens":{{{{{1000 + index}}}}},"cachedInputTokens":400,"outputTokens":{{{{{50 + index}}}}},"reasoningOutputTokens":5},"last":{"inputTokens":600},"modelContextWindow":272000}}}""");
        }

        return lines;
    }

    public static string WriteClaudeTranscript(string directory)
    {
        var path = Path.Combine(directory, "claude-session.jsonl");
        var builder = new StringBuilder(TranscriptSize + 64 * 1024);
        for (var index = 0; builder.Length < TranscriptSize; index++)
        {
            builder.Append($$$$$"""{"type":"user","sessionId":"s","cwd":"/repo","isSidechain":false,"timestamp":"2026-11-24T10:00:00Z","message":{"role":"user","content":"step {{{{{index}}}}}"}}""").Append('\n');
            builder.Append($$$$$"""{"type":"assistant","sessionId":"s","cwd":"/repo","isSidechain":false,"timestamp":"2026-11-24T10:00:01Z","message":{"id":"msg_{{{{{index}}}}}","model":"claude-sonnet-5-5","content":[{"type":"tool_use","id":"toolu_{{{{{index}}}}}","name":"Read","input":{"file_path":"/repo/file{{{{{index}}}}}.cs"}}],"usage":{"input_tokens":10,"output_tokens":5,"cache_read_input_tokens":1000,"cache_creation_input_tokens":200}}}""").Append('\n');
            builder.Append($$$$$"""{"type":"user","sessionId":"s","cwd":"/repo","isSidechain":false,"timestamp":"2026-11-24T10:00:02Z","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{index}}}}}","content":"{{{{{LargeOutput}}}}}"}]}}""").Append('\n');
        }

        File.WriteAllText(path, builder.ToString());
        return path;
    }

    public static string WriteCodexRollout(string directory)
    {
        var path = Path.Combine(directory, "rollout-2026-11-24T09-00-00-thread-1.jsonl");
        var builder = new StringBuilder(TranscriptSize + 64 * 1024);
        builder.Append("""{"timestamp":"2026-11-24T09:00:00Z","type":"session_meta","payload":{"id":"thread-1","cwd":"/repo"}}""").Append('\n');
        builder.Append("""{"timestamp":"2026-11-24T09:00:00Z","type":"turn_context","payload":{"cwd":"/repo","model":"gpt-5-codex"}}""").Append('\n');
        for (var index = 0; builder.Length < TranscriptSize; index++)
        {
            builder.Append($$$$$"""{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"step {{{{{index}}}}}"}]}}""").Append('\n');
            builder.Append($$$$$"""{"timestamp":"t","type":"response_item","payload":{"type":"function_call","name":"exec_command","arguments":"{\"cmd\":[\"bash\",\"-lc\",\"ls -la\"],\"workdir\":\"/repo\"}","call_id":"call-{{{{{index}}}}}"}}""").Append('\n');
            builder.Append($$$$$"""{"timestamp":"t","type":"response_item","payload":{"type":"function_call_output","call_id":"call-{{{{{index}}}}}","output":"Exit code: 0\nWall time: 0.1 seconds\nOutput:\n{{{{{LargeOutput}}}}}"}}""").Append('\n');
            builder.Append($$$$$"""{"timestamp":"t","type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":{{{{{1000 * (index + 1)}}}}},"cached_input_tokens":400,"output_tokens":{{{{{100 * (index + 1)}}}}},"reasoning_output_tokens":0,"total_tokens":1},"last_token_usage":{"input_tokens":1000,"cached_input_tokens":0,"output_tokens":100,"reasoning_output_tokens":0,"total_tokens":1100},"model_context_window":272000}}}""").Append('\n');
        }

        File.WriteAllText(path, builder.ToString());
        return path;
    }

    private static string Escape(string text) => text.Replace("\n", "\\n", StringComparison.Ordinal);
}
