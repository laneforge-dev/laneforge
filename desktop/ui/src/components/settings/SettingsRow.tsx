import type { ReactNode } from "react";
import { cn } from "@/lib/utils";
import { FieldProvider } from "@/components/ui/field-context";
import { StatusIcon } from "@/components/StatusIcon";
import { SettingsInfo } from "./SettingsInfo";

interface SettingsRowProps {
  label: ReactNode;
  info?: ReactNode;
  infoSubject?: string;
  description?: ReactNode;
  warning?: ReactNode;
  htmlFor?: string;
  error?: string | null;
  stacked?: boolean;
  children?: ReactNode;
}

export function SettingsRow({ label, info, infoSubject, description, warning, htmlFor, error, stacked, children }: SettingsRowProps) {
  const Label = htmlFor ? "label" : "div";
  const errorId = htmlFor ? `${htmlFor}-error` : undefined;
  const subject = infoSubject ?? (typeof label === "string" ? label : "");

  return (
    <div className={cn("grid gap-x-4 gap-y-1 border-b border-divider py-3 last:border-b-0", description || warning ? "items-start" : "items-center", stacked ? "grid-cols-1 gap-y-2" : "grid-cols-[minmax(0,1fr)_auto] max-[780px]:grid-cols-1")}>
      <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-1">
        <div className="flex min-w-0 items-center gap-1.5">
          <Label htmlFor={htmlFor} className="min-w-0 text-[13px] font-medium text-text [overflow-wrap:anywhere]">
            {label}
          </Label>
          {info && <SettingsInfo subject={subject}>{info}</SettingsInfo>}
        </div>
        {description && <small className="text-muted-foreground [overflow-wrap:anywhere]">{description}</small>}
        {warning && (
          <small className="flex items-start gap-1.5 text-text [overflow-wrap:anywhere]">
            <StatusIcon tone="warning" className="mt-px" />
            <span>{warning}</span>
          </small>
        )}
      </div>
      {children && (
        <FieldProvider value={{ "aria-invalid": error ? true : undefined, "aria-describedby": error ? errorId : undefined }}>
          <div className={cn("flex min-w-0 flex-wrap items-center gap-2", stacked ? "justify-start" : "justify-end max-[780px]:justify-start")}>{children}</div>
        </FieldProvider>
      )}
      {error && (
        <p id={errorId} role="alert" className="col-span-full text-xs text-destructive">
          {error}
        </p>
      )}
    </div>
  );
}
