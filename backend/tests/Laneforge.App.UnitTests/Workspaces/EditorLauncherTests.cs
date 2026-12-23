using Laneforge.App.Workspaces.Editors;
using Laneforge.App.Workspaces.Editors.Exceptions;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class EditorLauncherTests
{
    private static readonly DetectedEditor[] Detected =
    [
        new("vscode", "Visual Studio Code", "/usr/local/bin/code", []),
        new("zed", "Zed", "/usr/bin/open", ["-a", "/Applications/Zed.app"])
    ];

    [Fact]
    public void Without_a_setting_the_first_detected_editor_opens_the_folder()
    {
        var command = EditorLauncher.Resolve("", Detected, "/w/lane", null);

        command.Executable.Should().Be("/usr/local/bin/code");
        command.Arguments.Should().Equal("/w/lane");
    }

    [Fact]
    public void A_detected_editor_id_keeps_its_own_arguments()
    {
        var command = EditorLauncher.Resolve("zed", Detected, "/w/lane", "/w/lane/a.cs");

        command.Executable.Should().Be("/usr/bin/open");
        command.Arguments.Should().Equal("-a", "/Applications/Zed.app", "/w/lane", "/w/lane/a.cs");
    }

    [Fact]
    public void A_custom_command_line_replaces_the_path_placeholder()
    {
        var command = EditorLauncher.Resolve("\"/opt/my editor/bin\" --goto {path}", Detected, "/w/lane", "/w/lane/a.cs");

        command.Executable.Should().Be("/opt/my editor/bin");
        command.Arguments.Should().Equal("--goto", "/w/lane/a.cs");
    }

    [Fact]
    public void A_custom_command_without_placeholder_gets_the_targets_appended()
    {
        var command = EditorLauncher.Resolve("subl -n", Detected, "/w/lane", null);

        command.Arguments.Should().Equal("-n", "/w/lane");
    }

    [Fact]
    public void No_setting_and_no_detected_editor_is_rejected()
    {
        var act = () => EditorLauncher.Resolve("", [], "/w/lane", null);

        act.Should().Throw<EditorUnavailableException>();
    }

    [Fact]
    public void Quoted_empty_arguments_are_kept()
    {
        EditorCommandLine.Split("code \"\" -w").Should().Equal("code", "", "-w");
    }
}
