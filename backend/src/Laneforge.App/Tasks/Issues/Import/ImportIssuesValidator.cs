using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Issues.Import;

internal sealed class ImportIssuesValidator : IValidator<ImportIssuesCommand>
{
    public const int MaximumIssues = 100;

    public void Validate(ImportIssuesCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.RepositoryId), nameof(command.RepositoryId), ValidationTexts.Required("Repository id cannot be empty."));
        if (!errors.Require(command.Numbers is { Count: > 0 }, nameof(command.Numbers), ValidationTexts.NoIssueSelected))
        {
            return;
        }

        errors.Require(command.Numbers!.Count <= MaximumIssues, nameof(command.Numbers), ValidationTexts.OutOfRange("Numbers", 1, MaximumIssues));
        foreach (var number in command.Numbers)
        {
            if (!errors.Require(number > 0, nameof(command.Numbers), ValidationTexts.OutOfRange("Number", 1, int.MaxValue)))
            {
                return;
            }
        }
    }
}
