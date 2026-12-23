using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Costs.LaneTokens;

internal sealed class GetLaneTokensValidator(IAgentFactory agents) : IValidator<GetLaneTokensQuery>
{
    public const int MaximumDays = 31;

    public void Validate(GetLaneTokensQuery message, ref ValidationErrors errors)
    {
        errors.Require(message.From is not null, "from", ValidationTexts.Required("From cannot be empty."));
        errors.Require(message.Agent is not { } agent || IsKnown(agent), nameof(message.Agent), ValidationTexts.Unknown("Agent", message.Agent));
        if (message.From is not { } from || message.To is not { } to)
        {
            return;
        }

        errors.Require(from < to, "from", ValidationTexts.InvalidOrder);
        errors.Require((to - from).TotalDays <= MaximumDays, "to", ValidationTexts.PeriodTooLong(MaximumDays));
    }

    private bool IsKnown(string agent)
    {
        var all = agents.All;
        for (var index = 0; index < all.Count; index++)
        {
            if (all[index].Descriptor.Id.Value == agent)
            {
                return true;
            }
        }

        return false;
    }
}
