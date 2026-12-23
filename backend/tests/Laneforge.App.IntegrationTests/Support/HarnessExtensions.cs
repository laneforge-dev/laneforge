using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Operations;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Support;

internal static class HarnessExtensions
{
    public static async Task CommitAsync(this AppHarness harness, Action<IUnitOfWork> change)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        change(work);
        await work.CommitAsync(TestContext.Current.CancellationToken);
    }

    public static async Task<Guid> AddTaskAsync(this AppHarness harness)
    {
        var repository = Seed.Repository("/repo-" + Guid.NewGuid().ToString("N"));
        var task = Seed.Task(repository.Id);
        await harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Tasks.Add(task);
        });
        return task.Id;
    }

    public static async Task<T> ReadAsync<T>(this AppHarness harness, Func<ILaneforgeStore, T> read)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        return read(scope.ServiceProvider.GetRequiredService<ILaneforgeStore>());
    }

    public static IReadOnlyList<OperationRecord> OpenOperations(this AppHarness harness) =>
        harness.WithConnection((operations, connection) => operations.ListOpen(connection));

    public static T WithConnection<T>(this AppHarness harness, Func<OperationStore, LaneforgeConnection, T> read)
    {
        var pool = harness.Services.GetRequiredService<LaneforgeConnectionPool>();
        var connection = pool.Rent();
        try
        {
            return read(harness.Services.GetRequiredService<OperationStore>(), connection);
        }
        finally
        {
            pool.Return(connection);
        }
    }

    public static async Task RecoverAsync(this AppHarness harness)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OperationRecovery>().RunAsync(TestContext.Current.CancellationToken);
    }
}
