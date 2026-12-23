import { useMemo } from "react";
import { cn } from "@/lib/utils";
import { highlightCode } from "./highlightCode";
import { LineLimitFooter } from "./LineLimitFooter";
import { parseReadOutput } from "./readLines";
import { SyntaxText } from "@/features/agent/timeline/tools/SyntaxText";
import { useLineLimit } from "./useLineLimit";
import { useSyntaxHighlight } from "./useSyntaxHighlight";

interface FileContentProps {
  text: string;
  path: string;
  label: string;
}

export function FileContent({ text, path, label }: FileContentProps) {
  const lines = useMemo(() => parseReadOutput(text), [text]);
  const limit = useLineLimit(lines.length);
  const segments = useSyntaxHighlight(lines, path, highlightCode);
  const numbered = lines.some((line) => line.number !== null);
  return (
    <div className="mt-2 min-w-0">
      <div role="group" aria-label={label} className="overflow-x-auto rounded-md bg-surface font-mono text-xs">
        <div className="w-max min-w-full py-1">
          {lines.slice(0, limit.visible).map((line, index) => (
            <div key={index} className={cn("flex", line.code ? "text-text" : "text-muted-foreground")}>
              {numbered && (
                <span className="w-10 flex-none pr-3 text-right text-faint select-none" aria-hidden="true">
                  {line.number}
                </span>
              )}
              <span className={cn("pr-2 whitespace-pre", !numbered && "pl-2")}>
                {segments ? <SyntaxText segments={segments[index]} /> : line.text}
              </span>
            </div>
          ))}
        </div>
      </div>
      <LineLimitFooter limit={limit} total={lines.length} />
    </div>
  );
}
