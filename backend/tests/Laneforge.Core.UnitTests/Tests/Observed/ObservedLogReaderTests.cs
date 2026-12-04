using Laneforge.Core.Agents.Observed;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class ObservedLogReaderTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "laneforge-tests", $"{Guid.NewGuid():N}.jsonl");

    public ObservedLogReaderTests() => Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReadCompleteLinesAsync_Should_StopBeforePartialLine_When_LastLineIsUnfinished()
    {
        await File.WriteAllTextAsync(_path, "{\"a\":1}\n{\"b\":2}\n{\"c\":", Token);

        var result = await ObservedLogReader.ReadCompleteLinesAsync(_path, 0, Token);

        result.Lines.Should().Equal("{\"a\":1}", "{\"b\":2}");
        result.NextOffset.Should().Be(16);
        result.Restarted.Should().BeFalse();
    }

    [Fact]
    public async Task ReadCompleteLinesAsync_Should_ReturnOnlyNewLines_When_OffsetIsGiven()
    {
        await File.WriteAllTextAsync(_path, "{\"a\":1}\n", Token);
        var first = await ObservedLogReader.ReadCompleteLinesAsync(_path, 0, Token);
        await File.AppendAllTextAsync(_path, "{\"b\":2}\n", Token);

        var second = await ObservedLogReader.ReadCompleteLinesAsync(_path, first.NextOffset, Token);
        var third = await ObservedLogReader.ReadCompleteLinesAsync(_path, second.NextOffset, Token);

        second.Lines.Should().Equal("{\"b\":2}");
        third.Lines.Should().BeEmpty();
        third.NextOffset.Should().Be(second.NextOffset);
    }

    [Fact]
    public async Task ReadCompleteLinesAsync_Should_RestartAtZero_When_FileShrank()
    {
        await File.WriteAllTextAsync(_path, "{\"new\":1}\n", Token);

        var result = await ObservedLogReader.ReadCompleteLinesAsync(_path, 500, Token);

        result.Restarted.Should().BeTrue();
        result.Lines.Should().Equal("{\"new\":1}");
    }

    [Fact]
    public async Task ReadCompleteLinesAsync_Should_RestartAtZero_When_FileWasReplacedAndRegrew()
    {
        await File.WriteAllTextAsync(_path, "{\"old\":1}\n", Token);
        var first = await ObservedLogReader.ReadCompleteLinesAsync(_path, 0, Token);
        await File.WriteAllTextAsync(_path, "{\"replacement\":1}\n{\"new\":2}\n", Token);

        var result = await ObservedLogReader.ReadCompleteLinesAsync(_path, first.NextOffset, first.BoundaryHash, Token);

        result.Restarted.Should().BeTrue();
        result.Lines.Should().Equal("{\"replacement\":1}", "{\"new\":2}");
    }

    [Fact]
    public async Task ReadCompleteLinesAsync_Should_ReadLargeLogsInBoundedChunks()
    {
        var line = new string('a', 1023) + "\n";
        var lineCount = (ObservedLogReader.MaximumReadBytes / line.Length) + 2;
        await File.WriteAllTextAsync(_path, string.Concat(Enumerable.Repeat(line, lineCount)), Token);

        var first = await ObservedLogReader.ReadCompleteLinesAsync(_path, 0, Token);
        var second = await ObservedLogReader.ReadCompleteLinesAsync(_path, first.NextOffset, Token);

        first.NextOffset.Should().BeLessThanOrEqualTo(ObservedLogReader.MaximumReadBytes);
        first.HasMore.Should().BeTrue();
        first.Lines.Should().HaveCount(ObservedLogReader.MaximumReadBytes / line.Length);
        second.HasMore.Should().BeFalse();
        second.Lines.Should().HaveCount(2);
    }

    [Fact]
    public async Task ReadCompleteLinesAsync_Should_RejectOversizedUnbrokenLine()
    {
        await File.WriteAllTextAsync(_path, new string('a', ObservedLogReader.MaximumReadBytes + 1), Token);

        var act = () => ObservedLogReader.ReadCompleteLinesAsync(_path, 0, Token);

        await act.Should().ThrowAsync<InvalidDataException>();
    }

    public void Dispose() => File.Delete(_path);
}
