import type { ComponentProps, ReactNode } from "react";
import { Plus, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export const propertyChipClass = "min-h-7 gap-1.5 rounded-md border-transparent bg-raised/60 px-2 py-0 text-xs font-normal text-text [&_svg:not([class*='size-'])]:size-3.5";

interface ChipProps extends ComponentProps<"span"> {
  code?: ReactNode;
  icon?: ReactNode;
  onRemove?: () => void;
  removeLabel?: string;
}

export function Chip({ code, icon, onRemove, removeLabel, className, children, ...props }: ChipProps) {
  return (
    <span
      data-slot="chip"
      className={cn("inline-flex h-6 max-w-full min-w-0 items-center gap-1.5 rounded-md bg-raised px-2 text-xs text-text", onRemove && "pr-0.5", className)}
      {...props}
    >
      {icon}
      {code && <span className="flex-none font-mono text-[11px] text-text">{code}</span>}
      <span className="min-w-0 truncate">{children}</span>
      {onRemove && (
        <Button type="button" variant="ghost" size="icon-xs" aria-label={removeLabel} className="size-5 rounded-sm" onClick={onRemove}>
          <X aria-hidden="true" />
        </Button>
      )}
    </span>
  );
}

interface AddChipProps extends ComponentProps<typeof Button> {
  icon?: ReactNode;
}

export function AddChip({ icon = <Plus aria-hidden="true" />, className, children, ...props }: AddChipProps) {
  return (
    <Button type="button" variant="ghost" size="xs" className={cn(propertyChipClass, "text-muted-foreground hover:text-text", !children && "w-7 justify-center px-0", className)} {...props}>
      {icon}
      {children}
    </Button>
  );
}
