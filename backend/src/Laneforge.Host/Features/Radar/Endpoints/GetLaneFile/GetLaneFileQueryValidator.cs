using Laneforge.Host.Features.Radar.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneFile;

[SingletonService(typeof(IValidator<GetLaneFileQuery>))]
internal sealed class GetLaneFileQueryValidator : Validator<GetLaneFileQuery>
{
    public override void Validate(GetLaneFileQuery query, ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(query.LaneId), nameof(query.LaneId), "Lane id cannot be empty.");
        LaneValidationRules.RepositoryPath(errors, query.Path, nameof(query.Path));
    }
}
