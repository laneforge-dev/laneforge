using Laneforge.Host.Features.Radar.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneCommitFile;

[SingletonService(typeof(IValidator<GetLaneCommitFileQuery>))]
internal sealed class GetLaneCommitFileQueryValidator : Validator<GetLaneCommitFileQuery>
{
    public override void Validate(GetLaneCommitFileQuery query, ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(query.LaneId), nameof(query.LaneId), "Lane id cannot be empty.");
        LaneValidationRules.CommitSha(errors, query.Sha, nameof(query.Sha));
        LaneValidationRules.RepositoryPath(errors, query.Path, nameof(query.Path));
    }
}
