import { cn } from "@/lib/utils";
import type { DiffLine } from "./DiffLine";
import { LineLimitFooter } from "./LineLimitFooter";
import { useLineLimit } from "./useLineLimit";

const rowClass: Record<DiffLine["kind"], string> = {
  add: "bg-good-soft text-good",
  remove: "bg-warn-soft text-warn",
  context: "text-text",
  gap: "text-muted-foreground"
};

const marker: Record<DiffLine["kind"], string> = { add: "+", remove: "-", context: " ", gap: "⋯" };

interface InlineDiffProps {
  lines: DiffLine[];
  label: string;
}

export function InlineDiff({ lines, label }: InlineDiffProps) {
  const limit = useLineLimit(lines.length);
  const numbered = lines.some((line) => line.oldNumber !== null || line.newNumber !== null);
  if (lines.length === 0) {
    return <p className="mt-1 text-xs text-muted-foreground">No content changes.</p>;
  }

  return (
    <div className="min-w-0">
      <div role="group" aria-label={label} className="overflow-x-auto rounded-[5px] bg-bg py-1 font-mono text-xs">
        {lines.slice(0, limit.visible).map((line, index) => (
          <div key={index} className={cn("flex min-w-max", rowClass[line.kind])}>
            {numbered && (
              <span className="w-10 flex-none pr-2 text-right text-faint select-none" aria-hidden="true">
                {line.kind === "add" ? line.newNumber : line.kind === "gap" ? "" : line.oldNumber}
              </span>
            )}
            <span className="w-4 flex-none text-center select-none">
              {line.kind === "add" ? <span aria-label="added">+</span> : line.kind === "remove" ? <span aria-label="removed">-</span> : marker[line.kind]}
            </span>
            <span className="pr-2 whitespace-pre">{line.text}</span>
          </div>
        ))}
      </div>
      <LineLimitFooter limit={limit} total={lines.length} />
    </div>
  );
}
