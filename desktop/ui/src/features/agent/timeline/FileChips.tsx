import { FileText, GitCompareArrows } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Chip } from "@/components/Chip";
import { Hint } from "@/components/Hint";
import { t } from "@/i18n";
import type { AgentMediaReference } from "../../../api/types/media";
import { MediaFileChip } from "../media/MediaFileChip";
import { useMediaViewer } from "../media/useMediaViewer";
import { navigate } from "../../../router/useRoute";
import { relativeToLane, type LaneContext } from "../../../domain/timeline/laneFiles";
import { ChangeCounts } from "./tools/ChangeCounts";

const pathClass = "truncate font-mono text-[11.5px] [direction:rtl] text-left";

interface FileChipsProps {
  paths: string[];
  context: LaneContext | null;
  media?: AgentMediaReference[];
}

const noMedia: AgentMediaReference[] = [];

function counts(context: LaneContext | null, relative: string | null) {
  const file = relative ? context?.lane.changedFiles.find((candidate) => candidate.path === relative) : undefined;
  return file && (file.additions !== undefined || file.deletions !== undefined) ? <ChangeCounts added={file.additions ?? 0} removed={file.deletions ?? 0} /> : null;
}

export function FileChips({ paths, context, media = noMedia }: FileChipsProps) {
  const viewer = useMediaViewer();
  return (
    <ul className="m-0 flex w-full list-none flex-wrap gap-1.5 p-0" aria-label={t("agent.timeline.changedFiles")}>
      {paths.map((path) => {
        const relative = relativeToLane(context, path);
        const otherLanes = relative ? context?.overlapping.get(relative) : undefined;
        const label = relative ?? path;
        const written = relative ? undefined : media.find((entry) => entry.path === path);
        const icon = otherLanes ? (
          <GitCompareArrows className="size-3 flex-none text-muted-foreground" aria-hidden="true" />
        ) : (
          <FileText className="size-3 flex-none text-muted-foreground" aria-hidden="true" />
        );
        return (
          <li key={path} className="max-w-full min-w-0">
            {relative && context ? (
              <Hint label={otherLanes ? t("agent.timeline.alsoIn", { lanes: otherLanes.join(", ") }) : t("agent.timeline.edit.openInDiff", { path: relative })}>
                <Button
                  variant="ghost"
                  size="xs"
                  className="h-6 max-w-full min-w-0 justify-start gap-1.5 rounded-md bg-raised px-2 text-xs font-normal text-text hover:bg-soft hover:shadow-none"
                  onClick={() => navigate({ name: "lane", view: "diff", repositoryId: context.repositoryId, laneId: context.lane.id, path: relative })}
                >
                  {icon}
                  <span className={pathClass}>{label}</span>
                  {counts(context, relative)}
                  {otherLanes && <span className="sr-only">{t("agent.timeline.alsoIn", { lanes: otherLanes.join(", ") })}</span>}
                </Button>
              </Hint>
            ) : written && viewer ? (
              <MediaFileChip sessionId={viewer.sessionId} media={written} label={path} />
            ) : (
              <Chip icon={icon}>
                <span className={pathClass}>{label}</span>
              </Chip>
            )}
          </li>
        );
      })}
    </ul>
  );
}
