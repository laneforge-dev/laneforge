using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Tasks.Issues;

internal static class TaskIssueContent
{
    public static string Title(GitHubIssue issue)
    {
        var title = issue.Title.Trim();
        if (title.Length == 0)
        {
            return $"Issue #{issue.Number}";
        }

        return title.Length > TaskLimits.MaximumTitleLength ? title[..TaskLimits.MaximumTitleLength] : title;
    }

    public static string Description(GitHubIssue issue) =>
        issue.Body.Length > TaskLimits.MaximumDescriptionLength ? issue.Body[..TaskLimits.MaximumDescriptionLength] : issue.Body;

    public static IReadOnlyList<string> Labels(GitHubIssue issue)
    {
        var labels = new List<string>(Math.Min(issue.Labels.Count, TaskLimits.MaximumLabels));
        foreach (var label in issue.Labels)
        {
            var name = label.Trim();
            if (name.Length == 0)
            {
                continue;
            }

            labels.Add(name.Length > TaskLimits.MaximumLabelNameLength ? name[..TaskLimits.MaximumLabelNameLength] : name);
            if (labels.Count == TaskLimits.MaximumLabels)
            {
                break;
            }
        }

        return labels;
    }

    public static TaskIssueLink Link(GitHubIssue issue) => new(issue.NodeId, issue.Number, issue.Url);
}
