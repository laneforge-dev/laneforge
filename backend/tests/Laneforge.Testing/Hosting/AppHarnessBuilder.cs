using Laneforge.Agents.Models.Identity;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Git;
using Laneforge.Testing.Store;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Testing.Hosting;

public sealed class AppHarnessBuilder
{
    private readonly List<FakeAgent> _agents = [];
    private readonly Dictionary<string, string?> _configuration = new(StringComparer.Ordinal);
    private readonly List<Action<IServiceCollection>> _services = [];
    private readonly List<Action<string>> _databaseSetups = [];

    internal bool UsesRealGit { get; private set; }

    internal FakeGit Git { get; private set; } = new();

    internal FakeGitHub GitHub { get; private set; } = new();

    internal FakeConflictRadar Radar { get; private set; } = new();

    internal IReadOnlyList<FakeAgent> Agents => _agents;

    internal TestStore? Store { get; private set; }

    internal IReadOnlyDictionary<string, string?> Configuration => _configuration;

    internal IReadOnlyList<Action<IServiceCollection>> Services => _services;

    public AppHarnessBuilder WithRealGit()
    {
        UsesRealGit = true;
        foreach (var (name, value) in GitTestEnvironment.Variables)
        {
            _configuration[$"Laneforge:Git:Commands:AdditionalEnvironment:{name}"] = value;
        }

        return this;
    }

    public AppHarnessBuilder WithStore(TestStore store)
    {
        Store = store;
        return this;
    }

    public AppHarnessBuilder WithGit(FakeGit git)
    {
        Git = git;
        return this;
    }

    public AppHarnessBuilder WithGitHub(FakeGitHub gitHub)
    {
        GitHub = gitHub;
        return this;
    }

    public AppHarnessBuilder WithConflictRadar(FakeConflictRadar radar)
    {
        Radar = radar;
        return this;
    }

    public AppHarnessBuilder WithFakeAgent(FakeAgent agent)
    {
        _agents.Add(agent);
        return this;
    }

    public AppHarnessBuilder WithFakeAgent(AgentDescriptor descriptor) => WithFakeAgent(new FakeAgent(descriptor));

    public AppHarnessBuilder WithConfiguration(string key, string? value)
    {
        _configuration[key] = value;
        return this;
    }

    public AppHarnessBuilder WithServices(Action<IServiceCollection> configure)
    {
        _services.Add(configure);
        return this;
    }

    public AppHarnessBuilder WithDatabaseSetup(Action<string> setup)
    {
        _databaseSetups.Add(setup);
        return this;
    }

    public AppHarness Build() => new(this);

    internal void SetUpDatabase(string databasePath)
    {
        foreach (var setup in _databaseSetups)
        {
            setup(databasePath);
        }
    }

    internal void ConfigureServices(IServiceCollection services, string dataRoot, FakeTimeProvider time)
    {
        AppHarnessServices.Replace(services, dataRoot, time, this);
        foreach (var configure in _services)
        {
            configure(services);
        }
    }
}
