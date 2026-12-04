import * as ToggleGroup from "@radix-ui/react-toggle-group";
import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export interface SegmentedOption<T extends string> {
  value: T;
  label: ReactNode;
}

interface SegmentedProps<T extends string> {
  label: string;
  value: T;
  options: SegmentedOption<T>[];
  onChange: (value: T) => void;
  className?: string;
}

export function Segmented<T extends string>({ label, value, options, onChange, className }: SegmentedProps<T>) {
  return (
    <ToggleGroup.Root
      type="single"
      aria-label={label}
      value={value}
      onValueChange={(next) => next && onChange(next as T)}
      className={cn(
        "inline-grid auto-cols-fr grid-flow-col gap-0.5 rounded-[9px] border border-line bg-surface p-[3px]",
        className
      )}
    >
      {options.map((option) => (
        <ToggleGroup.Item
          key={option.value}
          value={option.value}
          className="min-h-[30px] cursor-pointer rounded-[6px] px-3 py-1 whitespace-nowrap text-muted-foreground hover:bg-[color-mix(in_srgb,var(--surface-soft)_55%,transparent)] hover:text-text data-[state=on]:bg-soft data-[state=on]:text-text max-[780px]:px-2 max-[780px]:text-[11px]"
        >
          {option.label}
        </ToggleGroup.Item>
      ))}
    </ToggleGroup.Root>
  );
}
