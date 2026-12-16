import { agentShortLabel } from "../agentCatalog/agentCatalogStore";
import { Trash2 } from "lucide-react";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { PendingInput } from "../../api/types/pendingInputs";
import { Hint } from "../../components/Hint";
import { navigate } from "../../router/useRoute";
import { sessionState } from "../agents/sessionState";
import { RailItemMenu } from "../../components/shell/RailItemMenu";
import { DeleteLaneDialog, type DeletableLane } from "./DeleteLaneDialog";
import type { RadarLaneModel } from "./workspaceRadar";

interface RadarLaneMapProps {
  repositoryId: string;
  baseBranch: string;
  lanes: RadarLaneModel[];
  pending: Map<string, PendingInput>;
}

export function laneDetail(lane: RadarLaneModel, pending: Map<string, PendingInput>): string {
  const files = lane.fileCount === 0 ? "No changes yet" : `${lane.fileCount} ${lane.fileCount === 1 ? "file" : "files"}`;
  if (lane.isMain) {
    return `Your checkout · ${files}`;
  }

  if (!lane.agent) {
    return files;
  }

  return `${agentShortLabel(lane.agent.agentId)} · ${files} · ${sessionState(lane.agent, pending.get(lane.agent.id)).label.toLowerCase()}`;
}

export function RadarLaneMap({ repositoryId, baseBranch, lanes, pending }: RadarLaneMapProps) {
  const [removing, setRemoving] = useState<DeletableLane | null>(null);
  const remove = (lane: RadarLaneModel) => setRemoving({ repositoryId, id: lane.id, label: lane.label });

  return (
    <div data-radar-map="" className="relative grid gap-2.5 overflow-hidden rounded-[var(--r-md)] border border-line bg-surface py-[18px] pr-6 pl-[150px] @max-xl/radar:p-4">
      <span
        aria-hidden="true"
        className="absolute top-[18px] bottom-[22px] left-[72px] w-0.5 border-l-2 border-line-strong pl-[11px] text-[11px] text-muted-foreground @max-xl/radar:hidden"
      >
        {baseBranch}
      </span>
      {lanes.map((lane) => {
        const risky = lane.risk !== null;
        const high = lane.risk === "high";
        return (
          <RailItemMenu
            key={lane.id}
            label={lane.label}
            className="group/lane"
            items={lane.isMain ? [] : [{ label: "Delete lane…", destructive: true, onSelect: () => remove(lane) }]}
          >
          <button
            type="button"
            onClick={() => navigate({ name: "lane", view: "chat", repositoryId, laneId: lane.id, path: null })}
            className={cn(
              "relative grid h-[58px] w-full cursor-pointer grid-cols-[minmax(0,1fr)_fit-content(40%)] content-center gap-x-4 rounded-sm border border-line bg-raised py-2.5 pr-12 pl-3.5 text-left @max-xl/radar:h-[74px] @max-xl/radar:grid-cols-[minmax(0,1fr)]",
              "before:absolute before:top-[calc(50%-.5px)] before:right-full before:w-[78px] before:border-t before:border-line-strong @max-xl/radar:before:hidden",
              "after:absolute after:top-[calc(50%-5px)] after:-left-[83px] after:size-2.5 after:rounded-full after:border-2 after:border-surface after:bg-line-strong after:shadow-[0_0_0_1px_var(--line-strong)] @max-xl/radar:after:hidden",
              risky &&
                !high &&
                "border-[color-mix(in_srgb,var(--accent)_45%,var(--line))] bg-brand-soft before:border-brand after:bg-brand after:shadow-[0_0_0_1px_var(--accent),0_0_0_5px_var(--accent-soft)]",
              high &&
                "border-[color-mix(in_srgb,var(--warn)_50%,var(--line))] bg-warn-soft before:border-warn after:bg-warn after:shadow-[0_0_0_1px_var(--warn),0_0_0_5px_var(--warn-soft)]"
            )}
          >
            <strong className="col-start-1 min-w-0 truncate">{lane.label}</strong>
            <small className="col-start-1 min-w-0 truncate text-muted-foreground">{laneDetail(lane, pending)}</small>
            {risky && lane.overlapsWith.length > 0 && (
              <Hint label={`Overlaps with ${lane.overlapsWith.join(", ")}`}>
                <span
                  data-lane-overlaps=""
                  className={cn(
                    "col-start-2 row-span-2 row-start-1 flex min-w-0 max-w-full items-baseline gap-1 self-center justify-self-end text-xs whitespace-nowrap",
                    high ? "text-warn" : "text-brand-ink",
                    "@max-xl/radar:col-start-1 @max-xl/radar:row-auto @max-xl/radar:max-w-full @max-xl/radar:justify-self-start"
                  )}
                >
                  <span className="sr-only">{`Overlaps with ${lane.overlapsWith.join(", ")}`}</span>
                  <span className="min-w-0 truncate" aria-hidden="true">↔ {lane.overlapsWith[0]}</span>
                  {lane.overlapsWith.length > 1 && (
                    <span className="flex-none" aria-hidden="true">
                      +{lane.overlapsWith.length - 1}
                    </span>
                  )}
                </span>
              </Hint>
            )}
          </button>
          {!lane.isMain && (
            <Button
              variant="ghost"
              size="sm"
              aria-label={`Delete ${lane.label}`}
              data-remove-lane=""
              className="absolute inset-y-0 right-2 z-10 my-auto h-[30px] opacity-0 group-hover/lane:opacity-100 focus-visible:opacity-100"
              onClick={() => remove(lane)}
            >
              <Trash2 className="size-4" aria-hidden="true" />
            </Button>
          )}
          </RailItemMenu>
        );
      })}
      <DeleteLaneDialog lane={removing} onClose={() => setRemoving(null)} />
    </div>
  );
}
