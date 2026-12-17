using System.Reflection;
using Laneforge.Git.Models.Commands;

namespace Laneforge.Git.IntegrationTests.Models;

public sealed class GitCommandMetadataTests
{
    [Fact]
    public void Every_git_command_has_words()
    {
        foreach (var command in Enum.GetValues<GitCommand>())
        {
            Info<GitCommand>("GitCommandInfo", "Words", command).Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Every_gh_command_has_words()
    {
        foreach (var command in Enum.GetValues<GhCommand>())
        {
            Info<GhCommand>("GhCommandInfo", "Words", command).Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Git_command_text_round_trips()
    {
        foreach (var command in Enum.GetValues<GitCommand>())
        {
            GitCommandText.Parse(command.ToText()).Should().Be(command);
        }
    }

    [Fact]
    public void Gh_command_text_round_trips()
    {
        foreach (var command in Enum.GetValues<GhCommand>())
        {
            GhCommandText.Parse(command.ToText()).Should().Be(command);
        }
    }

    [Fact]
    public void Git_command_text_is_the_kebab_member_name()
    {
        GitCommand.WorktreeAdd.ToText().Should().Be("worktree-add");
    }

    [Fact]
    public void Supported_commands_are_the_transactional_set()
    {
        var supported = Enum.GetValues<GitCommand>().Where(command => Info<GitCommand>("GitCommandInfo", "Undo", command) == "Supported");

        supported.Should().BeEquivalentTo([
            GitCommand.Init, GitCommand.Commit, GitCommand.UpdateRef, GitCommand.WorktreeAdd, GitCommand.StashPush, GitCommand.Merge]);
    }

    [Fact]
    public void Finalize_required_commands_are_update_ref_and_worktree_add()
    {
        var required = Enum.GetValues<GitCommand>().Where(command => Info<GitCommand>("GitCommandInfo", "Finalize", command) == "Required");

        required.Should().BeEquivalentTo([GitCommand.UpdateRef, GitCommand.WorktreeAdd]);
    }

    [Fact]
    public void Gh_commands_are_never_supported()
    {
        foreach (var command in Enum.GetValues<GhCommand>())
        {
            Info<GhCommand>("GhCommandInfo", "Undo", command).Should().NotBe("Supported");
        }
    }

    private static string? Info<TCommand>(string infoType, string method, TCommand command)
        where TCommand : struct, Enum
    {
        var type = typeof(TCommand).Assembly.GetType($"{typeof(TCommand).Namespace}.{infoType}", throwOnError: true)!;
        var result = type.GetMethod(method, BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [command]);
        return result?.ToString();
    }
}
