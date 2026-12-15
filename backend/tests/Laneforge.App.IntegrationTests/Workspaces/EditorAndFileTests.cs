using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Mediator;
using Laneforge.App.Workspaces.Editors.GetEditors;
using Laneforge.App.Workspaces.Editors.OpenLaneInEditor;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneFile;
using Laneforge.Common.Abstraction.Executables;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class EditorAndFileTests
{
    [Fact]
    public async Task Editors_are_detected_in_catalog_order()
    {
        var locator = new FakeExecutableLocator(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["subl"] = "/usr/local/bin/subl",
            ["zed"] = "/usr/local/bin/zed",
            ["code"] = "/usr/local/bin/code"
        });
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithServices(services =>
        {
            services.RemoveAll<IExecutableLocator>();
            services.AddSingleton<IExecutableLocator>(locator);
        }));

        var editors = await world.Harness.QueryAsync(new GetEditorsQuery());

        string[] located = ["vscode", "zed", "sublime"];
        editors.Editors.Select(editor => editor.Id).Where(located.Contains).Should().Equal(located);
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("src/../../outside.txt")]
    [InlineData("/etc/passwd")]
    public async Task A_path_outside_the_worktree_is_invalid(string path)
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var act = () => world.Harness.SendAsync(new OpenLaneInEditorCommand(repository.Id, lane.Id, path));

        (await act.Should().ThrowAsync<ValidationException>()).Which.Kind.Should().Be(LaneforgeErrorKind.Invalid);
    }

    [Fact]
    public async Task A_git_failure_while_reading_a_lane_file_is_failed()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.Git.FailNext(GitCommand.RevParse, new GitCommandException(GitCommand.RevParse, 128, "fatal: bad object"));

        var act = () => world.Harness.QueryAsync(new GetLaneFileQuery(repository.Id, lane.Id, "src/app.cs", true));

        var error = (await act.Should().ThrowAsync<LaneforgeException>()).Which;
        error.Kind.Should().Be(LaneforgeErrorKind.Failed);
    }
}
