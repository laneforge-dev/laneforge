using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets.UpdateBudgets;

internal sealed class UpdateBudgetsValidator : IValidator<UpdateBudgetsCommand>
{
    public const double MaximumUsd = 100_000;

    public void Validate(UpdateBudgetsCommand message, ref ValidationErrors errors)
    {
        errors.Require(EmptyOrValid(message.DailyUsd), nameof(message.DailyUsd), AmountMessage("Daily budget"));
        errors.Require(EmptyOrValid(message.WeeklyUsd), nameof(message.WeeklyUsd), AmountMessage("Weekly budget"));
        errors.Require(EmptyOrValid(message.MonthlyUsd), nameof(message.MonthlyUsd), AmountMessage("Monthly budget"));
        errors.Require(EmptyOrValid(message.PerAgentUsd), nameof(message.PerAgentUsd), AmountMessage("Budget per agent"));
        errors.Require(
            message.WarnAtPercent is not { } warn || ValidationRules.InRange(warn, BudgetSettings.MinimumWarnAtPercent, BudgetSettings.MaximumWarnAtPercent),
            nameof(message.WarnAtPercent),
            ValidationTexts.OutOfRange("Warning threshold", BudgetSettings.MinimumWarnAtPercent, BudgetSettings.MaximumWarnAtPercent, " percent"));
        errors.Require(Defined(message.DailyAtLimit), nameof(message.DailyAtLimit), ActionMessage);
        errors.Require(Defined(message.WeeklyAtLimit), nameof(message.WeeklyAtLimit), ActionMessage);
        errors.Require(Defined(message.MonthlyAtLimit), nameof(message.MonthlyAtLimit), ActionMessage);
        errors.Require(Defined(message.PerAgentAtLimit), nameof(message.PerAgentAtLimit), ActionMessage);
    }

    private static readonly DisplayText ActionMessage = ValidationTexts.NotAllowed("At-limit action", BudgetLimitActionContract.Warn.ToText(), BudgetLimitActionContract.Block.ToText(), BudgetLimitActionContract.Stop.ToText());

    private static bool Defined(BudgetLimitActionContract? action) => action is not { } value || ValidationRules.IsDefined(value);

    private static bool EmptyOrValid(double? value) => value is null || (double.IsFinite(value.Value) && value > 0 && value <= MaximumUsd);

    private static DisplayText AmountMessage(string name) => ValidationTexts.OutOfRange(name, 0, MaximumUsd, " USD");
}
