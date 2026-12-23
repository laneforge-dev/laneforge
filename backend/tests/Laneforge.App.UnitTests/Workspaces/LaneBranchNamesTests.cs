using Laneforge.App.Workspaces.Lanes;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class LaneBranchNamesTests
{
    [Theory]
    [InlineData("Auth session refactor", "auth-session-refactor")]
    [InlineData("  Fix: login / redirect!! ", "fix-login-redirect")]
    [InlineData("Café crème", "cafe-creme")]
    [InlineData("Größe ändern", "grosse-andern")]
    [InlineData("auth_session--refactor", "auth-session-refactor")]
    [InlineData("日本語", "")]
    [InlineData("", "")]
    public void Slug_is_lowercase_ascii_with_single_dashes(string text, string slug) =>
        LaneBranchNames.Slug(text).Should().Be(slug);

    [Fact]
    public void Slug_is_cut_at_a_word_boundary()
    {
        var slug = LaneBranchNames.Slug("Refactor the authentication session handling across all services");

        slug.Length.Should().BeLessThanOrEqualTo(LaneBranchNames.MaxSlugLength);
        slug.Should().Be("refactor-the-authentication-session-handling");
    }

    [Fact]
    public void Unique_appends_the_first_free_number()
    {
        var taken = new HashSet<string> { "lf/feature", "lf/feature-2" };

        LaneBranchNames.Unique("lf/", "feature", taken).Should().Be("lf/feature-3");
        LaneBranchNames.Unique("lf/", "other", taken).Should().Be("lf/other");
    }

    [Fact]
    public void Unique_falls_back_to_lane_for_an_empty_slug()
    {
        LaneBranchNames.Unique("lf/", "", new HashSet<string>()).Should().Be("lf/lane");
        LaneBranchNames.Unique("lf/", "", new HashSet<string> { "lf/lane" }).Should().Be("lf/lane-2");
    }

    [Fact]
    public void Unique_keeps_the_suffix_within_the_maximum_length()
    {
        var slug = new string('a', LaneBranchNames.MaxSlugLength);

        var branch = LaneBranchNames.Unique("lf/", slug, new HashSet<string> { "lf/" + slug });

        branch.Should().Be("lf/" + new string('a', LaneBranchNames.MaxSlugLength - 2) + "-2");
    }

    [Theory]
    [InlineData("API-12", "Fix login", "api-12-fix-login")]
    [InlineData("task-3", "日本語", "task-3")]
    public void Task_slugs_start_with_the_key(string key, string title, string slug) =>
        LaneBranchNames.ForTask(key, title).Should().Be(slug);

    [Theory]
    [InlineData("lf/feature", "feature")]
    [InlineData("feature/login", "feature-login")]
    [InlineData("lf/team/login", "team-login")]
    public void Folders_use_the_branch_without_the_prefix(string branch, string folder) =>
        LaneBranchNames.FolderOf(branch, "lf/").Should().Be(folder);
}
