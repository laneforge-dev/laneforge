using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Common;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Testing.Git;
using Laneforge.Testing.Environment;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Agents.IntegrationTests.Claude;

internal sealed class ClaudeHarness : IDisposable
{
    private readonly ServiceProvider _provider;

    public ClaudeHarness(IReadOnlyDictionary<string, string?>? configuration = null, TimeProvider? time = null)
    {
        Directory.CreateDirectory(WorkingDirectory);
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuration ?? new Dictionary<string, string?>()).Build())
            .AddLogging()
            .AddCommon()
            .AddAgents()
            .AddSingleton<IUserEnvironment>(new TestUserEnvironment(Path.Combine(Root, "user")));
        var runner = services.Last(descriptor => descriptor.ServiceType == typeof(IProcessRunner));
        services.Remove(runner);
        services.AddSingleton(provider => new CountingProcessRunner(
            (IProcessRunner)ActivatorUtilities.CreateInstance(provider, runner.ImplementationType!)));
        services.AddSingleton<IProcessRunner>(provider => provider.GetRequiredService<CountingProcessRunner>());
        if (time is not null)
        {
            services.AddSingleton(time);
        }

        _provider = services.BuildServiceProvider();
        Agent = _provider.GetRequiredService<IAgentFactory>().Get(new AgentId("claude-code"));
    }

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    public string WorkingDirectory => Path.Combine(Root, "work");

    public IAgent Agent { get; }

    public CountingProcessRunner Processes => _provider.GetRequiredService<CountingProcessRunner>();

    public AgentSessionOptions Options(string mode = AgentModes.Default) =>
        new(WorkingDirectory, mode, new AgentSettings(FakeAgentExecutables.Claude) { HomePath = Path.Combine(Root, "claude-home") });

    public void Dispose()
    {
        _provider.Dispose();
        Laneforge.Testing.Files.TestDirectory.Delete(Root);
    }
}
