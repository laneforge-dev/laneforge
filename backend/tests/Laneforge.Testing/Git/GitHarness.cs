using Laneforge.Common;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Git;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Testing.Fakes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Testing.Git;

public sealed class GitHarness : IDisposable
{
    private readonly ServiceProvider _provider;

    public GitHarness(IReadOnlyDictionary<string, string?>? configuration = null, Action<IServiceCollection>? configure = null)
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (name, value) in GitTestEnvironment.Variables)
        {
            values[$"Laneforge:Git:Commands:AdditionalEnvironment:{name}"] = value;
        }

        if (configuration is not null)
        {
            foreach (var (key, value) in configuration)
            {
                values[key] = value;
            }
        }

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(values).Build())
            .AddLogging()
            .AddCommon()
            .AddGit();
        services.RemoveAll<IBufferPool>();
        services.AddSingleton<IBufferPool>(BufferPool);
        var runner = services.Last(descriptor => descriptor.ServiceType == typeof(IProcessRunner));
        services.Remove(runner);
        services.AddSingleton(provider => new CountingProcessRunner(
            (IProcessRunner)ActivatorUtilities.CreateInstance(provider, runner.ImplementationType!)));
        services.AddSingleton<IProcessRunner>(provider => provider.GetRequiredService<CountingProcessRunner>());
        configure?.Invoke(services);
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public CountingBufferPool BufferPool { get; } = new();

    public IServiceProvider Services => _provider;

    public IGit Git => _provider.GetRequiredService<IGit>();

    public IGitHub GitHub => _provider.GetRequiredService<IGitHub>();

    public IConflictRadar Radar => _provider.GetRequiredService<IConflictRadar>();

    public CountingProcessRunner Processes => _provider.GetRequiredService<CountingProcessRunner>();

    public static GitHarness WithGitHubState(FakeGitHubState state) =>
        new(new Dictionary<string, string?> { [$"Laneforge:Git:Commands:AdditionalEnvironment:{FakeGitHubState.Variable}"] = state.Path });

    public static GitHarness WithGitExecutable(string path) =>
        new(new Dictionary<string, string?> { ["Laneforge:Git:Commands:ExecutablePath"] = path });

    public void Dispose() => _provider.Dispose();
}
