using System.Text;
using Laneforge.FakeAgents;

Console.InputEncoding = new UTF8Encoding(false);
Console.OutputEncoding = new UTF8Encoding(false);
Console.Out.NewLine = "\n";
Console.Error.NewLine = "\n";

return Path.GetFileNameWithoutExtension(Environment.ProcessPath) switch
{
    "fake-claude" => FakeClaude.Run(args),
    "fake-codex" => FakeCodex.Run(args, Environment.GetEnvironmentVariable("FAKE_CODEX_ACCOUNT")),
    "fake-codex-logged-in" => FakeCodex.Run(args, "chatgpt"),
    "fake-gh" => FakeGitHubCli.Run(args),
    "fake-args" => FakeArguments.Run(args),
    var name => Fail(name)
};

static int Fail(string? name)
{
    Console.Error.WriteLine($"unknown fake agent '{name}'");
    return 64;
}
