namespace Laneforge.Git.GitHub;

internal static class GitHubIssueMapper
{
    public static GitHubIssue Map(GhIssueJson json) => new(
        json.Id ?? string.Empty,
        json.Number,
        json.Title ?? string.Empty,
        json.Body ?? string.Empty,
        json.Url ?? string.Empty,
        Labels(json.Labels));

    public static IReadOnlyList<GitHubIssue> Map(IReadOnlyList<GhIssueJson>? json)
    {
        if (json is null || json.Count == 0)
        {
            return [];
        }

        var issues = new List<GitHubIssue>(json.Count);
        foreach (var issue in json)
        {
            issues.Add(Map(issue));
        }

        return issues;
    }

    private static IReadOnlyList<string> Labels(IReadOnlyList<GhLabelJson>? labels)
    {
        if (labels is null || labels.Count == 0)
        {
            return [];
        }

        var names = new List<string>(labels.Count);
        foreach (var label in labels)
        {
            if (!string.IsNullOrEmpty(label.Name))
            {
                names.Add(label.Name);
            }
        }

        return names;
    }
}
