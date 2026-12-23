using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneStashFile;

internal sealed class GetLaneStashFileValidator : IValidator<GetLaneStashFileQuery>
{
    public void Validate(GetLaneStashFileQuery query, ref ValidationErrors errors)
    {
        LaneValidationRules.RepositoryPath(ref errors, query.Path, nameof(query.Path));
        LaneValidationRules.CommitSha(ref errors, query.Sha, nameof(query.Sha));
    }
}
