using Laneforge.App.Workspaces.LaneGit;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class ConflictPromptTests
{
    [Fact]
    public void Update_prompt_names_the_base_branch_and_every_file()
    {
        var prompt = ConflictPrompt.ForUpdate("main", ["src/a.cs", "src/b.cs"]);

        prompt.Should().StartWith("Merge main into this branch");
        prompt.Should().Contain("- src/a.cs\n").And.Contain("- src/b.cs\n");
    }

    [Fact]
    public void Pull_prompt_names_the_upstream()
    {
        ConflictPrompt.ForPull("origin/lf/x", ["a.txt"]).Should().StartWith("Pull origin/lf/x into this branch");
    }
}
