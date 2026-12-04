import { cn } from "@/lib/utils";
import type { PendingInput } from "../../api/types/pendingInputs";
import { vendorLabel } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { sessionState } from "../agents/sessionState";
import { RemoveLaneButton } from "./RemoveLaneButton";
import type { RadarLaneModel } from "./workspaceRadar";

interface RadarLaneMapProps {
  repositoryId: string;
  baseBranch: string;
  lanes: RadarLaneModel[];
  pending: Map<string, PendingInput>;
}

export function laneDetail(lane: RadarLaneModel, pending: Map<string, PendingInput>): string {
  const files = `${lane.fileCount} ${lane.fileCount === 1 ? "file" : "files"}`;
  if (lane.isMain) {
    return `Your checkout · ${files}`;
  }

  if (!lane.agent) {
    return files;
  }

  return `${vendorLabel(lane.agent.vendor).replace(" Code", "")} · ${files} · ${sessionState(lane.agent, pending.get(lane.agent.id)).label.toLowerCase()}`;
}

export function RadarLaneMap({ repositoryId, baseBranch, lanes, pending }: RadarLaneMapProps) {
  return (
    <div className="relative grid gap-2.5 overflow-hidden rounded-[var(--r-md)] border border-line bg-surface py-[18px] pr-6 pl-[150px] max-[780px]:p-4">
      <span
        aria-hidden="true"
        className="absolute top-[18px] bottom-[22px] left-[72px] w-0.5 border-l-2 border-line-strong pl-[11px] text-[11px] text-muted-foreground max-[780px]:hidden"
      >
        {baseBranch}
      </span>
      {lanes.map((lane) => {
        const risky = lane.risk !== null;
        const high = lane.risk === "high";
        return (
          <div key={lane.id} className="group/lane relative">
          <button
            type="button"
            onClick={() => navigate({ name: "diff", repositoryId, laneId: lane.id, path: null })}
            className={cn(
              "relative grid min-h-[58px] w-full cursor-pointer grid-cols-[minmax(0,1fr)_auto] content-center gap-x-4 rounded-sm border border-line bg-raised px-3.5 py-2.5 text-left max-[780px]:grid-cols-1",
              "before:absolute before:top-[calc(50%-.5px)] before:right-full before:w-[78px] before:border-t before:border-line-strong max-[780px]:before:hidden",
              "after:absolute after:top-[calc(50%-5px)] after:-left-[83px] after:size-2.5 after:rounded-full after:border-2 after:border-surface after:bg-line-strong after:shadow-[0_0_0_1px_var(--line-strong)] max-[780px]:after:hidden",
              risky &&
                !high &&
                "border-[color-mix(in_srgb,var(--accent)_45%,var(--line))] bg-brand-soft before:border-brand after:bg-brand after:shadow-[0_0_0_1px_var(--accent),0_0_0_5px_var(--accent-soft)]",
              high &&
                "border-[color-mix(in_srgb,var(--warn)_50%,var(--line))] bg-warn-soft before:border-warn after:bg-warn after:shadow-[0_0_0_1px_var(--warn),0_0_0_5px_var(--warn-soft)]"
            )}
          >
            <strong className="col-start-1">{lane.label}</strong>
            <small className="col-start-1 text-muted-foreground">{laneDetail(lane, pending)}</small>
            {risky && (
              <span className={cn("col-start-2 row-span-2 row-start-1 self-center text-right text-xs", high ? "text-warn" : "text-brand-ink", "max-[780px]:col-start-1 max-[780px]:row-auto max-[780px]:mt-1 max-[780px]:text-left")}>
                ↔ {lane.overlapsWith.join(", ")}
              </span>
            )}
          </button>
          <RemoveLaneButton
            repositoryId={repositoryId}
            lane={lane}
            className="absolute top-1 right-1 opacity-0 group-hover/lane:opacity-100 focus-visible:opacity-100"
          />
          </div>
        );
      })}
    </div>
  );
}
