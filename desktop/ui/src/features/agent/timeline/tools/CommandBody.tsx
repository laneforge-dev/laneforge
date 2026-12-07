import { cn } from "@/lib/utils";
import { codeBlockClass } from "./codeBlockClass";
import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "./ToolDetail";

interface CommandBodyProps {
  detail: Extract<ToolDetail, { kind: "command" }>;
}

export function CommandBody({ detail }: CommandBodyProps) {
  const multiline = detail.command.includes("\n");
  return (
    <div className="grid min-w-0 gap-1">
      {(detail.description || detail.cwd) && (
        <p className="m-0 flex min-w-0 flex-wrap gap-x-3 text-xs text-muted-foreground">
          {detail.description && <span>{detail.description}</span>}
          {detail.cwd && <span className="truncate font-mono">in {detail.cwd}</span>}
        </p>
      )}
      {multiline && <pre className={cn(codeBlockClass, "max-h-80 overflow-auto")} aria-label="Command">{detail.command}</pre>}
      {detail.output ? (
        <OutputBlock text={detail.output} label="Command output" previewLines={5} />
      ) : (
        <p className="m-0 text-xs text-muted-foreground">No output.</p>
      )}
    </div>
  );
}
