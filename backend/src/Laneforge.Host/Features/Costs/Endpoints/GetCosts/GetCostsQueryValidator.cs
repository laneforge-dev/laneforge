namespace Laneforge.Host.Features.Costs.Endpoints.GetCosts;

[SingletonService(typeof(IValidator<GetCostsQuery>))]
internal sealed class GetCostsQueryValidator : Validator<GetCostsQuery>
{
    public const int MaximumOffsetMinutes = 14 * 60;
    public const int MaximumDays = 366;

    public override void Validate(GetCostsQuery query, ValidationErrors errors)
    {
        errors.Require(
            ValidationRules.InRange(query.TimeZoneOffsetMinutes, -MaximumOffsetMinutes, MaximumOffsetMinutes),
            nameof(query.TimeZoneOffsetMinutes),
            $"Time zone offset must be between -{MaximumOffsetMinutes} and {MaximumOffsetMinutes} minutes.");

        errors.Require(
            query.Vendor is not { } vendor || ValidationRules.IsDefined(vendor),
            nameof(query.Vendor),
            "Vendor must be ClaudeCode or Codex.");

        if (query.From is not { } from || query.To is not { } to)
        {
            return;
        }

        errors.Require(from < to, "from", "From must be before to.");
        errors.Require((to - from).TotalDays <= MaximumDays, "to", $"The period can be at most {MaximumDays} days.");
    }
}
