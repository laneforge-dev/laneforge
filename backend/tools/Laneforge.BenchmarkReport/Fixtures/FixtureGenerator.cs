using System.Globalization;
using System.Text;

namespace Laneforge.BenchmarkReport.Fixtures;

internal static class FixtureGenerator
{
    public const int DefaultSeed = 69;
    public const int MessageCount = 10_000;
    public const int TranscriptSize = 20 * 1024 * 1024;
    public const int LineDataSize = 20 * 1024 * 1024;
    public const int WatcherPathCount = 10_000;
    public const int RadarLanes = 30;
    public const int OverlapFilesPerLane = 50;
    public const int OverlapSharedPaths = 80;
    public const int CostSessions = 50;
    public const int UsagePerSession = 1000;
    public const int ToolCallsPerSession = 500;

    private static readonly UTF8Encoding Utf8 = new(false);

    private static readonly string[] Verbs = ["Working on", "Checking", "Updating", "Reviewing", "Fixing", "Testing"];

    private static readonly string[] WatcherShapes =
    [
        "src/Feature/Handlers/CreateThingHandler.cs",
        ".git/objects/ab/cdef0123456789",
        ".git/index",
        "web/node_modules/react/cjs/react.development.js",
        "src/App/bin/Debug/net10.0/App.dll",
        "src/App/obj/project.assets.json",
        "docs/guide/getting-started.md",
        ".git/logs/refs/heads/main"
    ];

    private static readonly string[] Models =
    [
        "claude-sonnet-4-5-20250929",
        "claude-opus-4.6",
        "claude-opus-5-5[1m]",
        "us.anthropic.claude-haiku-4-5-v1:0",
        "anthropic/claude-sonnet-5-5",
        "claude-opus-4-5@20251101",
        "GPT-5.1-Codex",
        "gpt-5-codex",
        "claude-sonnet-4-6",
        "my-local-model"
    ];

    public static IReadOnlyList<string> Write(string root, int seed)
    {
        List<string> written = [];
        written.Add(WriteText(root, "agents/claude-10k.jsonl", ClaudeStream(new Random(seed))));
        written.Add(WriteText(root, "agents/codex-10k.jsonl", CodexMessages(new Random(seed + 1))));
        written.Add(WriteText(root, "observed/claude-20mb.jsonl", ClaudeTranscript(new Random(seed + 2))));
        written.Add(WriteText(root, "observed/codex-20mb.jsonl", CodexRollout(new Random(seed + 3))));
        written.Add(WriteBytes(root, "lines/mixed-20mb.txt", MixedLines(new Random(seed + 4))));
        written.Add(WriteText(root, "radar/radar-30-lanes.json", RadarLayout(new Random(seed + 5))));
        written.Add(WriteText(root, "radar/watcher-paths.txt", WatcherPaths(new Random(seed + 6))));
        written.Add(WriteText(root, "radar/overlap-30-lanes.tsv", OverlapLanes()));
        written.Add(WriteText(root, "hooks/claude-permission-request.json", ClaudePermissionRequest()));
        written.Add(WriteText(root, "hooks/claude-post-tool-use.json", ClaudePostToolUse()));
        written.Add(WriteText(root, "hooks/claude-stop.json", ClaudeStop()));
        written.Add(WriteText(root, "costs/models.txt", string.Join('\n', Models) + "\n"));
        written.Add(WriteText(root, "costs/cost-history.tsv", CostHistory(new Random(seed + 7))));
        return written;
    }

    private static string WriteText(string root, string relativePath, string content) => WriteBytes(root, relativePath, Utf8.GetBytes(content));

    private static string WriteBytes(string root, string relativePath, byte[] content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        return path;
    }

    private static string LargeOutput(Random random) =>
        string.Join("\\n", Enumerable.Range(0, 400).Select(index => $"line {index}: {new string((char)('a' + random.Next(26)), 40)}"));

    private static string ClaudeStream(Random random)
    {
        var output = LargeOutput(random);
        var text = new StringBuilder();
        var lines = 0;
        for (var index = 0; lines < MessageCount; index++)
        {
            var verb = Verbs[random.Next(Verbs.Length)];
            text.Append($$$$$"""{"type":"assistant","message":{"id":"msg_{{{{{index}}}}}","role":"assistant","model":"claude-sonnet-5-5","content":[{"type":"text","text":"{{{{{verb}}}}} step {{{{{index}}}}} of the change."}]},"session_id":"s"}""").Append('\n');
            text.Append($$$$$"""{"type":"assistant","message":{"id":"msg_{{{{{index}}}}}t","role":"assistant","model":"claude-sonnet-5-5","content":[{"type":"tool_use","id":"toolu_{{{{{index}}}}}","name":"Bash","input":{"command":"ls -la src/{{{{{index}}}}}","description":"List files"}}]},"session_id":"s"}""").Append('\n');
            text.Append($$$$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{index}}}}}","content":"{{{{{output}}}}}","is_error":false}]},"session_id":"s"}""").Append('\n');
            text.Append($$$$$"""{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.01,"usage":{"input_tokens":10,"output_tokens":5,"cache_read_input_tokens":1000},"result":"done","session_id":"s"}""").Append('\n');
            lines += 4;
        }

        return text.ToString();
    }

    private static string CodexMessages(Random random)
    {
        var output = LargeOutput(random);
        var text = new StringBuilder();
        var lines = 0;
        for (var index = 0; lines < MessageCount; index++)
        {
            for (var delta = 0; delta < 7; delta++)
            {
                text.Append($$$$$"""{"method":"item/agentMessage/delta","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","itemId":"m-{{{{{index}}}}}","delta":"word {{{{{random.Next(1000)}}}}} "}}""").Append('\n');
            }

            text.Append($$$$$"""{"method":"item/completed","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","item":{"type":"agentMessage","id":"m-{{{{{index}}}}}","text":"Finished step {{{{{index}}}}}."}}}""").Append('\n');
            text.Append($$$$$"""{"method":"item/completed","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","item":{"type":"commandExecution","id":"cmd-{{{{{index}}}}}","command":"ls -la","cwd":"/repo","status":"completed","aggregatedOutput":"{{{{{output}}}}}","exitCode":0,"durationMs":12,"commandActions":[]}}}""").Append('\n');
            text.Append($$$$$"""{"method":"thread/tokenUsage/updated","params":{"threadId":"t","turnId":"turn-{{{{{index}}}}}","tokenUsage":{"total":{"inputTokens":{{{{{1000 + index}}}}},"cachedInputTokens":400,"outputTokens":{{{{{50 + index}}}}},"reasoningOutputTokens":5},"last":{"inputTokens":600},"modelContextWindow":272000}}}""").Append('\n');
            lines += 10;
        }

        return text.ToString();
    }

    private static string ClaudeTranscript(Random random)
    {
        var output = LargeOutput(random);
        var text = new StringBuilder(TranscriptSize + 64 * 1024);
        for (var index = 0; text.Length < TranscriptSize; index++)
        {
            text.Append($$$$$"""{"type":"user","sessionId":"s","cwd":"/repo","isSidechain":false,"timestamp":"2026-11-24T10:00:00Z","message":{"role":"user","content":"step {{{{{index}}}}}"}}""").Append('\n');
            text.Append($$$$$"""{"type":"assistant","sessionId":"s","cwd":"/repo","isSidechain":false,"timestamp":"2026-11-24T10:00:01Z","message":{"id":"msg_{{{{{index}}}}}","model":"claude-sonnet-5-5","content":[{"type":"tool_use","id":"toolu_{{{{{index}}}}}","name":"Read","input":{"file_path":"/repo/file{{{{{random.Next(500)}}}}}.cs"}}],"usage":{"input_tokens":10,"output_tokens":5,"cache_read_input_tokens":1000,"cache_creation_input_tokens":200}}}""").Append('\n');
            text.Append($$$$$"""{"type":"user","sessionId":"s","cwd":"/repo","isSidechain":false,"timestamp":"2026-11-24T10:00:02Z","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{index}}}}}","content":"{{{{{output}}}}}"}]}}""").Append('\n');
        }

        return text.ToString();
    }

    private static string CodexRollout(Random random)
    {
        var output = LargeOutput(random);
        var text = new StringBuilder(TranscriptSize + 64 * 1024);
        text.Append("""{"timestamp":"2026-11-24T09:00:00Z","type":"session_meta","payload":{"id":"thread-1","cwd":"/repo"}}""").Append('\n');
        text.Append("""{"timestamp":"2026-11-24T09:00:00Z","type":"turn_context","payload":{"cwd":"/repo","model":"gpt-5-codex"}}""").Append('\n');
        for (var index = 0; text.Length < TranscriptSize; index++)
        {
            text.Append($$$$$"""{"timestamp":"2026-11-24T09:00:01Z","type":"response_item","payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"step {{{{{index}}}}} {{{{{Verbs[random.Next(Verbs.Length)]}}}}}"}]}}""").Append('\n');
            text.Append($$$$$"""{"timestamp":"2026-11-24T09:00:02Z","type":"response_item","payload":{"type":"function_call","name":"exec_command","arguments":"{\"cmd\":[\"bash\",\"-lc\",\"ls -la\"],\"workdir\":\"/repo\"}","call_id":"call-{{{{{index}}}}}"}}""").Append('\n');
            text.Append($$$$$"""{"timestamp":"2026-11-24T09:00:03Z","type":"response_item","payload":{"type":"function_call_output","call_id":"call-{{{{{index}}}}}","output":"Exit code: 0\nWall time: 0.1 seconds\nOutput:\n{{{{{output}}}}}"}}""").Append('\n');
            text.Append($$$$$"""{"timestamp":"2026-11-24T09:00:04Z","type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":{{{{{1000 * (index + 1)}}}}},"cached_input_tokens":400,"output_tokens":{{{{{100 * (index + 1)}}}}},"reasoning_output_tokens":0,"total_tokens":1},"last_token_usage":{"input_tokens":1000,"cached_input_tokens":0,"output_tokens":100,"reasoning_output_tokens":0,"total_tokens":1100},"model_context_window":272000}}}""").Append('\n');
        }

        return text.ToString();
    }

    private static byte[] MixedLines(Random random)
    {
        int[] lengths = [100, 4 * 1024, 64 * 1024, 1024 * 1024];
        using var stream = new MemoryStream(LineDataSize + 1024 * 1024);
        var index = 0;
        while (stream.Length < LineDataSize)
        {
            var length = Math.Min(lengths[index++ % lengths.Length], checked((int)(LineDataSize - stream.Length - 1)));
            if (length <= 0)
            {
                break;
            }

            var line = new byte[length];
            line.AsSpan().Fill((byte)('a' + random.Next(26)));
            stream.Write(line);
            stream.WriteByte((byte)'\n');
        }

        return stream.ToArray();
    }

    private static string RadarLayout(Random random)
    {
        var text = new StringBuilder("{\"lanes\":[");
        for (var lane = 0; lane < RadarLanes; lane++)
        {
            if (lane > 0)
            {
                text.Append(',');
            }

            var shared = random.Next(5);
            text.Append(CultureInfo.InvariantCulture, $$"""{"name":"lane-{{lane}}","files":[{"path":"src/shared/file-{{shared}}.cs","additions":4,"deletions":2},{"path":"src/lane-{{lane}}/own.cs","additions":20,"deletions":0}]}""");
        }

        return text.Append("]}\n").ToString();
    }

    private static string OverlapLanes()
    {
        var text = new StringBuilder("lane\tpath\tstart\n");
        for (var lane = 0; lane < RadarLanes; lane++)
        {
            HashSet<string> seen = new(StringComparer.Ordinal);
            for (var file = 0; file < OverlapFilesPerLane; file++)
            {
                var path = $"src/shared-{(lane * 7 + file * 3) % OverlapSharedPaths}.cs";
                if (seen.Add(path))
                {
                    text.Append(CultureInfo.InvariantCulture, $"{lane}\t{path}\t{(lane * 13 + file * 17) % 400 + 1}\n");
                }
            }
        }

        return text.ToString();
    }

    private static string WatcherPaths(Random random)
    {
        var text = new StringBuilder();
        for (var index = 0; index < WatcherPathCount; index++)
        {
            text.Append(WatcherShapes[(index + random.Next(2)) % WatcherShapes.Length]).Append('\n');
        }

        return text.ToString();
    }

    private static string ClaudePermissionRequest() =>
        """{"session_id":"ext-hook","cwd":"/repo","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_use_id":"toolu_1","tool_input":{"command":"rm -rf build","description":"Clean"},"permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"rm -rf build"}],"behavior":"allow","destination":"localSettings"}]}""" + "\n";

    private static string ClaudePostToolUse() =>
        """{"session_id":"ext-hook","cwd":"/repo","hook_event_name":"PostToolUse","tool_name":"Bash","tool_use_id":"toolu_1","tool_input":{"command":"ls"},"tool_response":{"stdout":"a\nb","stderr":""}}""" + "\n";

    private static string ClaudeStop() =>
        """{"session_id":"ext-hook","cwd":"/repo","hook_event_name":"Stop","stop_hook_active":true}""" + "\n";

    private static string CostHistory(Random random)
    {
        var text = new StringBuilder("session\tminutesAgo\tmodel\tinput\tcacheRead\toutput\tcostUsd\ttool\ttoolError\n");
        for (var session = 0; session < CostSessions; session++)
        {
            for (var index = 0; index < UsagePerSession; index++)
            {
                var model = index % 3 == 0 ? "claude-opus-4-6" : "claude-sonnet-4-6";
                var tool = index < ToolCallsPerSession ? 1 : 0;
                var toolError = tool == 1 && random.Next(7) == 0 ? 1 : 0;
                text.Append(CultureInfo.InvariantCulture, $"{session}\t{index * 40 + session}\t{model}\t{2000 + index}\t30000\t400\t0.05\t{tool}\t{toolError}\n");
            }
        }

        return text.ToString();
    }
}
