import type { ReactNode } from "react";
import { QuietCard } from "@/components/QuietCard";
import { cn } from "@/lib/utils";

interface SettingsSectionProps {
  id: string;
  title: string;
  description?: string;
  action?: ReactNode;
  variant?: "card" | "list";
  children: ReactNode;
}

export function SettingsSection({ id, title, description, action, variant = "card", children }: SettingsSectionProps) {
  return (
    <section aria-labelledby={id} className={cn("grid", variant === "list" ? "gap-2" : "gap-4")}>
      <div className="flex items-end justify-between gap-5 max-[780px]:flex-col max-[780px]:items-start">
        <div className={cn("grid", variant === "list" ? "gap-1" : "gap-2")}>
          <h3 id={id}>{title}</h3>
          {description && <p className="max-w-[620px] text-muted-foreground">{description}</p>}
        </div>
        {action}
      </div>
      {variant === "list" ? (
        <div data-variant={variant} className="border-t border-divider">
          {children}
        </div>
      ) : (
        <QuietCard data-variant={variant} className="gap-0 px-4 py-0">
          {children}
        </QuietCard>
      )}
    </section>
  );
}
