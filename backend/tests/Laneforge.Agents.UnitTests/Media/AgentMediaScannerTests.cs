using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.UnitTests.Media;

public sealed class AgentMediaScannerTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "scanner");
    private static readonly string Cwd = Path.Combine(Root, "repo");

    [Fact]
    public void Only_files_written_outside_the_working_directory_are_media()
    {
        var scanner = new AgentMediaScanner(new FakeMediaFiles()) { Cwd = Cwd };

        scanner.Written(Path.Combine(Cwd, "src", "a.cs")).Should().BeNull();
        scanner.Written("src/a.cs").Should().BeNull();
        var outside = scanner.Written(Path.Combine(Cwd, "..", "repo-other", "a.png"))!;
        (outside.Kind, outside.Source, outside.Name, outside.Path).Should().Be((AgentMediaKind.Image, AgentMediaSources.Written, "a.png", Path.Combine(Root, "repo-other", "a.png")));
    }

    [Fact]
    public void Nothing_is_captured_without_a_working_directory()
    {
        var scanner = new AgentMediaScanner(new FakeMediaFiles());

        scanner.Written(Path.Combine(Root, "a.png")).Should().BeNull();
        scanner.Resolve("a.png").Should().BeNull();
    }

    [Fact]
    public void Mentioned_files_must_exist_and_appear_once()
    {
        var existing = Path.Combine(Cwd, "docs", "a.md");
        var scanner = new AgentMediaScanner(new FakeMediaFiles(existing)) { Cwd = Cwd };

        var capture = scanner.Mentioned($"`docs/a.md:3`, `{existing}` and `docs/missing.md`").Should().ContainSingle().Which;

        (capture.Path, capture.Line, capture.Kind, capture.Source).Should().Be((existing, 3, AgentMediaKind.File, AgentMediaSources.Mentioned));
    }

    [Fact]
    public void Mentioned_file_the_agent_wrote_in_the_working_directory_counts_as_written()
    {
        var notes = Path.Combine(Cwd, "NOTES.md");
        var scanner = new AgentMediaScanner(new FakeMediaFiles(notes)) { Cwd = Cwd };

        scanner.Written(notes).Should().BeNull();
        var capture = scanner.Mentioned("I created `NOTES.md` in the worktree root.").Should().ContainSingle().Which;

        capture.Source.Should().Be(AgentMediaSources.Written);
    }

    [Fact]
    public void Image_file_carries_its_bytes_and_sniffed_type()
    {
        var path = Path.Combine(Cwd, "shot.dat");
        var scanner = new AgentMediaScanner(new FakeMediaFiles(path)) { Cwd = Cwd };

        scanner.ImageFile("shot.dat", AgentMediaSources.Tool)!.MediaType.Should().Be("image/png");
        scanner.ImageFile("missing.png", AgentMediaSources.Tool).Should().BeNull();
    }
}
