using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.Commands.Mcp;
using Laneforge.Cli.Commands.Mcp.Tasks;
using Laneforge.Cli.Output;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Testing.Environment;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Support;

internal sealed class McpHost : IDisposable
{
    private readonly ServiceProvider _provider;

    public McpHost(string root)
    {
        Directory.CreateDirectory(root);
        Root = root;
        DiscoveryFile = Path.Combine(root, "hook.json");
        _provider = new ServiceCollection()
            .AddHookServices(new TerminalStreams(TextWriter.Null, TextWriter.Null, Stream.Null, Stream.Null, Stream.Null))
            .AddSingleton<IUserEnvironment>(new TestUserEnvironment(root).With("LANEFORGE_HOOK_FILE", DiscoveryFile))
            .BuildServiceProvider();
    }

    public string Root { get; }

    public string DiscoveryFile { get; }

    public McpServer Server => _provider.GetRequiredService<McpServer>();

    public McpServer With(ILiveApp live) =>
        new(live, _provider.GetRequiredService<TaskTools>(), _provider.GetRequiredService<IBufferPool>());

    public void Dispose()
    {
        _provider.Dispose();
        TestDirectory.Delete(Root);
    }
}
