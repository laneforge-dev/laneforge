using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media.List;

internal sealed class GetAgentMediaValidator : IValidator<GetAgentMediaQuery>
{
    public const int MaximumLimit = 200;

    public void Validate(GetAgentMediaQuery query, ref ValidationErrors errors)
    {
        errors.Require(
            query.Kind is not { } kind || ValidationRules.IsDefined(kind),
            nameof(query.Kind),
            ValidationTexts.NotAllowed<AgentMediaKindContract>("Kind"));
        errors.Require(
            MediaSourceNames.TryParse(query.Sources, out _),
            nameof(query.Sources),
            ValidationTexts.NotAllowed<AgentMediaSourceContract>("Source"));
        errors.Require(
            query.Before is null || MediaCursor.TryParse(query.Before, out _),
            nameof(query.Before),
            ValidationTexts.InvalidCursor);
        errors.Require(query.Before is null || query.Around is null, nameof(query.Around), ValidationTexts.Exclusive("before", "around"));
        errors.Require(
            query.Limit is not { } limit || ValidationRules.InRange(limit, 1, MaximumLimit),
            nameof(query.Limit),
            ValidationTexts.OutOfRange("Limit", 1, MaximumLimit));
    }
}
