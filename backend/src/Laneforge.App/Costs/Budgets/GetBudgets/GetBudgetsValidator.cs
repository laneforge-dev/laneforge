using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Costs.Report;
using Laneforge.App.Mediator;

namespace Laneforge.App.Costs.Budgets.GetBudgets;

internal sealed class GetBudgetsValidator : IValidator<GetBudgetsQuery>
{
    public void Validate(GetBudgetsQuery message, ref ValidationErrors errors) =>
        errors.Require(
            ValidationRules.InRange(message.TimeZoneOffsetMinutes, -GetCostReportValidator.MaximumOffsetMinutes, GetCostReportValidator.MaximumOffsetMinutes),
            nameof(message.TimeZoneOffsetMinutes),
            ValidationTexts.OutOfRange("Time zone offset", -GetCostReportValidator.MaximumOffsetMinutes, GetCostReportValidator.MaximumOffsetMinutes, " minutes"));
}
