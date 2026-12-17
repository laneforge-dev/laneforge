using Laneforge.SourceGenerators.StoreMapping;

namespace Laneforge.SourceGenerators.UnitTests.StoreMapping;

public sealed class StoreMappingIncrementalTests
{
    [Fact]
    public void UnrelatedEditIsCached() =>
        IncrementalAssertions.AssertUnrelatedEditIsCached(
            new StoreMappingGenerator(),
            """
            using Laneforge.Generators;
            namespace SQLite.Framework { public sealed class SQLiteModelBuilder { } }
            [StoreTable("rows")] class Row { [StoreKey] public int Id { get; set; } }
            """,
            "StoreTables",
            "StoreAvailable",
            "StoreInput");
}
