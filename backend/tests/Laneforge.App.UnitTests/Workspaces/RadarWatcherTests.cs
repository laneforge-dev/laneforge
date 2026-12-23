using Laneforge.App.Workspaces.Radar;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class RadarWatcherTests
{
    [Theory]
    [InlineData("src/app.cs", false)]
    [InlineData(".git/HEAD", false)]
    [InlineData(".git/index", false)]
    [InlineData(".git/objects/ab/cdef", true)]
    [InlineData(".git/logs/HEAD", true)]
    [InlineData("web/node_modules/react/index.js", true)]
    [InlineData("src/App/bin/Debug/App.dll", true)]
    [InlineData("src\\App\\obj\\project.assets.json", true)]
    [InlineData("objects/data.json", false)]
    [InlineData("binary/readme.md", false)]
    public void Build_output_and_git_internals_are_ignored(string path, bool ignored) =>
        RadarWatcher.IsIgnored(path).Should().Be(ignored);

    [Theory]
    [InlineData("HEAD", true)]
    [InlineData("MERGE_HEAD", true)]
    [InlineData("ORIG_HEAD", true)]
    [InlineData("logs/HEAD", true)]
    [InlineData("logs\\HEAD", true)]
    [InlineData("rebase-merge/done", true)]
    [InlineData("index", false)]
    [InlineData("index.lock", false)]
    [InlineData("FETCH_HEAD", false)]
    [InlineData(null, false)]
    public void Only_head_and_operation_changes_of_a_lane_git_folder_count(string? name, bool tracked) =>
        LaneGitDirectory.TracksHead(name).Should().Be(tracked);
}
