using Laneforge.BenchmarkReport.Fixtures;

namespace Laneforge.BenchmarkReport.UnitTests.Fixtures;

public sealed class FixtureGeneratorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-fixture-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void The_same_seed_writes_byte_identical_files()
    {
        var first = FixtureGenerator.Write(Path.Combine(_root, "first"), FixtureGenerator.DefaultSeed);
        var second = FixtureGenerator.Write(Path.Combine(_root, "second"), FixtureGenerator.DefaultSeed);

        first.Should().HaveCount(second.Count);
        for (var index = 0; index < first.Count; index++)
        {
            File.ReadAllBytes(first[index]).AsSpan().SequenceEqual(File.ReadAllBytes(second[index])).Should().BeTrue(first[index]);
        }
    }

    [Fact]
    public void Another_seed_changes_the_content()
    {
        var first = FixtureGenerator.Write(Path.Combine(_root, "first"), 1);
        var second = FixtureGenerator.Write(Path.Combine(_root, "second"), 2);

        File.ReadAllBytes(first[0]).AsSpan().SequenceEqual(File.ReadAllBytes(second[0])).Should().BeFalse();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }
}
