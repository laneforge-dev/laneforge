import { TriangleAlert } from "lucide-react";
import { cn } from "@/lib/utils";
import type { LanePullRequest } from "../../../api/types/laneGit";
import { Hint } from "../../../components/Hint";
import { StatusIcon } from "../../../components/StatusIcon";
import { baseConflictText, type LaneBaseConflict } from "../../../domain/radar/baseConflicts";
import { ChecksIcon } from "./ChecksIcon";
import { PullRequestBadge } from "./PullRequestBadge";

export function LaneAlerts({ pullRequest, baseConflict }: { pullRequest: LanePullRequest | null; baseConflict: LaneBaseConflict | null }) {
  return (
    <>
      {baseConflict && (
        <Hint label={baseConflictText(baseConflict)}>
          <span role="img" tabIndex={0} aria-label={baseConflictText(baseConflict)} data-git-base-conflict="" className="inline-flex flex-none items-center gap-1 rounded-sm text-xs whitespace-nowrap text-text focus-ring">
            <StatusIcon tone="warning" icon={TriangleAlert} />
            <span className={pullRequest ? "hidden @min-[1200px]/topbar:inline" : "hidden @min-[1050px]/topbar:inline"}>{baseConflictText(baseConflict)}</span>
            <span className={cn("tabular-nums", pullRequest ? "@min-[1200px]/topbar:hidden" : "@min-[1050px]/topbar:hidden")}>{baseConflict.files.length}</span>
          </span>
        </Hint>
      )}
      {pullRequest && (
        <span className="inline-flex flex-none items-center gap-1.5">
          <PullRequestBadge pullRequest={pullRequest} crowded={baseConflict !== null} />
          {pullRequest.state === "Open" && (
            <span className="inline-flex @max-[760px]/topbar:hidden">
              <ChecksIcon checks={pullRequest.checks} />
            </span>
          )}
        </span>
      )}
    </>
  );
}
