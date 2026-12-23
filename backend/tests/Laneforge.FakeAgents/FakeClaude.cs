using System.Collections;
using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeClaude
{
    public static int Run(string[] args, bool pluginInstalled = true, bool usageHangs = false, bool authBroken = false)
    {
        if (args is ["--version", ..])
        {
            Send($"{Environment.GetEnvironmentVariable("FAKE_CLAUDE_VERSION") ?? "2.0.45"} (Claude Code)");
            return 0;
        }

        if (args is ["plugin", "list", "--json", ..])
        {
            Send(pluginInstalled
                ? """[{"id":"laneforge@laneforge","version":"0.1.0","scope":"user","enabled":true},{"id":"laneforge@laneforge","version":"0.1.0","scope":"project","enabled":true,"projectPath":"/tmp"}]"""
                : """[{"id":"laneforge@laneforge","version":"0.1.0","scope":"project","enabled":true,"projectPath":"/tmp"},{"id":"other@market","version":"1.0.0","scope":"user","enabled":true}]""");
            return 0;
        }

        if (args is ["plugin", "marketplace" or "install" or "uninstall", ..])
        {
            return 0;
        }

        if (args is ["auth", "status", "--json", ..])
        {
            Send(authBroken
                ? "Not JSON: auth status unavailable"
                : """{"loggedIn":true,"authMethod":"claude.ai","apiProvider":"firstParty","email":"redacted@example.invalid","orgId":"00000000-0000-0000-0000-000000000000","orgName":"Example Org","subscriptionType":"max","planTier":"max_5x"}""");
            return authBroken ? 1 : 0;
        }

        if (args is ["agents", "--json", ..])
        {
            Send(FakeClaudeTerminal.ActiveAgents());
            return 0;
        }

        if (Environment.GetEnvironmentVariable(FakeClaudeTerminal.SessionFileVariable) is { Length: > 0 } sessionFile)
        {
            return FakeClaudeTerminal.Run(args, sessionFile);
        }

        var session = $"fake-session-{Environment.ProcessId}";
        var mode = "";
        var model = "default";
        var effort = "default";
        RecordArguments("claude", args);
        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--resume" when index + 1 < args.Length:
                    session = args[++index];
                    break;
                case "--permission-mode" when index + 1 < args.Length:
                    mode = args[++index];
                    break;
                case "--model" when index + 1 < args.Length:
                    model = args[++index];
                    break;
                case "--effort" when index + 1 < args.Length:
                    effort = args[++index];
                    break;
            }
        }

        foreach (DictionaryEntry variable in Environment.GetEnvironmentVariables())
        {
            var name = (string)variable.Key;
            if (name.StartsWith("CLAUDE", StringComparison.Ordinal) || name.Contains("CLAUDE_CODE", StringComparison.Ordinal))
            {
                Console.Error.WriteLine($"leaked {name}");
                return 9;
            }
        }

        if (args is ["-p", "/usage", ..])
        {
            return usageHangs ? UsageHang() : Usage();
        }

        Console.Error.WriteLine("fake claude started");
        Send($$$$$"""{"type":"system","subtype":"hook_started","hook_id":"h1","session_id":"{{{{{session}}}}}"}""");

        var lingers = false;
        var turn = 0;
        while (Console.ReadLine() is { } line)
        {
            if (line.Contains("control_request", StringComparison.Ordinal))
            {
                RecordRequest("claude", line);
                if (Field(line, "subtype") == "set_model")
                {
                    model = Field(line, "model") is { Length: > 0 } chosen ? chosen : "default";
                }
                else if (Field(line, "subtype") == "apply_flag_settings")
                {
                    effort = Field(line, "effortLevel") is { Length: > 0 } level ? level : "default";
                }

                Send("""{"type":"control_response","response":{"subtype":"success","request_id":"r"}}""");
                continue;
            }

            turn++;
            var prompt = Field(line, "content") is { Length: > 0 } content ? content : Field(line, "text");
            var attachmentSummary = AttachmentSummary(line);
            Send($$$$$"""{"type":"system","subtype":"init","cwd":"{{{{{Cwd}}}}}","session_id":"{{{{{session}}}}}","model":"fake","permissionMode":"{{{{{mode}}}}}"}""");

            if (prompt.StartsWith(FakeLingering.Prompt, StringComparison.Ordinal))
            {
                lingers = true;
                FakeLingering.Start(prompt[FakeLingering.Prompt.Length..]);
                Reply(session, turn, "lingering");
                continue;
            }

            if (prompt.StartsWith("SLOW", StringComparison.Ordinal))
            {
                Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"working"}]},"session_id":"{{{{{session}}}}}"}""");
                Console.ReadLine();
                Send("""{"type":"control_response","response":{"subtype":"success","request_id":"r"}}""");
                Send($$$$$"""{"type":"result","subtype":"error_during_execution","is_error":true,"total_cost_usd":0.0{{{{{turn}}}}},"usage":{"input_tokens":10,"output_tokens":5},"session_id":"{{{{{session}}}}}"}""");
                continue;
            }

            if (prompt.StartsWith("MODEL", StringComparison.Ordinal))
            {
                prompt = $"{prompt} {model}/{effort}";
            }
            else if (prompt.StartsWith("MODE", StringComparison.Ordinal))
            {
                prompt = $"{prompt} {mode}";
            }
            else if (prompt.StartsWith("REPLAY:", StringComparison.Ordinal))
            {
                Console.Out.Write(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ClaudeCode", prompt["REPLAY:".Length..])));
                continue;
            }
            else if (prompt.StartsWith("ASK:", StringComparison.Ordinal))
            {
                var command = prompt["ASK:".Length..];
                Send($$$$$"""{"type":"control_request","request_id":"perm_{{{{{turn}}}}}","request":{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"{{{{{command}}}}}","description":"Run it"},"permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"{{{{{command}}}}}"}],"behavior":"allow","destination":"localSettings"}],"tool_use_id":"toolu_{{{{{turn}}}}}"}}""");
                var answer = Console.ReadLine() ?? "";
                if (answer.Contains("\"destination\":\"session\"", StringComparison.Ordinal))
                {
                    Reply(session, turn, $"allowed for session: {command}");
                }
                else if (answer.Contains("\"behavior\":\"allow\"", StringComparison.Ordinal))
                {
                    Reply(session, turn, $"allowed: {command}");
                }
                else
                {
                    Reply(session, turn, $"denied: {Field(answer, "message")}");
                }

                continue;
            }
            else if (prompt.StartsWith("QUESTION", StringComparison.Ordinal))
            {
                Send($$$$$"""{"type":"control_request","request_id":"perm_{{{{{turn}}}}}","request":{"subtype":"can_use_tool","tool_name":"AskUserQuestion","input":{"questions":[{"question":"Which color?","header":"Color","multiSelect":false,"options":[{"label":"Red","description":"Warm"},{"label":"Blue","description":"Cool"}]}]},"tool_use_id":"toolu_{{{{{turn}}}}}"}}""");
                var answer = Console.ReadLine() ?? "";
                Reply(session, turn, $"answer: {Field(answer, "Which color?")}");
                continue;
            }
            else if (prompt.StartsWith("PLAN", StringComparison.Ordinal))
            {
                Send($$$$$"""{"type":"control_request","request_id":"perm_{{{{{turn}}}}}","request":{"subtype":"can_use_tool","tool_name":"ExitPlanMode","input":{"plan":"1. Write the code"},"tool_use_id":"toolu_{{{{{turn}}}}}"}}""");
                var answer = Console.ReadLine() ?? "";
                Reply(session, turn, answer.Contains("\"behavior\":\"allow\"", StringComparison.Ordinal)
                    ? $"plan approved: {Field(answer, "mode")}"
                    : $"keep planning: {Field(answer, "message")}");
                continue;
            }
            else if (prompt.StartsWith("CANCELASK", StringComparison.Ordinal))
            {
                Send($$$$$"""{"type":"control_request","request_id":"perm_{{{{{turn}}}}}","request":{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"ls"},"tool_use_id":"toolu_{{{{{turn}}}}}"}}""");
                Send($$$$$"""{"type":"control_cancel_request","request_id":"perm_{{{{{turn}}}}}"}""");
                Reply(session, turn, "cancelled");
                continue;
            }
            else if (prompt.StartsWith("QUEUED", StringComparison.Ordinal))
            {
                Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"first turn"}]},"session_id":"{{{{{session}}}}}"}""");
                Send($$$$$"""{"type":"result","subtype":"success","is_error":false,"queued_turn_count":0,"total_cost_usd":0.0{{{{{turn}}}}},"usage":{"input_tokens":10,"output_tokens":5},"result":"first turn","session_id":"{{{{{session}}}}}"}""");
                var queued = Console.ReadLine();
                while (queued is not null && queued.Contains("control_request", StringComparison.Ordinal))
                {
                    Send("""{"type":"control_response","response":{"subtype":"success","request_id":"r"}}""");
                    queued = Console.ReadLine();
                }

                turn++;
                Send($$$"""{"type":"system","subtype":"init","cwd":"{{{{{Cwd}}}}}","session_id":"{{{{{session}}}}}","model":"fake","permissionMode":"{{{{{mode}}}}}"}""");
                Send($$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"queued turn"}]},"session_id":"{{{{{session}}}}}"}""");
                Send($$$$$"""{"type":"result","subtype":"success","is_error":false,"queued_turn_count":0,"total_cost_usd":0.0{{{{{turn}}}}},"usage":{"input_tokens":10,"output_tokens":5},"result":"queued turn","session_id":"{{{{{session}}}}}"}""");
                continue;
            }
            else if (prompt.StartsWith("TWOTURNS", StringComparison.Ordinal))
            {
                Reply(session, turn, "first turn");
                turn++;
                Reply(session, turn, "second turn");
                continue;
            }
            else if (prompt.StartsWith("CRASH", StringComparison.Ordinal))
            {
                Console.Error.WriteLine("fake claude crashed");
                return 3;
            }
            else if (prompt.StartsWith(FakeMedia.ToolImagePrompt, StringComparison.Ordinal))
            {
                var imagePath = Escape(FakeMedia.WriteImage("tool-image.png"));
                Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_{{{{{turn}}}}}","name":"Read","input":{"file_path":"{{{{{imagePath}}}}}"}}]},"session_id":"{{{{{session}}}}}"}""");
                Send($$$$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{turn}}}}}","content":[{"type":"image","source":{"type":"base64","data":"{{{{{FakeMedia.PngBase64}}}}}","media_type":"image/png"}}]}]},"tool_use_result":{"type":"image","file":{"base64":"{{{{{FakeMedia.PngBase64}}}}}","type":"image/png","originalSize":70}},"session_id":"{{{{{session}}}}}"}""");
            }
            else if (prompt.StartsWith(FakeMedia.WritePrompt, StringComparison.Ordinal))
            {
                var writtenPath = Escape(FakeMedia.WriteText("written-outside.md", "written\n"));
                Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_{{{{{turn}}}}}","name":"Write","input":{"file_path":"{{{{{writtenPath}}}}}","content":"written"}}]},"session_id":"{{{{{session}}}}}"}""");
                Send($$$$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{turn}}}}}","content":"File created"}]},"session_id":"{{{{{session}}}}}"}""");
            }
            else if (prompt.StartsWith(FakeMedia.MentionPrompt, StringComparison.Ordinal))
            {
                var mentionedPath = Escape(FakeMedia.WriteText("mentioned.txt", "mentioned\n"));
                Reply(session, turn, $"See `{mentionedPath}:1` for details.");
                continue;
            }
            else if (prompt.StartsWith("WRITE:", StringComparison.Ordinal))
            {
                var file = prompt["WRITE:".Length..];
                File.WriteAllText(file, "written\n");
                var filePath = Escape(Path.Combine(Directory.GetCurrentDirectory(), file));
                Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_{{{{{turn}}}}}","name":"Write","input":{"file_path":"{{{{{filePath}}}}}","content":"written"}}]},"session_id":"{{{{{session}}}}}"}""");
                Send($$$$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_{{{{{turn}}}}}","content":"File created"}]},"session_id":"{{{{{session}}}}}"}""");
            }

            Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"echo: {{{{{prompt}}}}}{{{{{attachmentSummary}}}}}"}]},"session_id":"{{{{{session}}}}}"}""");
            Send($$$$$"""{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.0{{{{{turn}}}}},"usage":{"input_tokens":10,"output_tokens":5},"result":"echo: {{{{{prompt}}}}}{{{{{attachmentSummary}}}}}","session_id":"{{{{{session}}}}}"}""");
        }

        if (lingers)
        {
            Thread.Sleep(Timeout.Infinite);
        }

        return 0;
    }

    private static int Usage()
    {
        if (Environment.GetEnvironmentVariable("FAKE_CLAUDE_USAGE_CWD_FILE") is { Length: > 0 } cwdFile)
        {
            File.WriteAllText(cwdFile, Directory.GetCurrentDirectory());
        }

        switch (Environment.GetEnvironmentVariable("FAKE_CLAUDE_USAGE"))
        {
            case "tokens":
                Send("""{"type":"system","subtype":"init","apiKeySource":"none","session_id":"u"}""");
                Send("""{"type":"result","subtype":"success","is_error":false,"result":"hi","total_cost_usd":0.02,"usage":{"input_tokens":4000,"output_tokens":20},"session_id":"u"}""");
                break;
            case "signed-out":
                Send("""{"type":"system","subtype":"init","apiKeySource":"none","session_id":"u"}""");
                Send("""{"type":"result","subtype":"success","is_error":true,"result":"Not logged in · Please run /login","total_cost_usd":0,"usage":{"input_tokens":0,"output_tokens":0},"session_id":"u"}""");
                break;
            default:
                Console.Out.Write(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ClaudeCode", "usage-2.1.337.jsonl")));
                break;
        }

        return 0;
    }

    private static int UsageHang()
    {
        Thread.Sleep(Timeout.Infinite);
        return 0;
    }

    private static string AttachmentSummary(string line)
    {
        var images = Count(line, "\"type\":\"image\"");
        var documents = Count(line, "\"type\":\"document\"");
        return images + documents == 0 ? "" : $" [images:{images} documents:{documents}]";
    }

    private static void Reply(string session, int turn, string text)
    {
        Send($$$$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"{{{{{text}}}}}"}]},"session_id":"{{{{{session}}}}}"}""");
        Send($$$$$"""{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.0{{{{{turn}}}}},"usage":{"input_tokens":10,"output_tokens":5},"result":"{{{{{text}}}}}","session_id":"{{{{{session}}}}}"}""");
    }
}
