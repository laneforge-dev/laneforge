using System.Text;
using Laneforge.FakeAgents;

Console.InputEncoding = new UTF8Encoding(false);
Console.OutputEncoding = new UTF8Encoding(false);
Console.Out.NewLine = "\n";
Console.Error.NewLine = "\n";

return Path.GetFileNameWithoutExtension(Environment.ProcessPath) switch
{
    "fake-claude" or "claude" => FakeClaude.Run(args),
    "fake-claude-no-plugin" => FakeClaude.Run(args, pluginInstalled: false),
    "fake-claude-usage-hang" => FakeClaude.Run(args, usageHangs: true),
    "fake-claude-auth-broken" => FakeClaude.Run(args, authBroken: true),
    "fake-codex" => FakeCodex.Run(args, Environment.GetEnvironmentVariable("FAKE_CODEX_ACCOUNT")),
    "fake-codex-old" => FakeCodex.Run(args, null, version: "0.74.0"),
    "fake-codex-ready" => FakeCodex.Run(args, "chatgpt", "trusted"),
    "fake-codex-no-plugin" => FakeCodex.Run(args, null, "missing"),
    "fake-codex-trusted" => FakeCodex.Run(args, null, "trusted"),
    "fake-codex-logged-in" => FakeCodex.Run(args, "chatgpt"),
    "fake-gh" => FakeGitHubCli.Run(args),
    "fake-args" => FakeArguments.Run(args),
    "fake-editor" => FakeEditor.Run(args),
    var name => Fail(name)
};

static int Fail(string? name)
{
    Console.Error.WriteLine($"unknown fake agent '{name}'");
    return 64;
}
