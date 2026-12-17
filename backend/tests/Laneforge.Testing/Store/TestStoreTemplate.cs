using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Migrations;
using Laneforge.Testing.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Laneforge.Testing.Store;

internal static class TestStoreTemplate
{
    public const string DatabaseFileName = "laneforge.db";

    private static readonly Lazy<Task<string>> Template = new(CreateAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    public static Task<string> PathAsync => Template.Value;

    private static async Task<string> CreateAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "template", Guid.NewGuid().ToString("N"));
        var directories = new FakeLaneforgeDirectories(root);
        directories.EnsureCreated();
        var connections = new LaneforgeConnectionFactory(directories, Options.Create(new StoreOptions()));
        var runner = new MigrationRunner(connections, new MigrationScripts(), TimeProvider.System, NullLogger<MigrationRunner>.Instance);
        await runner.RunAsync(CancellationToken.None);
        return directories.Database;
    }
}
