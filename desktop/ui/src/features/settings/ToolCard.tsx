import type { ReactNode } from "react";
import { Callout } from "@/components/Callout";
import { LoaderCircle } from "lucide-react";
import { StatusIcon, type StatusTone } from "@/components/StatusIcon";
import { SettingsInfo } from "@/components/settings/SettingsInfo";
import { t } from "@/i18n";

export type ToolStatus = "ready" | "attention" | "checking";

export function RowCard({ children }: { children: ReactNode }) {
  return <div data-variant="list" className="border-t border-divider">{children}</div>;
}

function StatusLabel({ status }: { status: ToolStatus }) {
  switch (status) {
    case "ready":
      return (
        <span className="ml-auto flex items-center gap-1.5 text-[12px] text-muted-foreground">
          <StatusIcon tone="success" />
          {t("settings.card.ready")}
        </span>
      );
    case "checking":
      return (
        <span className="ml-auto flex items-center gap-1.5 text-[12px] text-muted-foreground">
          <LoaderCircle aria-hidden="true" className="size-3.5 animate-spin" />
          {t("settings.card.checking")}
        </span>
      );
    default:
      return (
        <span className="ml-auto flex items-center gap-1.5 text-[12px] font-medium">
          <StatusIcon tone="warning" />
          {t("settings.card.needsAttention")}
        </span>
      );
  }
}

interface ToolCardProps {
  name: string;
  version?: string | null;
  status: ToolStatus;
  info?: ReactNode;
  problems?: ReactNode;
  children: ReactNode;
}

export function ToolCard({ name, version, status, info, problems, children }: ToolCardProps) {
  return (
    <section aria-label={name} className="grid gap-2">
      <header className="flex min-h-6 items-center gap-2">
        <h3 className="text-[13.5px] font-semibold">{name}</h3>
        {info && <SettingsInfo subject={name}>{info}</SettingsInfo>}
        {version && <span className="text-[12px] text-muted-foreground tabular-nums">{version}</span>}
        <StatusLabel status={status} />
      </header>
      <div data-variant="list" className="border-t border-divider">
        {problems}
        <dl className="m-0 grid grid-cols-[max-content_minmax(0,1fr)_auto] gap-x-4">{children}</dl>
      </div>
    </section>
  );
}

interface ProblemRowProps {
  title: string;
  detail?: ReactNode;
  action?: ReactNode;
  tone?: Extract<StatusTone, "warning" | "error">;
}

export function ProblemRow({ title, detail, action, tone = "warning" }: ProblemRowProps) {
  return (
    <Callout role="group" aria-label={title} tone={tone} title={title} action={action} className="my-2">
      {detail && <span className="[overflow-wrap:anywhere]">{detail}</span>}
    </Callout>
  );
}

interface DetailRowProps {
  label: string;
  info?: ReactNode;
  infoSubject?: string;
  children: ReactNode;
  action?: ReactNode;
}

export function DetailRow({ label, info, infoSubject, children, action }: DetailRowProps) {
  return (
    <div className="col-span-3 grid min-h-11 grid-cols-subgrid items-center border-b border-divider py-2 text-[12.5px] last:border-b-0">
      <dt className="flex min-w-[120px] items-center gap-1.5 whitespace-nowrap text-muted-foreground">
        {label}
        {info && <SettingsInfo subject={infoSubject ?? label}>{info}</SettingsInfo>}
      </dt>
      <dd className="m-0 min-w-0 [overflow-wrap:anywhere]">{children}</dd>
      <dd className="m-0 flex justify-end">{action}</dd>
    </div>
  );
}
