import type { ReactNode } from "react";

interface SettingsSectionProps {
  id: string;
  title: string;
  description?: string;
  action?: ReactNode;
  children: ReactNode;
}

export function SettingsSection({ id, title, description, action, children }: SettingsSectionProps) {
  return (
    <section aria-labelledby={id} className="grid gap-4">
      <div className="flex items-end justify-between gap-5 max-[780px]:flex-col max-[780px]:items-start">
        <div className="grid gap-2">
          <h3 id={id}>{title}</h3>
          {description && <p className="max-w-[620px] text-muted-foreground">{description}</p>}
        </div>
        {action}
      </div>
      <div className="rounded-[var(--r-md)] border border-line bg-surface px-4">{children}</div>
    </section>
  );
}
