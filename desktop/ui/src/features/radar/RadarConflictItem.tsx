import { ChevronRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Hint } from "../../components/Hint";
import { RiskTag } from "../../components/RiskTag";
import { ConflictFileList } from "./ConflictFileList";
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
  const second = rest[0];
  const more = rest.length - 1;
  const target = conflict.lanes.find((lane) => !lane.isMain) ?? first;
  const openDiff = () => navigate({ name: "lane", view: "diff", repositoryId, laneId: target.laneId, path: conflict.paths[0] ?? null });

  return (
    <details
      open={open}
      onToggle={(event) => onToggle(event.currentTarget.open)}
      className={cn(
        "group rounded-[var(--r-md)] border bg-surface",
        conflict.risk === "high" ? "border-[color-mix(in_srgb,var(--warn)_45%,var(--line))]" : "border-line"
      )}
    >
      <summary className="grid min-h-7 cursor-pointer list-none select-none grid-cols-[6ch_minmax(0,1fr)_auto_16px] items-center gap-4 rounded-[calc(var(--r-md)-1px)] px-4 py-3 group-open:rounded-b-none hover:bg-raised @max-xl/radar:grid-cols-[auto_minmax(0,1fr)_16px] @max-xl/radar:gap-x-3 [&::-webkit-details-marker]:hidden">
        <RiskTag level={conflict.risk}>{conflict.risk === "high" ? "High" : "Low"}</RiskTag>
        <Hint label={conflict.lanes.map((lane) => lane.label).join(" ↔ ")}>
          <span className="flex min-w-0 items-baseline gap-2 whitespace-nowrap" data-conflict-lanes="">
            <span className="sr-only">{`${first.label} overlaps with ${rest.map((lane) => lane.label).join(", ")}`}</span>
            <strong className="min-w-0 truncate" aria-hidden="true">{first.label}</strong>
            {second && (
              <>
                <span className="flex-none text-muted-foreground" aria-hidden="true">
                  ↔
                </span>
                <strong className="min-w-0 truncate" aria-hidden="true">{second.label}</strong>
              </>
            )}
            {more > 0 && (
              <span className="flex-none text-muted-foreground" aria-hidden="true">
                +{more}
              </span>
            )}
          </span>
        </Hint>
        <small className="whitespace-nowrap text-muted-foreground @max-xl/radar:col-start-2 @max-xl/radar:row-start-2">
          {count} shared {count === 1 ? "file" : "files"}
        </small>
        <ChevronRight
          className="size-4 text-muted-foreground transition-[rotate] duration-150 group-open:rotate-90 @max-xl/radar:col-start-3 @max-xl/radar:row-start-1"
          strokeWidth={1.8}
          aria-hidden="true"
        />
      </summary>
      <div className="grid gap-3 pt-1 pr-4 pb-4 pl-[calc(16px+6ch+14px)] @max-xl/radar:px-3.5">
        <ConflictFileList paths={conflict.paths} />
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
