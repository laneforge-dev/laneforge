import { GitMerge } from "lucide-react";
import { laneTone, type LaneEntry } from "../../domain/lanes/laneModel";
import { laneConflictMark } from "../../domain/lanes/laneNeedsYou";
import { StatusDot } from "../StatusDot";
import { StatusIcon } from "../StatusIcon";

export function LaneStatusMark({ lane }: { lane: Pick<LaneEntry, "status" | "radarLane"> }) {
  return (
    <span data-lane-status-mark="" className="grid size-3 flex-none place-items-center">
      {laneConflictMark(lane) ? (
        <StatusIcon tone="error" icon={GitMerge} data-lane-conflict="" className="size-3" />
      ) : (
        <StatusDot tone={laneTone(lane.status)} compact />
      )}
    </span>
  );
}
