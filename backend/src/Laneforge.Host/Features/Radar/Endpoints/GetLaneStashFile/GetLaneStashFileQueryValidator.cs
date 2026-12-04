using Laneforge.Host.Features.Radar.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneStashFile;

[SingletonService(typeof(IValidator<GetLaneStashFileQuery>))]
internal sealed class GetLaneStashFileQueryValidator : Validator<GetLaneStashFileQuery>
{
    public override void Validate(GetLaneStashFileQuery query, ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(query.LaneId), nameof(query.LaneId), "Lane id cannot be empty.");
        LaneValidationRules.CommitSha(errors, query.Sha, nameof(query.Sha));
        LaneValidationRules.RepositoryPath(errors, query.Path, nameof(query.Path));
    }
}
