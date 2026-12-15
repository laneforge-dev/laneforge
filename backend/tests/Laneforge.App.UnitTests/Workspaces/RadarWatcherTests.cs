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
}
