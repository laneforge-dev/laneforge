using System.Diagnostics;
using System.Globalization;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal sealed class BudgetExceededException(string message)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Budget exceeded", ErrorCodes.BudgetExceeded, message)
{
    public static BudgetExceededException Period(BudgetPeriodContract period, double limitUsd) =>
        new(string.Create(CultureInfo.InvariantCulture, $"The {PeriodName(period)} budget of {limitUsd:0.00} USD is used up. New work is blocked until it resets or the limit changes."));

    public static BudgetExceededException Run(double limitUsd) =>
        new(string.Create(CultureInfo.InvariantCulture, $"This agent reached its budget of {limitUsd:0.00} USD. Start a new agent or raise the limit."));

    public static string PeriodName(BudgetPeriodContract period) => period switch
    {
        BudgetPeriodContract.Day => "daily",
        BudgetPeriodContract.Week => "weekly",
        BudgetPeriodContract.Month => "monthly",
        _ => throw new UnreachableException()
    };
}
