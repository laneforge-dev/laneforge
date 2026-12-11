import { FileText, TriangleAlert } from "lucide-react";
import { cn } from "@/lib/utils";
import type { AgentMediaReference } from "../../../api/types/media";
import { MediaFileChip } from "../media/MediaFileChip";
import { useMediaViewer } from "../media/useMediaViewer";
import { navigate } from "../../../router/useRoute";
import { relativeToLane, type LaneContext } from "./laneFiles";

const chipClass =
  "inline-flex min-h-7 max-w-full items-center gap-1.5 rounded-[6px] border border-line bg-surface px-2 text-xs";
const pathClass = "truncate font-mono [direction:rtl] text-left";

interface FileChipsProps {
  paths: string[];
  context: LaneContext | null;
  media?: AgentMediaReference[];
}

const noMedia: AgentMediaReference[] = [];

export function FileChips({ paths, context, media = noMedia }: FileChipsProps) {
  const viewer = useMediaViewer();
  return (
    <ul className="m-0 flex w-[min(82%,1000px)] list-none flex-wrap gap-2 p-0 max-[780px]:w-[92%]" aria-label="Changed files">
      {paths.map((path) => {
        const relative = relativeToLane(context, path);
        const otherLanes = relative ? context?.overlapping.get(relative) : undefined;
        const label = relative ?? path;
        const written = relative ? undefined : media.find((entry) => entry.path === path);
        return (
          <li key={path} className="max-w-full min-w-0">
            {relative && context ? (
              <button
                type="button"
                className={cn(chipClass, "cursor-pointer hover:bg-raised", otherLanes && "border-warn")}
                onClick={() =>
                  navigate({ name: "lane", view: "diff", repositoryId: context.repositoryId, laneId: context.lane.id, path: relative })
                }
              >
                {otherLanes ? <TriangleAlert className="size-3 flex-none text-warn" /> : <FileText className="size-3 flex-none text-muted-foreground" />}
                <span className={pathClass}>{label}</span>
                {otherLanes && <span className="text-xs text-warn">also in {otherLanes.join(", ")}</span>}
              </button>
            ) : written && viewer ? (
              <MediaFileChip sessionId={viewer.sessionId} media={written} label={path} />
            ) : (
              <span className={chipClass}>
                <FileText className="size-3 flex-none text-muted-foreground" />
                <span className={pathClass}>{label}</span>
              </span>
            )}
          </li>
        );
      })}
    </ul>
  );
}
