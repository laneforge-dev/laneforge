using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Costs.Report;

internal sealed class GetCostReportValidator(IAgentFactory agents) : IValidator<GetCostReportQuery>
{
    public const int MaximumOffsetMinutes = 14 * 60;
    public const int MaximumDays = 366;

    public void Validate(GetCostReportQuery message, ref ValidationErrors errors)
    {
        errors.Require(
            ValidationRules.InRange(message.TimeZoneOffsetMinutes, -MaximumOffsetMinutes, MaximumOffsetMinutes),
            nameof(message.TimeZoneOffsetMinutes),
            ValidationTexts.OutOfRange("Time zone offset", -MaximumOffsetMinutes, MaximumOffsetMinutes, " minutes"));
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
