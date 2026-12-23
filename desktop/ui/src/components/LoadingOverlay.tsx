import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { BusyLabel } from "./BusyLabel";

interface LoadingOverlayProps extends Omit<ComponentProps<"div">, "children"> {
  label: string;
}

export function LoadingOverlay({ label, className, ...props }: LoadingOverlayProps) {
  return (
    <div
      role="status"
      aria-live="polite"
      data-slot="loading-overlay"
      className={cn("loading-overlay absolute inset-0 z-10 flex items-center justify-center bg-bg/70", className)}
      {...props}
    >
      <div className="flex max-w-[80%] rounded-[var(--r-md)] bg-surface px-4 py-2.5 text-[13px] text-text shadow-overlay">
        <BusyLabel label={label} className="text-text [&_svg]:text-muted-foreground" />
      </div>
    </div>
  );
}
