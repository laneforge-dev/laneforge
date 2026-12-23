using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence.Operations;
using Laneforge.Persistence;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class StoreSetCoverageTests
{
    private static readonly Type[] JournalEntities = [typeof(OperationRecord), typeof(OperationStepRecord)];

    [Fact]
    public void The_store_has_one_set_for_every_table_outside_the_operation_journal()
    {
        var sets = typeof(ILaneforgeStore).GetProperties()
            .Select(static property => property.PropertyType)
            .Where(static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IStoreSet<>))
            .Select(static type => type.GetGenericArguments()[0]);

        sets.Should().BeEquivalentTo(StoreModel.Tables.Select(static table => table.Entity).Except(JournalEntities));
    }
}
