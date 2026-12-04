using System.Text.RegularExpressions;
using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeCodex
{
    public static int Run(string[] args, string? account)
    {
        if (args is ["--version", ..])
        {
            Send("codex-cli 0.74.0");
            return 0;
        }

        if (args is not ["app-server", ..])
        {
            Console.Error.WriteLine("expected app-server");
            return 2;
        }

        Console.Error.WriteLine("fake codex started");
        var thread = $"fake-thread-{Environment.ProcessId}";
        var turn = 0;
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
                case "thread/start":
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
                case "thread/fork":
                    thread = $"forked-{Field(line, "threadId")}";
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"thread":{"id":"{{{{{thread}}}}}","cwd":"{{{{{Cwd}}}}}"}}}""");
                    break;
                case "turn/interrupt":
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{}}""");
                    break;
                case "turn/start":
                    turn++;
                    var turnId = $"turn-{turn}";
                    var text = Field(line, "text");
                    Send($$$$$"""{"id":{{{{{id}}}}},"result":{"turn":{"id":"{{{{{turnId}}}}}","items":[],"status":"inProgress"}}}""");
                    Send($$$$$"""{"method":"turn/started","params":{"threadId":"{{{{{thread}}}}}","turn":{"id":"{{{{{turnId}}}}}","items":[],"status":"inProgress"}}}""");
                    if (text.StartsWith("CRASH", StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine("fake codex crashed");
                        return 3;
                    }

                    if (text.StartsWith("HANG", StringComparison.Ordinal))
                    {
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
                    else if (text.StartsWith("WRITE:", StringComparison.Ordinal))
                    {
                        var file = text["WRITE:".Length..];
                        File.WriteAllText(file, "written\n");
                        var filePath = Escape(Path.Combine(Directory.GetCurrentDirectory(), file));
                        Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"fileChange","id":"patch-{{{{{turn}}}}}","status":"completed","changes":[{"path":"{{{{{filePath}}}}}","kind":{"type":"add"},"diff":"+written"}]}}}""");
                    }

                    Send($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turnId}}}}}","completedAtMs":1,"item":{"type":"agentMessage","id":"msg-{{{{{turn}}}}}","text":"echo: {{{{{text}}}}}"}}}""");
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
}
