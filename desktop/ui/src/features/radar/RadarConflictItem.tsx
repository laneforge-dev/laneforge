import { ChevronRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { RiskTag } from "../../components/RiskTag";
import { navigate } from "../../router/useRoute";
import { cn } from "@/lib/utils";
import type { RadarConflictModel } from "./workspaceRadar";

interface RadarConflictItemProps {
  repositoryId: string;
  conflict: RadarConflictModel;
  open: boolean;
  onToggle: (open: boolean) => void;
}

export function RadarConflictItem({ repositoryId, conflict, open, onToggle }: RadarConflictItemProps) {
  const count = conflict.paths.length;
  const [first, ...rest] = conflict.lanes;
  const target = conflict.lanes.find((lane) => !lane.isMain) ?? first;
  const openDiff = () => navigate({ name: "diff", repositoryId, laneId: target.laneId, path: conflict.paths[0] ?? null });

  return (
    <details
      open={open}
      onToggle={(event) => onToggle(event.currentTarget.open)}
      className={cn(
        "group rounded-[var(--r-md)] border bg-surface",
        conflict.risk === "high" ? "border-[color-mix(in_srgb,var(--warn)_45%,var(--line))]" : "border-line"
      )}
    >
      <summary className="grid min-h-7 cursor-pointer list-none grid-cols-[6ch_minmax(0,1fr)_auto_16px] items-center gap-4 rounded-[inherit] px-4 py-3 hover:bg-raised max-[780px]:grid-cols-[auto_minmax(0,1fr)_16px] max-[780px]:gap-x-3 [&::-webkit-details-marker]:hidden">
        <RiskTag level={conflict.risk}>{conflict.risk === "high" ? "High" : "Low"}</RiskTag>
        <span className="flex min-w-0 flex-wrap items-baseline gap-x-2 gap-y-1">
          <strong>{first.label}</strong>
          {rest.map((lane) => (
            <span key={lane.laneId} className="contents">
              <span className="text-muted-foreground" aria-label="overlaps with">
                ↔
              </span>
              <strong>{lane.label}</strong>
            </span>
          ))}
        </span>
        <small className="whitespace-nowrap text-muted-foreground max-[780px]:col-start-2 max-[780px]:row-start-2 max-[780px]:whitespace-normal">
          {count} shared {count === 1 ? "file" : "files"}
        </small>
        <ChevronRight
          className="size-4 text-muted-foreground transition-[rotate] duration-150 group-open:rotate-90 max-[780px]:col-start-3 max-[780px]:row-start-1"
          strokeWidth={1.8}
          aria-hidden="true"
        />
      </summary>
      <div className="grid gap-3 pt-1 pr-4 pb-4 pl-[calc(16px+6ch+14px)] max-[780px]:px-3.5">
        <ul className="m-0 flex list-none flex-wrap gap-2 p-0">
          {conflict.paths.map((path) => (
            <li key={path}>
              <code className="inline-block rounded-[6px] border border-line bg-raised px-2 py-[3px] text-xs">{path}</code>
            </li>
          ))}
        </ul>
        <p className="max-w-[620px] text-muted-foreground">
          {conflict.summary ??
            `These lanes change the same ${count === 1 ? "file" : "files"}. Whichever merges second has to reconcile the changes.`}
        </p>
        <div className="flex flex-wrap gap-2">
          <Button variant="default" onClick={openDiff}>
            Open diff
          </Button>
        </div>
      </div>
    </details>
  );
}
