using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Media.List;

internal sealed class GetAgentMediaValidator : IValidator<GetAgentMediaQuery>
{
    public const int MaximumLimit = 200;

    public void Validate(GetAgentMediaQuery query, ref ValidationErrors errors)
    {
        errors.Require(
            query.Kind is not { } kind || ValidationRules.IsDefined(kind),
            nameof(query.Kind),
            "Kind must be Image or File.");
        errors.Require(
            MediaSourceNames.TryParse(query.Sources, out _),
            nameof(query.Sources),
            "Source must be Tool, Generated, Written, Mentioned or Sent.");
        errors.Require(
            query.Before is null || MediaCursor.TryParse(query.Before, out _),
            nameof(query.Before),
            "Before must be a cursor returned by a previous page.");
        errors.Require(query.Before is null || query.Around is null, nameof(query.Around), "Use either before or around, not both.");
        errors.Require(
            query.Limit is not { } limit || ValidationRules.InRange(limit, 1, MaximumLimit),
            nameof(query.Limit),
            $"Limit must be between 1 and {MaximumLimit}.");
    }
}
