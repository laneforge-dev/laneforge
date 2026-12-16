using System.Diagnostics;
using System.Runtime.InteropServices;
using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeClaudeTerminal
{
    public const string SessionFileVariable = "LANEFORGE_SESSION_FILE";
    private const string IgnoreInterruptVariable = "FAKE_CLAUDE_IGNORE_INTERRUPT";

    private static readonly string AgentsDirectory = Path.Combine(Path.GetTempPath(), "laneforge-fake-claude-agents");

    public static int Run(string[] args, string sessionFile)
    {
        var session = Guid.NewGuid().ToString();
        for (var index = 0; index + 1 < args.Length; index++)
        {
            if (args[index] is "--resume" or "--session-id")
            {
                session = args[index + 1];
            }
        }

        Directory.CreateDirectory(AgentsDirectory);
        var registration = Path.Combine(AgentsDirectory, $"{Environment.ProcessId}.json");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => File.Delete(registration);
        File.WriteAllText(
            registration + ".new",
            $$"""{"pid":{{Environment.ProcessId}},"sessionId":"{{session}}","status":"idle","cwd":"{{Cwd}}"}""");
        File.Move(registration + ".new", registration, true);
        File.WriteAllText(sessionFile, $$"""{"session_id":"{{session}}","cwd":"{{Cwd}}"}""");
        var ignoreInterrupt = Environment.GetEnvironmentVariable(IgnoreInterruptVariable) == "1";
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
        {
            context.Cancel = true;
            if (ignoreInterrupt)
            {
                Console.Error.WriteLine("fake claude ignored interrupt");
                return;
            }

            Console.Error.WriteLine("fake claude interrupted");
            File.Delete(registration);
            Environment.Exit(130);
        });
        if (OperatingSystem.IsWindows())
        {
            Console.Error.WriteLine($"fake claude console mode {FakeConsoleMode.Read()}");
            if (ignoreInterrupt)
            {
                FakeConsoleMode.Write(0);
            }
        }

        Console.Error.WriteLine($"fake claude terminal {session} [{string.Join(",", args.Select(argument => $"\"{Escape(argument)}\""))}]");

        while (Console.ReadLine() is { } line)
        {
            if (line.StartsWith("exit ", StringComparison.Ordinal) && int.TryParse(line["exit ".Length..], out var code))
            {
                File.Delete(registration);
                return code;
            }
        }

        File.Delete(registration);
        return 0;
    }

    public static string ActiveAgents()
    {
        if (!Directory.Exists(AgentsDirectory))
        {
            return "[]";
        }

        var agents = Directory.EnumerateFiles(AgentsDirectory, "*.json")
            .Where(file => int.TryParse(Path.GetFileNameWithoutExtension(file), out var pid) && IsRunning(pid))
            .Select(ReadOrEmpty)
            .Where(agent => agent.Length > 0);
        return $"[{string.Join(",", agents)}]";
    }

    private static string ReadOrEmpty(string file)
    {
        try
        {
            return File.ReadAllText(file);
        }
        catch (IOException)
        {
            return "";
        }
    }

    private static bool IsRunning(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
