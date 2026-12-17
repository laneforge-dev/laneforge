import { useEffect, useState, type KeyboardEvent, type ReactNode } from "react";
import { Input } from "@/components/ui/input";
import { SettingsRow } from "./SettingsRow";

interface BudgetRowProps {
  id: string;
  label: string;
  description: string;
  value: number | null;
  error?: string | null;
  onCommit: (value: number | null) => void;
  children?: ReactNode;
}

export function parseBudget(text: string): number | null | "invalid" {
  const trimmed = text.trim().replace(/^\$/, "");
  if (trimmed === "") {
    return null;
  }

  const value = Number(trimmed);
  return Number.isFinite(value) && value > 0 ? value : "invalid";
}

export function BudgetRow({ id, label, description, value, error, onCommit, children }: BudgetRowProps) {
  const [draft, setDraft] = useState(value === null ? "" : String(value));
  const [invalid, setInvalid] = useState(false);

  useEffect(() => setDraft(value === null ? "" : String(value)), [value]);

  const commit = () => {
    const parsed = parseBudget(draft);
    if (parsed === "invalid") {
      setInvalid(true);
      return;
    }

    setInvalid(false);
    if (parsed !== value) {
      onCommit(parsed);
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === "Enter") {
      event.currentTarget.blur();
    } else if (event.key === "Escape") {
      setDraft(value === null ? "" : String(value));
      setInvalid(false);
    }
  };

  return (
    <SettingsRow
      label={label}
      description={description}
      htmlFor={id}
      error={invalid ? "Enter an amount in USD above 0, or leave it empty." : error}
    >
      <span className="text-xs text-muted-foreground">$</span>
      <Input
        id={id}
        inputMode="decimal"
        className="w-[120px] text-center font-mono"
        placeholder="No limit"
        value={draft}
        onChange={(event) => setDraft(event.target.value)}
        onBlur={commit}
        onKeyDown={onKeyDown}
        aria-invalid={invalid || Boolean(error)}
      />
      {children}
    </SettingsRow>
  );
}
