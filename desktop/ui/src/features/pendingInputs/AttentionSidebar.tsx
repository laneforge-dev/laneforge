import { Check } from "lucide-react";
import type { PendingInput, PendingInputDecision, PendingInputKind } from "../../api/types/pendingInputs";
import { Eyebrow } from "../../components/Eyebrow";
import { Segmented } from "../../components/Segmented";
import { relativeTime, shortAge } from "../../lib/format";
import { cn } from "@/lib/utils";

export type AttentionFilter = "all" | "requests" | "responses" | "conflicts";

interface AttentionSidebarProps {
  inputs: PendingInput[];
  responses: number;
  conflicts: number;
  decided: PendingInput[];
  laneName: (sessionId: string) => string;
  filter: AttentionFilter;
  onFilter: (filter: AttentionFilter) => void;
  now: number;
}

const categories: { label: string; detail: string; kinds: PendingInputKind[] }[] = [
  { label: "Approvals", detail: "Commands and edits", kinds: ["Approval"] },
  { label: "Questions", detail: "Decisions and input", kinds: ["Question", "Elicitation"] },
  { label: "Plans", detail: "Plan reviews", kinds: ["Plan"] }
];

const decisionLabels: Record<PendingInputDecision, string> = {
  Allow: "Allowed",
  AllowForSession: "Allowed for session",
  Deny: "Denied"
};

const cardClass = "grid gap-0 rounded-[var(--r-md)] border border-line bg-surface p-4";
const rowClass = "grid grid-cols-[auto_minmax(0,1fr)] items-center gap-3 border-b border-line py-3 last:border-b-0";

export function AttentionSidebar({ inputs, responses, conflicts, decided, laneName, filter, onFilter, now }: AttentionSidebarProps) {
  const oldest = inputs.reduce<string | null>((current, input) => (current === null || input.createdAt < current ? input.createdAt : current), null);
  const rows = [
    ...categories
      .map((category) => ({ ...category, count: inputs.filter((input) => category.kinds.includes(input.kind)).length }))
      .filter((category) => category.count > 0),
    ...(responses > 0 ? [{ label: "Responses", detail: "Finished turns to review", count: responses }] : []),
    ...(conflicts > 0 ? [{ label: "Conflicts", detail: "Shared files", count: conflicts }] : [])
  ];

  return (
    <aside className="sticky top-4 grid min-w-0 gap-4 @max-[880px]/needs-you:contents">
      <div className="grid min-w-0 gap-4 @max-[880px]/needs-you:order-first @max-[880px]/needs-you:grid-cols-2 @max-[880px]/needs-you:items-start @max-[520px]/needs-you:grid-cols-1">
        <section className={cardClass}>
          <Eyebrow>Queue</Eyebrow>
          <div className="mt-3 grid grid-cols-2 gap-px overflow-hidden rounded-[var(--r-md)] border border-line bg-line">
            <div className="grid gap-1 bg-surface p-4">
              <strong className="font-mono text-[26px] tracking-[-.04em]">{inputs.length + responses + conflicts}</strong>
              <small className="text-xs text-muted-foreground">waiting</small>
            </div>
            <div className="grid gap-1 bg-surface p-4">
              <strong className="font-mono text-[26px] tracking-[-.04em]">{oldest ? shortAge(oldest, now) : "—"}</strong>
              <small className="text-xs text-muted-foreground">oldest</small>
            </div>
          </div>
          {rows.map((row) => (
            <div key={row.label} className={rowClass}>
              <span className="tabular-nums">{row.count}</span>
              <div className="grid min-w-0 gap-1">
                <strong>{row.label}</strong>
                <small className="text-muted-foreground">{row.detail}</small>
              </div>
            </div>
          ))}
        </section>
        <section className={cn(cardClass, "@container/show")}>
          <h3>Show</h3>
          <Segmented
            label="Show"
            value={filter}
            onChange={onFilter}
            className="mt-3 w-full auto-cols-auto *:px-2 @max-[250px]/show:grid-flow-row @max-[250px]/show:grid-cols-2"
            options={[
              { value: "all", label: "All" },
              { value: "requests", label: "Requests" },
              { value: "responses", label: "Replies" },
              { value: "conflicts", label: "Conflicts" }
            ]}
          />
        </section>
      </div>
      <section className={cardClass}>
        <h3>Recently decided</h3>
        {decided.length === 0 ? (
          <p className="mt-2 text-muted-foreground">Decisions you make here show up in this list.</p>
        ) : (
          decided.map((input) => (
            <div key={input.id} className={rowClass}>
              <Check className="size-4 text-good" aria-hidden="true" />
              <div className="grid min-w-0 gap-1">
                <strong className="truncate">{input.title}</strong>
                <small className="truncate text-muted-foreground">
                  {input.decision ? `${decisionLabels[input.decision]} · ` : ""}
                  {laneName(input.sessionId)} · {relativeTime(input.resolvedAt ?? input.createdAt)}
                </small>
              </div>
            </div>
          ))
        )}
      </section>
    </aside>
  );
}
