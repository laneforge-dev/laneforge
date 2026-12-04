namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneDiff;

[SingletonService(typeof(IValidator<GetLaneDiffQuery>))]
internal sealed class GetLaneDiffQueryValidator : Validator<GetLaneDiffQuery>
{
    public override void Validate(GetLaneDiffQuery query, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(query.LaneId), nameof(query.LaneId), "Lane id cannot be empty.");
}
