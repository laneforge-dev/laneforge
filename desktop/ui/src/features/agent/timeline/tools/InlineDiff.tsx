import { cn } from "@/lib/utils";
import { t } from "@/i18n";
import type { DiffLine } from "../../../../domain/timeline/tools/DiffLine";
import { highlightDiff } from "./highlightDiff";
import { LineLimitFooter } from "./LineLimitFooter";
import { SyntaxText } from "@/features/agent/timeline/tools/SyntaxText";
import { useLineLimit } from "./useLineLimit";
import { useSyntaxHighlight } from "./useSyntaxHighlight";

const rowClass: Record<DiffLine["kind"], string> = {
  add: "bg-good-soft text-text",
  remove: "bg-raised text-text",
  context: "text-text",
  gap: "text-muted-foreground"
};

const markerClass: Record<DiffLine["kind"], string> = {
  add: "text-good",
  remove: "text-muted-foreground",
  context: "",
  gap: ""
};

const marker: Record<DiffLine["kind"], string> = { add: "+", remove: "-", context: " ", gap: "⋯" };

interface InlineDiffProps {
  lines: DiffLine[];
  path: string;
  label: string;
}

export function InlineDiff({ lines, path, label }: InlineDiffProps) {
  const limit = useLineLimit(lines.length);
  const segments = useSyntaxHighlight(lines, path, highlightDiff);
  const numbered = lines.some((line) => line.oldNumber !== null || line.newNumber !== null);
  if (lines.length === 0) {
    return <p className="mt-1 text-xs text-muted-foreground">{t("agent.timeline.diff.noChanges")}</p>;
  }

  return (
    <div className="min-w-0">
      <div role="group" aria-label={label} className="overflow-x-auto rounded-md bg-surface font-mono text-xs">
        <div className="w-max min-w-full py-1">
          {lines.slice(0, limit.visible).map((line, index) => (
            <div key={index} className={cn("flex", rowClass[line.kind])}>
              {numbered && (
                <span className="w-10 flex-none pr-2 text-right text-faint select-none" aria-hidden="true">
                  {line.kind === "remove" ? line.oldNumber : line.kind === "gap" ? "" : line.newNumber ?? line.oldNumber}
                </span>
              )}
              <span className={cn("w-4 flex-none text-center select-none", markerClass[line.kind])}>
                {line.kind === "add" ? <span aria-label={t("agent.timeline.diff.added")}>+</span> : line.kind === "remove" ? <span aria-label={t("agent.timeline.diff.removed")}>-</span> : marker[line.kind]}
              </span>
              <span className="pr-2 whitespace-pre">{segments ? <SyntaxText segments={segments[index]} /> : line.text}</span>
            </div>
          ))}
        </div>
      </div>
      <LineLimitFooter limit={limit} total={lines.length} />
    </div>
  );
}
