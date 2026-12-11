import type { AgentSession } from "../../api/types/agents";
import { runLabel } from "./runLabel";

export function RunDivider({ run, number }: { run: AgentSession; number: number }) {
  const label = runLabel(run, number);
  return (
    <div role="separator" aria-label={label} className="my-4 flex items-center gap-3 text-[11px] text-muted-foreground">
      <span className="h-px flex-1 bg-line" aria-hidden="true" />
      <span className="max-w-[70%] truncate">{label}</span>
      <span className="h-px flex-1 bg-line" aria-hidden="true" />
    </div>
  );
}
