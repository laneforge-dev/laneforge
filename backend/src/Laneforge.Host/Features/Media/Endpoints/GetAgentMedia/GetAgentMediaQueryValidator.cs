using Laneforge.Core.Media.Models;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMedia;

[SingletonService(typeof(IValidator<GetAgentMediaQuery>))]
internal sealed class GetAgentMediaQueryValidator : Validator<GetAgentMediaQuery>
{
    public const int MaximumLimit = 200;

    public override void Validate(GetAgentMediaQuery query, ValidationErrors errors)
    {
        errors.Require(MediaQueryValues.TryParseKind(query.Kind, out _), nameof(query.Kind), "Kind must be Image or File.");
        errors.Require(
            MediaQueryValues.TryParseSources(query.Sources, out _),
            nameof(query.Sources),
            "Source must be Tool, Generated, Written, Mentioned or Sent.");
        errors.Require(
            query.Before is null || MediaCursor.TryParse(query.Before, out _),
            nameof(query.Before),
            "Before must be a cursor returned by a previous page.");
        errors.Require(query.Before is null || query.Around is null, nameof(query.Around), "Use either before or around, not both.");
        errors.Require(
            ValidationRules.InRange(query.Limit, 1, MaximumLimit),
            nameof(query.Limit),
            $"Limit must be between 1 and {MaximumLimit}.");
    }
}
