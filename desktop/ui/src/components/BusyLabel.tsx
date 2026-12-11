import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

interface BusyLabelProps {
  busy: boolean;
  label: ReactNode;
  busyLabel: ReactNode;
}

export function BusyLabel({ busy, label, busyLabel }: BusyLabelProps) {
  return (
    <span className="inline-grid justify-items-center">
      <span aria-hidden={busy || undefined} className={cn("col-start-1 row-start-1", busy && "invisible")}>
        {label}
      </span>
      <span aria-hidden={!busy || undefined} className={cn("col-start-1 row-start-1", !busy && "invisible")}>
        {busyLabel}
      </span>
    </span>
  );
}
