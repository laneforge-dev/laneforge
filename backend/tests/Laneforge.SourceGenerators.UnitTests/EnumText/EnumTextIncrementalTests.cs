using Laneforge.SourceGenerators.EnumText;

namespace Laneforge.SourceGenerators.UnitTests.EnumText;

public sealed class EnumTextIncrementalTests
{
    [Fact]
    public void UnrelatedEditIsCached() =>
        IncrementalAssertions.AssertUnrelatedEditIsCached(
            new EnumTextGenerator(),
            """
            using Laneforge.Generators;
            [EnumText] enum State { [Text("ready")] Ready }
            """,
            "EnumTextModels");
}
