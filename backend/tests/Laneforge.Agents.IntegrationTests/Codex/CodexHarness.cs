using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Common;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Testing.Environment;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Agents.IntegrationTests.Codex;

internal sealed class CodexHarness : IDisposable
{
    private readonly ServiceProvider _provider;

    public CodexHarness(bool useDaemon = false)
    {
        Directory.CreateDirectory(Home);
        Directory.CreateDirectory(WorkingDirectory);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Laneforge:Agents:Codex:UseDaemon"] = useDaemon.ToString() })
            .Build();
        _provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddLogging()
            .AddCommon()
            .AddAgents()
            .AddSingleton<IUserEnvironment>(new TestUserEnvironment(Path.Combine(Root, "user")))
            .BuildServiceProvider();
        Agent = _provider.GetRequiredService<IAgentFactory>().Get(new AgentId("codex"));
    }

    public string Root { get; } = Path.Combine(
        OperatingSystem.IsWindows() ? Path.GetTempPath() : "/tmp", "lf-" + Guid.NewGuid().ToString("N"));

    public string Home => Path.Combine(Root, "codex-home");

    public string WorkingDirectory => Path.Combine(Root, "work");

    public IAgent Agent { get; }

    public AgentSettings Settings => new(FakeAgentExecutables.Codex) { HomePath = Home };

    public AgentSettings SettingsWith(string executable) => new(executable) { HomePath = Home };

    public AgentSessionOptions Options(string mode = AgentModes.Default) => new(WorkingDirectory, mode, Settings);

    public void Dispose()
    {
        _provider.Dispose();
        Laneforge.Testing.Files.TestDirectory.Delete(Root);
    }
}
