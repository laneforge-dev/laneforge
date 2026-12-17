import { useEffect, useState } from "react";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { BudgetLimitAction, BudgetSettings as Budgets } from "../../api/types/costs";
import { Select } from "../../components/Select";
import { SettingsRow } from "./SettingsRow";
import { useStore } from "../../state/createStore";
import { costsStore, loadCosts, saveBudgets } from "../costs/costsStore";
import { KpiStrip } from "../../components/KpiStrip";
import { formatCost } from "../../lib/format";
import { BudgetRow } from "./BudgetRow";
import { SettingsSection } from "./SettingsSection";

type AmountField = "dailyUsd" | "weeklyUsd" | "monthlyUsd" | "perAgentUsd";
type ActionField = "dailyAtLimit" | "weeklyAtLimit" | "monthlyAtLimit" | "perAgentAtLimit";

const rows: { field: AmountField; action: ActionField; label: string; description: string }[] = [
  { field: "dailyUsd", action: "dailyAtLimit", label: "Daily budget", description: "Warns when today's agents get close to it" },
  { field: "weeklyUsd", action: "weeklyAtLimit", label: "Weekly budget", description: "Monday to Sunday" },
  { field: "monthlyUsd", action: "monthlyAtLimit", label: "Monthly budget", description: "From the first of the month" },
  { field: "perAgentUsd", action: "perAgentAtLimit", label: "Budget per agent", description: "Applies to each managed agent on its own" }
];

const actionLabels: Record<BudgetLimitAction, string> = {
  Warn: "Warn only",
  Block: "Block new agents",
  Stop: "Stop agents"
};

const selectClass = "w-[170px] max-[780px]:w-full";

const empty: Budgets = {
  dailyUsd: null,
  dailyAtLimit: "Warn",
  weeklyUsd: null,
  weeklyAtLimit: "Warn",
  monthlyUsd: null,
  monthlyAtLimit: "Warn",
  perAgentUsd: null,
  perAgentAtLimit: "Stop",
  warnAtPercent: 80
};

export function BudgetSettings() {
  const { summary } = useStore(costsStore);
  const budgets = summary?.budgetSettings ?? empty;
  const [errors, setErrors] = useState<Partial<Record<AmountField | ActionField, string>>>({});

  useEffect(() => {
    void loadCosts();
  }, []);

  const save = async (change: Partial<Budgets>, field: AmountField | ActionField | null) => {
    try {
      await saveBudgets({ ...budgets, ...change });
      setErrors({});
      toast.success("Budget saved");
    } catch (error) {
      if (field) {
        const message = error instanceof ApiError ? (error.fieldError(field) ?? error.message) : "The budget could not be saved.";
        setErrors({ [field]: message });
      } else {
        toast.error(error instanceof ApiError ? error.message : "The budget could not be saved.");
      }
    }
  };

  const weekly = summary?.budgets.find((budget) => budget.period === "Week") ?? null;
  const warnAtPercent = budgets.warnAtPercent;

  return (
    <SettingsSection
      id="settings-budgets"
      title="Budgets"
      description="Limits in USD. Costs Codex doesn't report are estimated from tokens."
    >
      {weekly && (
        <div className="-mx-4 mb-1 border-b border-line">
          <KpiStrip
            label="This week"
            items={[
              { label: "Spent this week", value: formatCost(weekly.spentUsd) },
              { label: "Weekly budget", value: formatCost(weekly.limitUsd) },
              { label: "Used", value: `${Math.round((weekly.spentUsd / Math.max(weekly.limitUsd, 0.01)) * 100)}%` }
            ]}
          />
        </div>
      )}
      {rows.map((row) => (
        <BudgetRow
          key={row.field}
          id={`budget-${row.field}`}
          label={row.label}
          description={row.description}
          value={budgets[row.field]}
          error={errors[row.field] ?? errors[row.action]}
          onCommit={(value) => void save({ [row.field]: value }, row.field)}
        >
          <Select
            id={`budget-${row.action}`}
            aria-label={`${row.label}: at the limit`}
            className={selectClass}
            value={budgets[row.action]}
            onChange={(event) => void save({ [row.action]: event.target.value as BudgetLimitAction }, row.action)}
          >
            {Object.entries(actionLabels).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </Select>
        </BudgetRow>
      ))}
      <SettingsRow label="Warning threshold" description="Show a warning before the budget is exhausted." htmlFor="budget-warn">
        <Select
          id="budget-warn"
          className={selectClass}
          value={String(warnAtPercent)}
          onChange={(event) => void save({ warnAtPercent: Number(event.target.value) }, null)}
        >
          {[...new Set([50, 75, 80, 90, warnAtPercent])].sort((a, b) => a - b).map((percent) => (
            <option key={percent} value={percent}>
              At {percent}%
            </option>
          ))}
        </Select>
      </SettingsRow>
    </SettingsSection>
  );
}
