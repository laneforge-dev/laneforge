namespace Laneforge.App.Costs.Budgets;

public sealed class BudgetExceededException(string message)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Budget exceeded", ErrorCodes.BudgetExceeded, message);
