using static Laneforge.FakeAgents.Protocol;

namespace Laneforge.FakeAgents;

internal static class FakeArguments
{
    public static int Run(string[] args)
    {
        if (args is ["--stdin"])
        {
            Send(Console.In.ReadToEnd());
            return 0;
        }

        if (args is ["--environment", var name])
        {
            Send(Environment.GetEnvironmentVariable(name) ?? "<null>");
            return 0;
        }

        if (args is ["--sleep", var milliseconds] && int.TryParse(milliseconds, out var delay))
        {
            Thread.Sleep(delay);
            return 0;
        }

        if (args is ["--record-pid-sleep", var path, var duration] && int.TryParse(duration, out var recordedDelay))
        {
            File.WriteAllText(path + ".new", Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            File.Move(path + ".new", path, true);
            Thread.Sleep(recordedDelay);
            return 0;
        }

        if (args is ["--stderr", var error])
        {
            Console.Error.Write(error);
            return 0;
        }

        if (args is ["--raw-base64", var encoded])
        {
            Console.OpenStandardOutput().Write(Convert.FromBase64String(encoded));
            return 0;
        }

        foreach (var argument in args)
        {
            Send($"\"{Escape(argument)}\"");
        }

        return 0;
    }
}
