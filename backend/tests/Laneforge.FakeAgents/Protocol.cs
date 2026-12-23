using System.Text.Json;
using System.Text.RegularExpressions;

namespace Laneforge.FakeAgents;

internal static class Protocol
{
    public static string Field(string json, string name)
    {
        var match = Regex.Match(json, $".*\"{Regex.Escape(name)}\":\"([^\"]*)\"");
        return match.Success ? match.Groups[1].Value : "";
    }

    public static int Count(string text, string value) => Regex.Count(text, Regex.Escape(value));

    public static string Escape(string value) => JsonEncodedText.Encode(value).Value;

    public static string Cwd => Escape(Directory.GetCurrentDirectory());

    public static void Send(string line) => Console.Out.WriteLine(line);

    public static void RecordArguments(string agent, string[] args)
    {
        if (Environment.GetEnvironmentVariable("FAKE_AGENT_ARGS_FILE") is { Length: > 0 } file)
        {
            File.AppendAllText(file, $"{agent}\targs\t{string.Join(' ', args)}{Environment.NewLine}");
        }
    }

    public static void RecordRequest(string agent, string line)
    {
        if (Environment.GetEnvironmentVariable("FAKE_AGENT_ARGS_FILE") is { Length: > 0 } file)
        {
            File.AppendAllText(file, $"{agent}\trequest\t{line}{Environment.NewLine}");
        }
    }
}
