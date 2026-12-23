import { t } from "@/i18n";
import { Badge } from "@/components/ui/badge";
import { FileDiff, FolderGit2 } from "lucide-react";
import { IconAction } from "@/components/IconAction";
import { InlineCode } from "@/components/Code";
import { QuietCard } from "@/components/QuietCard";
import { StatusIcon } from "@/components/StatusIcon";
import { navigate } from "../../router/useRoute";
import type { WorkspaceConflict } from "../../domain/pendingInputs/workspaceConflicts";

interface ConflictRequestCardProps {
  conflict: WorkspaceConflict;
  laneId: string;
}

const shownPaths = 6;

export function ConflictRequestCard({ conflict, laneId }: ConflictRequestCardProps) {
  const [first, second] = conflict.lanes;
  const own = conflict.lanes.some((lane) => lane.id === laneId) ? laneId : first.id;
  return (
    <QuietCard data-overlap-card="" compact>
      <div className="flex items-center justify-between gap-5">
        <Badge variant="secondary" className="gap-1.5">
          {conflict.highRisk && <StatusIcon tone="warning" />}
          {conflict.highRisk ? t("pending.conflict.highRisk") : t("pending.conflict.badge")}
        </Badge>
        <small className="text-muted-foreground">{conflict.repositoryName}</small>
      </div>
      <h3 className="[overflow-wrap:anywhere]">{t("pending.conflict.title", { first: first.name, second: second.name, count: conflict.paths.length })}</h3>
      <ul aria-label={t("pending.conflict.files")} className="m-0 flex list-none flex-wrap gap-2 p-0">
        {conflict.paths.slice(0, shownPaths).map((path) => (
          <li key={path}>
            <InlineCode className="inline-block">{path}</InlineCode>
          </li>
        ))}
      </ul>
      <div className="mt-1 flex flex-wrap justify-end gap-1">
        <IconAction label={t("pending.conflict.openRadar")} size="icon-sm" onClick={() => navigate({ name: "repositories", repositoryId: conflict.repositoryId, tab: "overlap" })}>
          <FolderGit2 aria-hidden="true" />
        </IconAction>
        <IconAction label={t("pending.conflict.openDiff")} size="icon-sm" onClick={() => navigate({ name: "lane", view: "diff", repositoryId: conflict.repositoryId, laneId: own, path: conflict.paths[0] ?? null })}>
          <FileDiff aria-hidden="true" />
        </IconAction>
      </div>
    </QuietCard>
  );
}
