using System.Globalization;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Workspaces;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks.Issues;

[ScopedService(typeof(IPullRequestBodyAdditions))]
internal sealed class TaskIssueClosingReference(ILaneforgeStore store) : IPullRequestBodyAdditions
{
    public async Task<string> CompleteAsync(Guid laneId, string body, CancellationToken cancellationToken)
    {
        var tasks = await store.LinkedToLaneAsync(laneId, cancellationToken);
        var references = new List<string>(tasks.Count);
        foreach (var task in tasks)
        {
            if (task.IssueNumber is not { } number)
            {
                continue;
            }

            var reference = "Closes #" + number.ToString(CultureInfo.InvariantCulture);
            if (!body.Contains(reference, StringComparison.OrdinalIgnoreCase) && !references.Contains(reference))
            {
                references.Add(reference);
            }
        }

        if (references.Count == 0)
        {
            return body;
        }

        var joined = string.Join('\n', references);
        var trimmed = body.TrimEnd();
        return trimmed.Length == 0 ? joined : $"{trimmed}\n\n{joined}";
    }
}
