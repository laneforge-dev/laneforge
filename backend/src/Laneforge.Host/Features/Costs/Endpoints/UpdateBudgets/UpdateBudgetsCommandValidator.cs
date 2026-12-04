using Laneforge.Core.CostAnalysis.Budgets;

namespace Laneforge.Host.Features.Costs.Endpoints.UpdateBudgets;

[SingletonService(typeof(IValidator<UpdateBudgetsCommand>))]
internal sealed class UpdateBudgetsCommandValidator : Validator<UpdateBudgetsCommand>
{
    public const double MaximumUsd = 100_000;

    public override void Validate(UpdateBudgetsCommand command, ValidationErrors errors)
    {
        errors.Require(BeEmptyOrValid(command.DailyUsd), nameof(command.DailyUsd), Message("Daily budget"));
        errors.Require(BeEmptyOrValid(command.WeeklyUsd), nameof(command.WeeklyUsd), Message("Weekly budget"));
        errors.Require(BeEmptyOrValid(command.MonthlyUsd), nameof(command.MonthlyUsd), Message("Monthly budget"));
        errors.Require(BeEmptyOrValid(command.PerAgentUsd), nameof(command.PerAgentUsd), Message("Budget per agent"));

        errors.Require(
            command.WarnAtPercent is not { } warn
            || ValidationRules.InRange(warn, BudgetSettings.MinimumWarnAtPercent, BudgetSettings.MaximumWarnAtPercent),
            nameof(command.WarnAtPercent),
            $"Warning threshold must be between {BudgetSettings.MinimumWarnAtPercent} and {BudgetSettings.MaximumWarnAtPercent} percent.");

        errors.Require(
            command.AtLimit is not { } atLimit || ValidationRules.IsDefined(atLimit),
            nameof(command.AtLimit),
            "At-limit action is unknown.");
    }

    private static bool BeEmptyOrValid(double? value) => value is null || (double.IsFinite(value.Value) && value > 0 && value <= MaximumUsd);

    private static string Message(string name) => $"{name} must be empty or between 0 and {MaximumUsd:0} USD.";
}
