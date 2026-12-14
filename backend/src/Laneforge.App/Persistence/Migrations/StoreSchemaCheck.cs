using Laneforge.App.Abstraction;

namespace Laneforge.App.Persistence.Migrations;

[SingletonService(typeof(IStoreSchemaCheck))]
internal sealed class StoreSchemaCheck(MigrationRunner runner) : IStoreSchemaCheck
{
    public Task EnsureCurrentAsync(CancellationToken cancellationToken)
    {
        runner.EnsureCurrent();
        return Task.CompletedTask;
    }
}
