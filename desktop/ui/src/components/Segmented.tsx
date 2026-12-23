import type { ReactNode } from "react";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/toggle-group";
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
  compact?: boolean;
}

export function Segmented<T extends string>({ label, value, options, onChange, className, compact = false }: SegmentedProps<T>) {
  return (
    <ToggleGroup
      type="single"
      aria-label={label}
      value={value}
      onValueChange={(next) => next && onChange(next as T)}
      className={cn(compact && "auto-cols-auto p-0.5", className)}
    >
      {options.map((option) => (
        <ToggleGroupItem key={option.value} value={option.value} className={compact ? "min-h-6 px-2 py-0 text-[12px] max-[780px]:px-1.5 max-[780px]:text-[11px]" : "max-[780px]:px-2 max-[780px]:text-[11px]"}>
          {option.label}
        </ToggleGroupItem>
      ))}
    </ToggleGroup>
  );
}
