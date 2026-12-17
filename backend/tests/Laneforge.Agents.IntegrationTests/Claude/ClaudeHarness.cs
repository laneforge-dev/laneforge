using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Common;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Testing.Environment;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Agents.IntegrationTests.Claude;

internal sealed class ClaudeHarness : IDisposable
{
    private readonly ServiceProvider _provider;

    public ClaudeHarness(IReadOnlyDictionary<string, string?>? configuration = null)
    {
        Directory.CreateDirectory(WorkingDirectory);
        _provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuration ?? new Dictionary<string, string?>()).Build())
            .AddLogging()
            .AddCommon()
            .AddAgents()
            .AddSingleton<IUserEnvironment>(new TestUserEnvironment(Path.Combine(Root, "user")))
            .BuildServiceProvider();
        Agent = _provider.GetRequiredService<IAgentFactory>().Get(new AgentId("claude-code"));
    }

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    public string WorkingDirectory => Path.Combine(Root, "work");

    public IAgent Agent { get; }

    public AgentSessionOptions Options(string mode = AgentModes.Default) =>
        new(WorkingDirectory, mode, new AgentSettings(FakeAgentExecutables.Claude) { HomePath = Path.Combine(Root, "claude-home") });

    public void Dispose()
    {
        _provider.Dispose();
        Laneforge.Testing.Files.TestDirectory.Delete(Root);
    }
}
