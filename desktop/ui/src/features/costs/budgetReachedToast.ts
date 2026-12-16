import { toast } from "sonner";
import type { BudgetLimitAction, BudgetReached } from "../../api/types/costs";
import { formatCost } from "../../lib/format";
import { budgetLabel } from "./costStats";

const consequences: Record<BudgetLimitAction, string> = {
  Warn: "Agents keep running.",
  Block: "New starts and messages are blocked. Running agents finish their turn.",
  Stop: "Running agents stop. New starts and messages are blocked."
};

export function budgetReachedTitle(reached: BudgetReached): string {
  const scope = reached.period ? `${budgetLabel(reached.period)}'s budget` : "Per-agent budget";
  return reached.state === "Over" ? `${scope} reached` : `${scope} almost reached`;
}

export function showBudgetReached(reached: BudgetReached): void {
  const spent = `${formatCost(reached.spentUsd)} of ${formatCost(reached.limitUsd)} spent.`;
  const description = reached.state === "Over" ? `${spent} ${consequences[reached.atLimit]}` : spent;
  toast.warning(budgetReachedTitle(reached), { id: `budget-${reached.period ?? reached.sessionId}`, description });
}
