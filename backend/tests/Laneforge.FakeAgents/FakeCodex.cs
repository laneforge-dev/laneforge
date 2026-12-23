using System.Text.RegularExpressions;
using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeCodex
{
    public static int Run(string[] args, string? account, string plugin = "untrusted", string version = "0.177.1")
    {
        if (args is ["--version", ..])
        {
            Send($"codex-cli {version}");
            return 0;
        }

        if (args is ["plugin", "list", "--json", "--marketplace", "laneforge"])
        {
            Send(plugin == "missing"
                ? """{"installed":[],"available":[]}"""
                : """{"installed":[{"pluginId":"laneforge@laneforge","name":"laneforge","marketplaceName":"laneforge","version":"0.1.0","installed":true,"enabled":true}],"available":[]}""");
            return 0;
        }

        if (args is ["plugin", "marketplace" or "add" or "remove", ..])
        {
            return 0;
        }

        if (args is ["app-server", "daemon", "version"])
        {
            var home = Home();
            LogDaemonCommand(home, args);
            var status = Path.Combine(home, "fake-daemon.json");
            Send(File.Exists(status) ? File.ReadAllText(status) : "{\"status\":\"stopped\"}");
            return 0;
        }

        if (args is ["app-server", "daemon", ..])
        {
            var home = Home();
            LogDaemonCommand(home, args);
            if (args is ["app-server", "daemon", "start"])
            {
                File.WriteAllText(Path.Combine(home, "fake-daemon.json"), "{\"status\":\"starting\"}");
            }
            else if (args is ["app-server", "daemon", "stop"])
            {
                File.WriteAllText(Path.Combine(home, "fake-daemon.json"), "{\"status\":\"stopped\"}");
            }

            return 0;
        }

        if (args is ["queue", "--thread", var threadId, "--message", var message])
        {
            var home = Home();
            File.AppendAllText(Path.Combine(home, "fake-queue.log"), threadId + "\t" + message + Environment.NewLine);
            return 0;
        }

        if (args is not ["app-server", ..])
        {
            Console.Error.WriteLine("expected app-server");
            return 2;
        }

        RecordArguments("codex", args);
        Console.Error.WriteLine("fake codex started");
        var threadModel = "default";
        var thread = $"fake-thread-{Environment.ProcessId}";
        var turn = 0;
        var noActiveTurn = false;
        string? slowTurn = null;
        var totalIn = 0;
        var totalOut = 0;

        while (Console.ReadLine() is { } line)
        {
            var idMatch = Regex.Match(line, "^\\{\"id\":([0-9]*),");
            var id = idMatch.Success ? idMatch.Groups[1].Value : "";
            switch (Field(line, "method"))
            {
                case "initialize":
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"userAgent":"fake","codexHome":"/tmp","platformFamily":"unix","platformOs":"macos"}}""");
                    break;
                case "initialized":
                    break;
                case "account/read":
                    Send(string.IsNullOrEmpty(account)
                        ? $$$$$"""{"id":{{{{{id}}}}},"result":{"account":null,"requiresOpenaiAuth":true}}"""
                        : $$$$$"""{"id":{{{{{id}}}}},"result":{"account":{"type":"{{{{{account}}}}}"},"requiresOpenaiAuth":true}}""");
                    break;
                case "account/rateLimits/read":
                    Send(account switch
                    {
                        null or "" => $$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"codex account authentication required to read rate limits"}}""",
                        "apiKey" => $$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"chatgpt authentication required to read rate limits"}}""",
                        _ => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Codex", "rate-limits-read-0.174.0.json")).Trim()
                            .Replace("{\"id\":2,", $$$$$"""{"id":{{{{{id}}}}},""", StringComparison.Ordinal)
                    });
                    break;
                case "hooks/list":
                    if (Environment.GetEnvironmentVariable("FAKE_CODEX_HOOKS_FAIL") == "1")
                    {
                        Send($$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32000,"message":"hooks unavailable"}}""");
                        break;
                    }

                    if (plugin == "trusted")
                    {
                        Send($$$$$"""{"id":{{{{{id}}}}},"result":{"data":[{"cwd":"{{{{{Cwd}}}}}","hooks":[{"key":"laneforge@laneforge:hooks/hooks.json:session_start:0:0","pluginId":"laneforge@laneforge","currentHash":"sha256:start/sha256:content","trustStatus":"trusted"},{"key":"other@market:hooks/hooks.json:stop:0:0","pluginId":"other@market","currentHash":"sha256:other/sha256:content","trustStatus":"untrusted"}],"warnings":[],"errors":[]}]}}""");
                        break;
                    }

                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"data":[{"cwd":"{{{{{Cwd}}}}}","hooks":[{"key":"laneforge@laneforge:hooks/hooks.json:session_start:0:0","pluginId":"laneforge@laneforge","currentHash":"sha256:start/sha256:content","trustStatus":"untrusted"},{"key":"laneforge@laneforge:hooks/hooks.json:stop:0:0","pluginId":"laneforge@laneforge","currentHash":"sha256:stop/sha256:content","trustStatus":"modified"},{"key":"laneforge@laneforge:hooks/hooks.json:session_end:0:0","pluginId":"laneforge@laneforge","currentHash":"sha256:end/sha256:content","trustStatus":"trusted"},{"key":"other@market:hooks/hooks.json:stop:0:0","pluginId":"other@market","currentHash":"sha256:other/sha256:content","trustStatus":"untrusted"}],"warnings":[],"errors":[]}]}}""");
                    break;
                case "config/batchWrite":
                    if (Environment.GetEnvironmentVariable("FAKE_CODEX_REQUEST_FILE") is { Length: > 0 } requestFile)
                    {
                        File.WriteAllText(requestFile, line);
                    }

                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"status":"ok","filePath":"/tmp/config.toml","overriddenMetadata":null}}""");
                    break;
                case "model/list":
                    Send(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Codex", "model-list-0.178.0.json")).Trim()
                        .Replace("{\"id\":1,", $$$$$"""{"id":{{{{{id}}}}},""", StringComparison.Ordinal));
                    break;
                case "thread/start":
                    RecordRequest("codex", line);
                    threadModel = Field(line, "model") is { Length: > 0 } startModel ? startModel : "default";
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"model":"gpt-5-codex","thread":{"id":"{{{{{thread}}}}}","cwd":"{{{{{Cwd}}}}}"},"sandbox":"{{{{{Field(line, "sandbox")}}}}}","approvalPolicy":"{{{{{Field(line, "approvalPolicy")}}}}}"}}""");
                    Send($$$$$"""{"method":"thread/started","params":{"thread":{"id":"{{{{{thread}}}}}"}}}""");
                    break;
                case "thread/resume":
                    thread = Field(line, "threadId");
                    if (thread == "active-writer-thread")
                    {
                        Console.Error.WriteLine("\u001b[31mactive writer conflict\u001b[0m");
                        Send($$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32000,"message":"thread active-writer-thread already has an active writer"}}""");
                    }
                    else
                    {
                        Send($$$$$"""{"id":{{{{{id}}}}},"result":{"thread":{"id":"{{{{{thread}}}}}","cwd":"{{{{{Cwd}}}}}"}}}""");
                    }

                    break;
                case "thread/delete":
                    Send(DeleteThread(id, Field(line, "threadId")));
                    break;
                case "thread/fork":
                    thread = $"forked-{Field(line, "threadId")}";
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"thread":{"id":"{{{{{thread}}}}}","cwd":"{{{{{Cwd}}}}}"}}}""");
                    break;
                case "turn/interrupt" when slowTurn is not null:
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{}}""");
                    Send($$$$$"""{"method":"turn/completed","params":{"threadId":"{{{{{thread}}}}}","turn":{"id":"{{{{{slowTurn}}}}}","items":[],"status":"interrupted"}}}""");
                    slowTurn = null;
                    break;
                case "turn/interrupt":
                    Send(noActiveTurn
                        ? $$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"no active turn to interrupt"}}"""
                        : $$$$$"""{"id":{{{{{id}}}}},"result":{}}""");
                    break;
                case "turn/start":
                    RecordRequest("codex", line);
                    var text = Field(line, "text");
                    if (text.StartsWith("MODEL", StringComparison.Ordinal))
                    {
                        var turnModel = Field(line, "model") is { Length: > 0 } chosenModel ? chosenModel : threadModel;
                        var turnEffort = Field(line, "effort") is { Length: > 0 } chosenEffort ? chosenEffort : "default";
                        text = $"{text} {turnModel}/{turnEffort}";
                    }

                    if (text.StartsWith("FAILSEND", StringComparison.Ordinal))
                    {
                        Send($$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32000,"message":"turn rejected"}}""");
                        break;
                    }

                    turn++;
                    var turnId = $"turn-{turn}";
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"turn":{"id":"{{{{{turnId}}}}}","items":[],"status":"inProgress"}}}""");
                    Send($$$$$"""{"method":"turn/started","params":{"threadId":"{{{{{thread}}}}}","turn":{"id":"{{{{{turnId}}}}}","items":[],"status":"inProgress"}}}""");
                    if (text.StartsWith("CRASH", StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine("fake codex crashed");
                        return 3;
                    }

                    if (text.StartsWith("SLOW", StringComparison.Ordinal))
                    {
                        slowTurn = turnId;
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"agentMessage","id":"working-{{{{{turn}}}}}","text":"working"}}}""");
                        break;
                    }

                    if (text.StartsWith("HANG", StringComparison.Ordinal))
                    {
                        break;
                    }

                    if (text.StartsWith("NOACTIVE", StringComparison.Ordinal))
                    {
                        noActiveTurn = true;
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"agentMessage","id":"working-1","text":"working"}}}""");
                        break;
                    }

                    if (text.StartsWith("APPROVEFILE", StringComparison.Ordinal))
                    {
                        Send($$$$$"""{"id":"file-900","method":"item/fileChange/requestApproval","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","itemId":"patch-1","startedAtMs":1,"grantRoot":"/outside","reason":"write generated files"}}""");
                        var decision = Field(Console.ReadLine() ?? "", "decision");
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"agentMessage","id":"approval-result","text":"decision: {{{{{decision}}}}}"}}}""");
                    }
                    else if (text.StartsWith("APPROVE", StringComparison.Ordinal))
                    {
                        Send($$$$$"""{"id":900,"method":"item/commandExecution/requestApproval","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","itemId":"cmd-1","startedAtMs":1,"command":"rm -rf build","cwd":"{{{{{Cwd}}}}}","reason":"remove generated output"}}""");
                        var decision = Field(Console.ReadLine() ?? "", "decision");
                        var status = decision is "accept" or "acceptForSession" ? "completed" : "declined";
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"commandExecution","id":"cmd-1","command":"rm -rf build","commandActions":[],"cwd":"{{{{{Cwd}}}}}","status":"{{{{{status}}}}}","aggregatedOutput":"{{{{{decision}}}}}","exitCode":null}}}""");
                    }
                    else if (text.StartsWith("RATELIMIT", StringComparison.Ordinal))
                    {
                        Send("""{"method":"account/rateLimits/updated","params":{"rateLimits":{"limitId":"codex","primary":{"usedPercent":42,"windowDurationMins":300,"resetsAt":1796673662},"secondary":null,"credits":null,"planType":null,"rateLimitReachedType":null}}}""");
                    }
                    else if (text.StartsWith(FakeMedia.ToolImagePrompt, StringComparison.Ordinal))
                    {
                        var imagePath = Escape(FakeMedia.WriteImage("viewed.png"));
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"imageView","id":"view-{{{{{turn}}}}}","path":"{{{{{imagePath}}}}}"}}}""");
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"mcpToolCall","id":"mcp-{{{{{turn}}}}}","server":"playwright","tool":"browser_take_screenshot","status":"completed","arguments":{},"result":{"content":[{"type":"image","data":"{{{{{FakeMedia.PngBase64}}}}}","mimeType":"image/png"}]},"error":null,"durationMs":1}}}""");
                    }
                    else if (text.StartsWith(FakeMedia.GenerateFailPrompt, StringComparison.Ordinal))
                    {
                        Send($$$$$"""{"method":"item/started","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","startedAtMs":1,"item":{"type":"imageGeneration","id":"ig-{{{{{turn}}}}}","status":"inProgress","revisedPrompt":null,"result":""}}}""");
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"imageGeneration","id":"ig-{{{{{turn}}}}}","status":"failed","revisedPrompt":null,"result":"","savedPath":null,"failure":{"type":"usageLimitExceeded","limitId":"images","resetsAt":1796673662}}}}""");
                    }
                    else if (text.StartsWith(FakeMedia.GeneratePrompt, StringComparison.Ordinal))
                    {
                        var savedPath = Escape(FakeMedia.WriteImage($"ig-{turn}.png"));
                        Send($$$$$"""{"method":"item/started","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","startedAtMs":1,"item":{"type":"imageGeneration","id":"ig-{{{{{turn}}}}}","status":"inProgress","revisedPrompt":null,"result":""}}}""");
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"imageGeneration","id":"ig-{{{{{turn}}}}}","status":"completed","revisedPrompt":"A red square","result":"","savedPath":"{{{{{savedPath}}}}}"}}}""");
                    }
                    else if (text.StartsWith(FakeMedia.WritePrompt, StringComparison.Ordinal))
                    {
                        var writtenPath = Escape(FakeMedia.WriteText("written-outside.md", "written\n"));
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"fileChange","id":"patch-{{{{{turn}}}}}","status":"completed","changes":[{"path":"{{{{{writtenPath}}}}}","kind":{"type":"add"},"diff":"+written"}]}}}""");
                    }
                    else if (text.StartsWith(FakeMedia.MentionPrompt, StringComparison.Ordinal))
                    {
                        var mentionedPath = Escape(FakeMedia.WriteText("mentioned.txt", "mentioned\n"));
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"agentMessage","id":"mention-{{{{{turn}}}}}","text":"See `{{{{{mentionedPath}}}}}:1` for details."}}}""");
                    }
                    else if (text.StartsWith("WRITE:", StringComparison.Ordinal))
                    {
                        var file = text["WRITE:".Length..];
                        File.WriteAllText(file, "written\n");
                        var filePath = Escape(Path.Combine(Directory.GetCurrentDirectory(), file));
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"fileChange","id":"patch-{{{{{turn}}}}}","status":"completed","changes":[{"path":"{{{{{filePath}}}}}","kind":{"type":"add"},"diff":"+written"}]}}}""");
                    }

                    Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"agentMessage","id":"msg-{{{{{turn}}}}}","text":"echo: {{{{{text}}}}}{{{{{LocalImageSummary(line)}}}}}"}}}""");
                    totalIn += 100;
                    totalOut += 20;
                    Send($$$$$"""{"method":"thread/tokenUsage/updated","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","tokenUsage":{"total":{"inputTokens":{{{{{totalIn}}}}},"outputTokens":{{{{{totalOut}}}}},"cachedInputTokens":0,"reasoningOutputTokens":0,"totalTokens":0},"last":{"inputTokens":100,"outputTokens":20,"cachedInputTokens":0,"reasoningOutputTokens":0,"totalTokens":0}}}}""");
                    Send($$$$$"""{"method":"turn/completed","params":{"threadId":"{{{{{thread}}}}}","turn":{"id":"{{{{{turnId}}}}}","items":[],"status":"completed"}}}""");
                    break;
                default:
                    if (id.Length > 0)
                    {
                        Send($$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32601,"message":"unknown method"}}""");
                    }

                    break;
            }
        }

        return 0;
    }

    private static string Home() => Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.GetTempPath();

    private static void LogDaemonCommand(string home, string[] args) =>
        File.AppendAllText(Path.Combine(home, "fake-daemon-commands.log"), string.Join(' ', args) + Environment.NewLine);

    private static string DeleteThread(string id, string threadId)
    {
        if (threadId == "active-writer-thread")
        {
            return $$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"thread {{{{{threadId}}}}} already has an active writer"}}""";
        }

        var home = Environment.GetEnvironmentVariable("CODEX_HOME");
        var sessions = home is null ? null : Path.Combine(home, "sessions");
        var rollouts = sessions is not null && Directory.Exists(sessions)
            ? Directory.GetFiles(sessions, $"rollout-*-{threadId}.jsonl", SearchOption.AllDirectories)
            : [];
        if (rollouts.Length == 0)
        {
            return $$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"no rollout found for thread id {{{{{threadId}}}}}"}}""";
        }

        foreach (var rollout in rollouts)
        {
            File.Delete(rollout);
        }

        File.AppendAllText(Path.Combine(home!, "deleted-threads.log"), threadId + Environment.NewLine);
        return $$$$$"""{"id":{{{{{id}}}}},"result":{}}""";
    }

    private static string LocalImageSummary(string line) =>
        Count(line, "\"type\":\"localImage\"") is var images and > 0 ? $" [localImages:{images}]" : "";
}
