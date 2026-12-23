import { useEffect, useRef } from "react";
import { toast } from "sonner";
import type { LaneGitRequest } from "../../../domain/laneGit/laneGitRequest";
import type { LaneEntry } from "../../../domain/lanes/laneModel";
import { useLaneGitPanel } from "./LaneGitPanel";

export function LaneGitActionHost({ entry, request }: { entry: LaneEntry; request: LaneGitRequest }) {
  const panel = useLaneGitPanel({ lane: entry, radarLaneId: entry.id, revision: String(request.id), menuCommands: false });
  const handled = useRef<number | null>(null);
  const { ready, run } = panel;

  useEffect(() => {
    if (!ready || handled.current === request.id) {
      return;
    }

    handled.current = request.id;
    const reason = run(request.command);
    if (reason) {
      toast.message(reason);
    }
  }, [ready, run, request.id, request.command]);

  return <>{panel.dialogs}</>;
}
