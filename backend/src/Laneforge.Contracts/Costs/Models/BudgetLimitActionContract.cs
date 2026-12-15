namespace Laneforge.Contracts.Costs.Models;

[EnumText]
public enum BudgetLimitActionContract
{
    [Text("warn")] Warn,
    [Text("block")] Block,
    [Text("stop")] Stop
}
