using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneFile;

internal sealed class GetLaneFileValidator : IValidator<GetLaneFileQuery>
{
    public void Validate(GetLaneFileQuery query, ref ValidationErrors errors) =>
        LaneValidationRules.RepositoryPath(ref errors, query.Path, nameof(query.Path));
}
