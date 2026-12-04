import type { ReactNode } from "react";

interface SettingsRowProps {
  label: ReactNode;
  description?: ReactNode;
  htmlFor?: string;
  error?: string | null;
  children?: ReactNode;
}

export function SettingsRow({ label, description, htmlFor, error, children }: SettingsRowProps) {
  const Label = htmlFor ? "label" : "div";
  return (
    <div className="grid grid-cols-[minmax(0,1fr)_auto] items-start gap-x-4 gap-y-1 border-b border-line py-3 last:border-b-0 max-[780px]:grid-cols-1">
      <div className="grid min-w-0 gap-1">
        <Label htmlFor={htmlFor} className="font-bold [overflow-wrap:anywhere]">
          {label}
        </Label>
        {description && <small className="text-muted-foreground [overflow-wrap:anywhere]">{description}</small>}
      </div>
      {children && <div className="flex min-w-0 flex-wrap items-center justify-end gap-2 max-[780px]:justify-start">{children}</div>}
      {error && (
        <p role="alert" className="col-span-full text-xs text-warn">
          {error}
        </p>
      )}
    </div>
  );
}
