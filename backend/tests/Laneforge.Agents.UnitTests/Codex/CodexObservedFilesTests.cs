using Laneforge.Agents.Codex.Observed;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexObservedFilesTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "codex-sessions");
    private static readonly DateTimeOffset Since = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2025", false)]
    [InlineData("2026", true)]
    [InlineData("2026/10", false)]
    [InlineData("2026/11", true)]
    [InlineData("2026/11/22", false)]
    [InlineData("2026/11/23", true)]
    [InlineData("2026/11/24", true)]
    [InlineData("other", true)]
    public void Old_date_folders_are_pruned(string relative, bool expected) =>
        CodexObservedFiles.ShouldRecurse(Root, Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)), Since).Should().Be(expected);
}
