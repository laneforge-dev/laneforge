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

type BudgetField = keyof Budgets;

const rows: { field: BudgetField; label: string; description: string }[] = [
  { field: "dailyUsd", label: "Daily budget", description: "Warns when today's agents get close to it" },
  { field: "weeklyUsd", label: "Weekly budget", description: "Monday to Sunday" },
  { field: "monthlyUsd", label: "Monthly budget", description: "From the first of the month" },
  { field: "perAgentUsd", label: "Budget per agent", description: "Laneforge stops a managed agent when it reaches this" }
];

const empty: Budgets = { dailyUsd: null, weeklyUsd: null, monthlyUsd: null, perAgentUsd: null };

export function BudgetSettings() {
  const { summary } = useStore(costsStore);
  const budgets = summary?.budgetSettings ?? empty;
  const [errors, setErrors] = useState<Partial<Record<BudgetField, string>>>({});

  useEffect(() => {
    void loadCosts();
  }, []);

  const commit = async (field: BudgetField, value: number | null) => {
    try {
      await saveBudgets({ ...budgets, [field]: value });
      setErrors({});
      toast.success("Budget saved");
    } catch (error) {
      const message = error instanceof ApiError ? (error.fieldError(field) ?? error.message) : "The budget could not be saved.";
      setErrors({ [field]: message });
    }
  };

  const weekly = summary?.budgets.find((budget) => budget.period === "Week") ?? null;
  const warnAtPercent = summary?.budgetSettings.warnAtPercent ?? 80;
  const atLimit = summary?.budgetSettings.atLimit ?? "WarnOnly";

  const saveRule = async (change: { warnAtPercent?: number; atLimit?: BudgetLimitAction }) => {
    try {
      await saveBudgets({ ...budgets, warnAtPercent, atLimit, ...change });
      toast.success("Budget saved");
    } catch (error) {
      toast.error(error instanceof ApiError ? error.message : "The budget could not be saved.");
    }
  };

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
          error={errors[row.field]}
          onCommit={(value) => void commit(row.field, value)}
        />
      ))}
      <SettingsRow label="Warning threshold" description="Show a warning before the budget is exhausted." htmlFor="budget-warn">
        <Select
          id="budget-warn"
          className="w-[220px] max-[780px]:w-full"
          value={String(warnAtPercent)}
          onChange={(event) => void saveRule({ warnAtPercent: Number(event.target.value) })}
        >
          {[...new Set([50, 75, 80, 90, warnAtPercent])].sort((a, b) => a - b).map((percent) => (
            <option key={percent} value={percent}>
              At {percent}%
            </option>
          ))}
        </Select>
      </SettingsRow>
      <SettingsRow label="At the limit" description="Existing agents keep running unless explicitly stopped." htmlFor="budget-limit">
        <Select
          id="budget-limit"
          className="w-[220px] max-[780px]:w-full"
          value={atLimit}
          onChange={(event) => void saveRule({ atLimit: event.target.value as BudgetLimitAction })}
        >
          <option value="BlockNewAgents">Block new agents</option>
          <option value="WarnOnly">Warn only</option>
        </Select>
      </SettingsRow>
    </SettingsSection>
  );
}
