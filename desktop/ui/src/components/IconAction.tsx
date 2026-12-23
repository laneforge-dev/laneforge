import type { ComponentProps, ReactElement, ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { Hint } from "@/components/Hint";
import { t } from "@/i18n";
import { ariaKeyShortcuts } from "@/lib/keys";
import { cn } from "@/lib/utils";

export function ReasonHint({ label, reason, keys, children }: { label: string; reason: string | null; keys?: string[]; children: ReactElement }) {
  if (!reason) {
    return (
      <Hint label={label} keys={keys}>
        {children}
      </Hint>
    );
  }

  const text = t("repositories.lane.git.disabledHint", { label, reason });
  return (
    <Hint label={text} keys={keys}>
      <span tabIndex={0} className="inline-flex rounded-sm focus-ring" aria-label={text}>
        {children}
      </span>
    </Hint>
  );
}

type IconActionProps = {
  label: string;
  accessibleLabel?: string;
  reason?: string | null;
  keys?: string[];
  outlined?: boolean;
  children: ReactNode;
} & Omit<ComponentProps<typeof Button>, "aria-label" | "variant">;

export function IconAction({ label, accessibleLabel, reason = null, keys, outlined = false, size = "icon-xs", className, children, ...props }: IconActionProps) {
  const shownReason = props.disabled && !props.loading ? reason : null;
  return (
    <ReasonHint label={label} reason={shownReason} keys={keys}>
      <Button
        variant={outlined ? "outline" : "ghost"}
        size={size}
        aria-label={accessibleLabel ?? label}
        aria-keyshortcuts={keys && keys.length > 0 ? ariaKeyShortcuts(keys) : undefined}
        className={cn(!outlined && "hover:bg-raised", className)}
        {...props}
      >
        {children}
      </Button>
    </ReasonHint>
  );
}
