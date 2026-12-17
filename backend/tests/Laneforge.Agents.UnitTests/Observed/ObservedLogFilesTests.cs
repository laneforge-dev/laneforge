using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Common.Observed;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Observed;

public sealed class ObservedLogFilesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-observed-").FullName;
    private readonly ClaudeObservedState _state = new();
    private readonly List<AgentEvent> _events = [];

    private string Log => Path.Combine(_root, "s.jsonl");

    [Fact]
    public async Task Growing_file_is_read_once_and_a_partial_line_waits()
    {
        await File.WriteAllTextAsync(Log, Line("one") + Line("two")[..20], TestContext.Current.CancellationToken);
        var first = await ReadAsync(ObservedPosition.Start);
        Prompts().Should().Equal("one");

        await File.AppendAllTextAsync(Log, Line("two")[20..], TestContext.Current.CancellationToken);
        var second = await ReadAsync(first.Next);
        var third = await ReadAsync(second.Next);

        Prompts().Should().Equal("one", "two");
        (second.Restarted, third.Restarted, third.HasMore).Should().Be((false, false, false));
    }

    [Theory]
    [InlineData("new")]
    [InlineData("a much longer text than before, so that the file is larger than the old position")]
    public async Task Shrunk_or_replaced_file_is_read_again_from_the_start(string text)
    {
        await File.WriteAllTextAsync(Log, Line("first text"), TestContext.Current.CancellationToken);
        var first = await ReadAsync(ObservedPosition.Start);
        _events.Clear();

        await File.WriteAllTextAsync(Log, Line(text), TestContext.Current.CancellationToken);
        var second = await ReadAsync(first.Next);

        second.Restarted.Should().BeTrue();
        Prompts().Should().Equal(text);
    }

    [Fact]
    public async Task Large_file_is_read_in_steps_without_loss()
    {
        var expected = Enumerable.Range(0, 40).Select(index => $"prompt {index}").ToArray();
        await File.WriteAllTextAsync(Log, string.Concat(expected.Select(Line)), TestContext.Current.CancellationToken);
        var position = ObservedPosition.Start;
        var steps = 0;
        ObservedRead read;
        do
        {
            read = await ReadAsync(position, new ObservedOptions { ChunkBytes = 64, MaxReadBytes = 700, MaxLineBytes = 700 });
            position = read.Next;
            steps++;
        }
        while (read.HasMore && steps < 100);

        steps.Should().BeGreaterThan(1);
        Prompts().Should().Equal(expected);
    }

    [Fact]
    public async Task Oversized_line_fails_instead_of_stalling()
    {
        await File.WriteAllTextAsync(Log, Line(new string('x', 4000)), TestContext.Current.CancellationToken);

        var act = () => ReadAsync(ObservedPosition.Start, new ObservedOptions { ChunkBytes = 128, MaxReadBytes = 1024, MaxLineBytes = 1024 });

        await act.Should().ThrowAsync<InvalidDataException>();
    }

    public void Dispose() => TestDirectory.Delete(_root);

    private static string Line(string prompt) => $$$"""{"type":"user","sessionId":"s","message":{"role":"user","content":"{{{prompt}}}"}}""" + "\n";

    private IEnumerable<string> Prompts() => _events.OfType<PromptSent>().Select(prompt => prompt.Text);

    private Task<ObservedRead> ReadAsync(ObservedPosition position, ObservedOptions? options = null) =>
        new ObservedLogFiles(new CountingBufferPool(), Options.Create(options ?? new ObservedOptions()))
            .ReadAsync(Log, position, new ClaudeObservedLineParser(), _state, _events, TestContext.Current.CancellationToken);
}
