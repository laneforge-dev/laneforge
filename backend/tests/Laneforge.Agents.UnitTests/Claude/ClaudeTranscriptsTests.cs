using Laneforge.Agents.Claude.Transcripts;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeTranscriptsTests : IDisposable
{
    private const string Session = "11111111-1111-4111-8111-111111111111";
    private const string Other = "22222222-2222-4222-8222-222222222222";

    private readonly string _home = Directory.CreateTempSubdirectory("laneforge-transcripts-").FullName;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_files_of_the_session_are_deleted(bool includeLeftovers)
    {
        var transcript = Write("projects", "-repo", $"{Session}.jsonl");
        var subagent = Write("projects", "-repo", Session, "subagents", "a.jsonl");
        var leftover = Write("todos", $"{Session}-agent.json");
        var history = Write("file-history", Session, "a");
        var kept = new[] { Write("projects", "-repo", $"{Other}.jsonl"), Write("todos", $"{Other}-agent.json"), Write("settings.json") };
        var transcripts = new ClaudeTranscripts(new(new Laneforge.Testing.Environment.TestUserEnvironment(_home)));
        var settings = AgentSettings.Default with { HomePath = _home };

        var files = await transcripts.FindAsync(Session, [], settings, TestContext.Current.CancellationToken);
        await transcripts.DeleteAsync(Session, files, includeLeftovers, settings, TestContext.Current.CancellationToken);

        new[] { transcript, subagent }.Should().NotContain(path => File.Exists(path));
        new[] { leftover, history }.Where(File.Exists).Should().HaveCount(includeLeftovers ? 0 : 2);
        kept.Should().OnlyContain(path => File.Exists(path));
    }

    [Theory]
    [InlineData("..")]
    [InlineData("*")]
    [InlineData("a/b")]
    [InlineData(null)]
    public async Task Unsafe_ids_find_nothing(string? id)
    {
        Write("projects", "-repo", $"{Session}.jsonl");
        var transcripts = new ClaudeTranscripts(new(new Laneforge.Testing.Environment.TestUserEnvironment(_home)));

        var files = await transcripts.FindAsync(id, [], AgentSettings.Default with { HomePath = _home }, TestContext.Current.CancellationToken);

        files.Transcripts.Should().BeEmpty();
        files.Leftovers.Should().BeEmpty();
    }

    public void Dispose() => TestDirectory.Delete(_home);

    private string Write(params string[] parts)
    {
        var path = Path.Combine([_home, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }
}
