namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentEvents;

[SingletonService(typeof(IValidator<GetAgentEventsQuery>))]
internal sealed class GetAgentEventsQueryValidator : Validator<GetAgentEventsQuery>
{
    public const int MaximumLimit = 1000;

    public override void Validate(GetAgentEventsQuery query, ValidationErrors errors)
    {
        errors.Require(query.After is null or >= 0, nameof(query.After), "After cannot be negative.");
        errors.Require(query.Before is null or >= 0, nameof(query.Before), "Before cannot be negative.");
        errors.Require(query.After is null || query.Before is null, nameof(query.Before), "Use either after or before, not both.");

        errors.Require(
            ValidationRules.InRange(query.Limit, 1, MaximumLimit),
            nameof(query.Limit),
            $"Limit must be between 1 and {MaximumLimit}.");
    }
}
