import { useMemo } from "react";
import { Layers, ShieldQuestion } from "lucide-react";
import { getLocale, t } from "@/i18n";
import { StatusIcon } from "@/components/StatusIcon";
import { normalizeTool } from "../../../domain/timeline/tools/normalizeTool";
import type { LaneContext } from "../../../domain/timeline/laneFiles";
import type { GroupEntry } from "./chatRows";
import { Disclosure } from "./Disclosure";
import { ToolCard } from "./tools/ToolCard";

interface ToolGroupProps {
  entries: GroupEntry[];
  context: LaneContext | null;
}

interface ToolCounts {
  commands: number;
  reads: number;
  edits: number;
  searches: number;
  others: number;
}

function countTools(entries: GroupEntry[]): { counts: ToolCounts; failed: boolean } {
  const counts: ToolCounts = { commands: 0, reads: 0, edits: 0, searches: 0, others: 0 };
  let failed = false;
  for (const entry of entries) {
    if (entry.kind !== "tool") {
      continue;
    }

    const tool = normalizeTool(entry.entry.item);
    failed ||= tool.isError;
    switch (tool.detail.kind) {
      case "command":
        counts.commands += 1;
        break;
      case "read":
        counts.reads += 1;
        break;
      case "edit":
        counts.edits += Math.max(1, tool.detail.files.length);
        break;
      case "search":
        counts.searches += 1;
        break;
      default:
        counts.others += 1;
    }
  }

  return { counts, failed };
}

function toolGroupSummary(counts: ToolCounts): string {
  const parts = [
    counts.commands > 0 ? t("agent.timeline.group.commands", { count: counts.commands }) : null,
    counts.reads > 0 ? t("agent.timeline.group.reads", { count: counts.reads }) : null,
    counts.edits > 0 ? t("agent.timeline.group.edits", { count: counts.edits }) : null,
    counts.searches > 0 ? t("agent.timeline.group.searches", { count: counts.searches }) : null,
    counts.others > 0 ? t("agent.timeline.group.others", { count: counts.others }) : null
  ].filter((part): part is string => part !== null);
  const text = new Intl.ListFormat(getLocale(), { style: "long", type: "conjunction" }).format(parts);
  return text.charAt(0).toLocaleUpperCase(getLocale()) + text.slice(1);
}

export function ToolGroup({ entries, context }: ToolGroupProps) {
  const { counts, failed } = useMemo(() => countTools(entries), [entries]);
  const awaiting = entries.some((entry) => entry.kind === "tool" && entry.entry.approval === "pending");
  return (
    <Disclosure
      bare
      tone={failed ? "error" : "normal"}
      summary={
        <span data-tool-group="" className="flex min-w-0 flex-1 items-center gap-2">
          <Layers className="size-3.5 flex-none" strokeWidth={1.8} aria-hidden="true" />
          <span className="min-w-0 truncate">{toolGroupSummary(counts)}</span>
          {failed && <StatusIcon tone="error" aria-label={t("agent.timeline.group.failed")} />}
          {awaiting && <StatusIcon tone="warning" icon={ShieldQuestion} role="img" data-approval="pending" aria-label={t("agent.timeline.approval.pending")} />}
        </span>
      }
    >
      <ul className="m-0 grid list-none gap-0.5 p-0" aria-label={t("agent.timeline.group.label")}>
        {entries.map((entry) =>
          entry.kind === "tool" ? (
            <li key={entry.entry.item.key} className="min-w-0">
              <ToolCard payload={entry.entry.item} context={context} approval={entry.entry.approval} />
            </li>
          ) : (
            <li key={entry.item.key} className="min-w-0">
              <Disclosure summary={<span className="min-w-0 truncate">{t("agent.timeline.thinking")}</span>}>
                <p className="whitespace-pre-wrap text-muted-foreground">{entry.item.text}</p>
              </Disclosure>
            </li>
          )
        )}
      </ul>
    </Disclosure>
  );
}
