import { cn } from "@/lib/utils";
import type { DiffLine } from "./DiffLine";
import { highlightDiff } from "./highlightDiff";
import { LineLimitFooter } from "./LineLimitFooter";
import { SyntaxText } from "@/features/syntax/SyntaxText";
import { useLineLimit } from "./useLineLimit";
import { useSyntaxHighlight } from "./useSyntaxHighlight";

const rowClass: Record<DiffLine["kind"], string> = {
  add: "bg-good-soft text-text",
  remove: "bg-warn-soft text-text",
  context: "text-text",
  gap: "text-muted-foreground"
};

const markerClass: Record<DiffLine["kind"], string> = {
  add: "text-good",
  remove: "text-warn",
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
    return <p className="mt-1 text-xs text-muted-foreground">No content changes.</p>;
  }

  return (
    <div className="min-w-0">
      <div role="group" aria-label={label} className="overflow-x-auto rounded-[5px] bg-bg font-mono text-xs">
        <div className="w-max min-w-full py-1">
          {lines.slice(0, limit.visible).map((line, index) => (
            <div key={index} className={cn("flex", rowClass[line.kind])}>
              {numbered && (
                <span className="w-10 flex-none pr-2 text-right text-faint select-none" aria-hidden="true">
                  {line.kind === "remove" ? line.oldNumber : line.kind === "gap" ? "" : line.newNumber ?? line.oldNumber}
                </span>
              )}
              <span className={cn("w-4 flex-none text-center select-none", markerClass[line.kind])}>
                {line.kind === "add" ? <span aria-label="added">+</span> : line.kind === "remove" ? <span aria-label="removed">-</span> : marker[line.kind]}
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
