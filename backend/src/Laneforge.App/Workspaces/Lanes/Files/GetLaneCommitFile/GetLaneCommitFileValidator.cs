using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneCommitFile;

internal sealed class GetLaneCommitFileValidator : IValidator<GetLaneCommitFileQuery>
{
    public void Validate(GetLaneCommitFileQuery query, ref ValidationErrors errors)
    {
        LaneValidationRules.RepositoryPath(ref errors, query.Path, nameof(query.Path));
        LaneValidationRules.CommitSha(ref errors, query.Sha, nameof(query.Sha));
    }
}
