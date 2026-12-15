using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Workspaces.Lanes.Files;

namespace Laneforge.App.Workspaces.Editors.OpenLaneInEditor;

internal sealed class OpenLaneInEditorValidator : IValidator<OpenLaneInEditorCommand>
{
    public void Validate(OpenLaneInEditorCommand command, ref ValidationErrors errors)
    {
        if (command.Path is not null)
        {
            LaneValidationRules.RepositoryPath(ref errors, command.Path, nameof(command.Path));
        }
    }
}
