using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Issues.Link;

internal sealed class LinkTaskIssueValidator : IValidator<LinkTaskIssueCommand>
{
    public void Validate(LinkTaskIssueCommand command, ref ValidationErrors errors) =>
        errors.Require(command.Number > 0, nameof(command.Number), ValidationTexts.OutOfRange("Number", 1, int.MaxValue));
}
