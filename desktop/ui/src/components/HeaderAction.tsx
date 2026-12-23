import type { ComponentProps, ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { ariaKeyShortcuts } from "@/lib/keys";
import { Hint } from "./Hint";

export const headerPrimaryAttribute = "data-header-primary";

type HeaderButtonProps = Omit<ComponentProps<typeof Button>, "variant"> & {
  primary?: boolean;
};

export function HeaderButton({ primary = false, size = "icon-sm", className, ...props }: HeaderButtonProps) {
  return (
    <Button
      variant={primary ? "outline" : "ghost"}
      size={size}
      {...{ [headerPrimaryAttribute]: primary ? "" : undefined }}
      className={cn(!primary && "hover:bg-raised", className)}
      {...props}
    />
  );
}

type HeaderActionProps = Omit<HeaderButtonProps, "aria-label" | "children"> & {
  label: string;
  icon: ReactNode;
  keys?: string[];
};

export function HeaderAction({ label, icon, keys, ...props }: HeaderActionProps) {
  return (
    <Hint label={label} keys={keys}>
      <HeaderButton aria-label={label} aria-keyshortcuts={keys && keys.length > 0 ? ariaKeyShortcuts(keys) : undefined} {...props}>
        {icon}
      </HeaderButton>
    </Hint>
  );
}

const wordModifiers = new Set(["Ctrl", "Alt", "Shift"]);

export function shortcutHintText(keys: string[]): string {
  return keys.reduce((text, key, index) => (index === 0 ? key : `${text}${wordModifiers.has(keys[index - 1]) ? "+" : ""}${key}`), "");
}

export function ShortcutHint({ keys, className }: { keys: string[]; className?: string }) {
  return (
    <span
      aria-hidden="true"
      data-shortcut={shortcutHintText(keys)}
      className={cn("pointer-events-none font-sans text-[11px] leading-none tracking-wide text-muted-foreground tabular-nums after:content-[attr(data-shortcut)]", className)}
    />
  );
}
