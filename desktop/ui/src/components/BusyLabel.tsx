import { Loader2 } from "lucide-react";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface BusyLabelProps {
  label?: string;
  announce?: boolean;
  className?: string;
}

export function BusyLabel({ label = t("common.loading"), announce = false, className }: BusyLabelProps) {
  return (
    <span
      data-slot="busy-label"
      role={announce ? "status" : undefined}
      aria-live={announce ? "polite" : undefined}
      className={cn("inline-flex min-w-0 items-center gap-2 text-muted-foreground", className)}
    >
      <Loader2 className="size-4 shrink-0 animate-spin motion-reduce:animate-none" aria-hidden="true" />
      <span className="truncate">{label}</span>
    </span>
  );
}
