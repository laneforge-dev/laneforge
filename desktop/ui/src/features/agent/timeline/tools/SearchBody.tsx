import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "./ToolDetail";

interface SearchBodyProps {
  detail: Extract<ToolDetail, { kind: "search" }>;
}

export function SearchBody({ detail }: SearchBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      <p className="m-0 flex min-w-0 flex-wrap gap-x-3 text-xs text-muted-foreground">
        <span className="font-mono text-text">{detail.query}</span>
        {detail.scope && <span className="truncate font-mono">in {detail.scope}</span>}
        {detail.truncated && <span>results truncated</span>}
      </p>
      {detail.output ? <OutputBlock text={detail.output} label="Search results" /> : <p className="m-0 text-xs text-muted-foreground">No results.</p>}
    </div>
  );
}
