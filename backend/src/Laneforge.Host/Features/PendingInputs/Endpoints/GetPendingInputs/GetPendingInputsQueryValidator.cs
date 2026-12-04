namespace Laneforge.Host.Features.PendingInputs.Endpoints.GetPendingInputs;

[SingletonService(typeof(IValidator<GetPendingInputsQuery>))]
internal sealed class GetPendingInputsQueryValidator : Validator<GetPendingInputsQuery>
{
    public const int DefaultLimit = 20;
    public const int MaximumLimit = 200;

    public override void Validate(GetPendingInputsQuery query, ValidationErrors errors)
    {
        errors.Require(ValidationRules.IsDefined(query.State), nameof(query.State), "State must be open or resolved.");

        errors.Require(
            ValidationRules.InRange(query.Limit, 1, MaximumLimit),
            nameof(query.Limit),
            $"Limit must be between 1 and {MaximumLimit}.");
    }
}
