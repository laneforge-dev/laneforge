import { memo } from "react";
import { currentRun } from "../../domain/lanes/laneModel";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { LanePanel } from "./LanePanel";
import { useHomeLane } from "./useHomeLane";

const noPending: ReadonlySet<string> = new Set();

interface HomeLanePanelProps {
  rowKey: string;
  onClose: () => void;
}

export const HomeLanePanel = memo(function HomeLanePanel({ rowKey, onClose }: HomeLanePanelProps) {
  const { lane, run, inputs, conflicts } = useHomeLane(rowKey);
  const shown = useRetainedValue(lane ?? null);
  return shown && <LanePanel lane={shown} run={lane ? run : currentRun(shown, noPending)} inputs={inputs} conflicts={conflicts} onClose={onClose} />;
});
