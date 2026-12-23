using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks.ListTrash;

internal sealed class GetTrashedTasksValidator : IValidator<GetTrashedTasksQuery>
{
    public void Validate(GetTrashedTasksQuery query, ref ValidationErrors errors)
    {
        TaskLimits.Page(query.Take, ref errors);
        errors.Require(query.Cursor is null || TaskListCursor.TryParse(query.Cursor, out _), nameof(query.Cursor), ValidationTexts.InvalidAfterCursor);
    }
}
