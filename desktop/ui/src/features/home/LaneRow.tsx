import { ChevronRight, GitMerge } from "lucide-react";
import { memo, type KeyboardEvent } from "react";
import { Badge } from "@/components/ui/badge";
import { AnimatedValue } from "@/components/motion";
import { Button } from "@/components/ui/button";
import { Kbd } from "@/components/ui/kbd";
import { t, type MessageKey } from "@/i18n";
import { cn } from "@/lib/utils";
import type { PendingInputKind } from "../../api/types/pendingInputs";
import { Hint } from "../../components/Hint";
import { StatusDot } from "../../components/StatusDot";
import { LaneStatusMark } from "../../components/lanes/LaneStatusMark";
import { useAgentName } from "../../domain/agentCatalog/agentCatalogStore";
import type { LaneEntry, LaneStatus } from "../../domain/lanes/laneModel";
import { laneConflictLabel, operationConflict, operationProgressText } from "../../domain/radar/baseConflicts";
import { lastActivityHint, shortAge, waitingHint } from "../../lib/format";
import { plainPreview } from "../../lib/plainText";
import { LaneName } from "../../components/lanes/LaneName";
import { laneRoute } from "../../router/route";
import { sharedElementProps } from "../../router/routeTransition";
import { laneChanges, lastActivity, overlapPartners } from "./homeLanes";
import { LaneAttentionButton } from "./LaneAttention";
import type { AttentionItem } from "../../domain/pendingInputs/attentionItems";
import { useHomeLane } from "./useHomeLane";

interface LaneRowProps {
  rowKey: string;
  shortcut: string | null;
  selected: boolean;
  now: number;
  onSelect: (key: string) => void;
  onHighlight: (key: string) => void;
  onOpen: (lane: LaneEntry) => void;
  onAttention: (item: AttentionItem) => void;
}

const statusKeys: Record<LaneStatus, MessageKey> = {
  deleting: "home.status.deleting",
  waiting: "home.status.waiting",
  running: "home.status.running",
  unread: "home.status.unread",
  failed: "home.status.failed",
  idle: "home.status.idle"
};

const waitingKeys: Record<PendingInputKind, MessageKey> = {
  Approval: "home.waiting.Approval",
  Question: "home.waiting.Question",
  Elicitation: "home.waiting.Elicitation",
  Plan: "home.waiting.Plan"
};

interface LaneActivityProps {
  status: LaneStatus;
  conflict: string | null;
  conflictDetail: string | null;
  waitingKind: PendingInputKind | undefined;
  waitingSince: string | undefined;
  now: number;
}

function LaneActivity({ status, conflict, conflictDetail, waitingKind, waitingSince, now }: LaneActivityProps) {
  if (status === "waiting") {
    const badge = (
      <Badge variant="secondary" className="max-w-full gap-1.5" data-waiting-badge="">
        <StatusDot tone="waiting" compact />
        <span className="truncate">{t(waitingKind ? waitingKeys[waitingKind] : statusKeys.waiting)}</span>
      </Badge>
    );
    return waitingSince ? <Hint label={waitingHint(waitingSince, now)}>{badge}</Hint> : badge;
  }

  if (conflict && status !== "running" && status !== "deleting") {
    return (
      <Hint label={conflictDetail ?? conflict}>
        <span data-row-conflict="" className="truncate text-xs text-muted-foreground">
          {conflict}
        </span>
      </Hint>
    );
  }

  return <span className={cn("truncate text-xs", status === "failed" ? "text-text" : "text-muted-foreground")}>{t(statusKeys[status])}</span>;
}

function conflictShortLabel(lane: LaneEntry): string | null {
  if (!laneConflictLabel(lane.radarLane)) {
    return null;
  }

  const merge = operationConflict(lane.radarLane?.operation, lane.radarLane?.conflictCount ?? 0);
  if (merge) {
    return merge.files > 0 ? t("home.row.mergeConflict") : operationProgressText(merge);
  }
  return t("home.row.baseConflict", { base: lane.radarLane?.baseBranch ?? "" });
}

export const LaneRow = memo(function LaneRow({ rowKey, shortcut, selected, now, onSelect, onHighlight, onOpen, onAttention }: LaneRowProps) {
  const { lane, run, inputs, attention, conflicts } = useHomeLane(rowKey);
  const agentName = useAgentName(run?.agentId);
  if (!lane) {
    return null;
  }

  const waitingKind = inputs[0]?.kind;
  const waitingSince = inputs[0]?.createdAt;
  const changes = laneChanges(lane);
  const overlaps = overlapPartners(conflicts, lane.id);
  const activityAt = lastActivity(lane);
  const conflictDetail = laneConflictLabel(lane.radarLane);
  const conflict = conflictShortLabel(lane);
  const onKeyDown = (event: KeyboardEvent<HTMLButtonElement>) => {
    if (event.key === "Enter" && !event.metaKey && !event.ctrlKey && !event.altKey) {
      event.preventDefault();
      onOpen(lane);
    }
  };

  return (
    <li
      data-lane-row={rowKey}
      data-flip-key={rowKey}
      className={cn(
        "group/row relative mx-2 flex items-center rounded-md transition-[background-color] hover:bg-surface focus-ring-row",
        selected && "bg-raised hover:bg-raised"
      )}
    >
      <Button
        variant="ghost"
        data-row-main=""
        aria-current={selected ? "true" : undefined}
        onClick={() => onSelect(rowKey)}
        onFocus={() => onHighlight(rowKey)}
        onDoubleClick={() => onOpen(lane)}
        onKeyDown={onKeyDown}
        className="static grid h-10 min-h-10 min-w-0 flex-1 cursor-pointer justify-stretch rounded-md border-0 after:absolute after:inset-0 after:rounded-md after:content-[''] [&>*]:relative [&>*]:z-[1] font-normal text-text hover:text-text hover:shadow-none active:scale-100 grid-cols-[12px_minmax(4rem,1fr)_minmax(0,110px)_36px] items-center gap-3 pl-10 text-left text-[13px] outline-none focus-visible:bg-raised focus-visible:outline-none! @[640px]:grid-cols-[12px_minmax(6rem,1fr)_120px_52px_72px_36px] @[960px]:grid-cols-[12px_minmax(6rem,1fr)_150px_64px_96px_44px]"
      >
        <LaneStatusMark lane={lane} />
        <span data-lane-cell="" className="grid min-w-0 grid-cols-[minmax(0,1fr)_14px] items-center gap-3 @[960px]:grid-cols-[minmax(0,3fr)_minmax(0,2fr)_14px]">
          <LaneName name={lane.name} branch={lane.isMain ? null : lane.branch} className="text-[13px] font-medium" {...sharedElementProps(laneRoute(lane.repositoryId, lane.id))} />
          <span data-run-title="" className="hidden min-w-0 truncate text-muted-foreground @[960px]:block">{run?.title ? plainPreview(run.title) : ""}</span>
          {overlaps.length > 0 && (
            <Hint label={t("home.row.overlaps", { lanes: overlaps.join(", ") })}>
              <GitMerge role="img" aria-label={t("home.row.overlaps", { lanes: overlaps.join(", ") })} className="size-3.5 flex-none text-text" strokeWidth={2} />
            </Hint>
          )}
        </span>
        <span className="flex min-w-0 items-center">
          <AnimatedValue value={lane.status === "waiting" ? (waitingKind ?? lane.status) : `${lane.status}:${conflict ?? ""}`} motion="fade" className="flex min-w-0">
            <LaneActivity status={lane.status} conflict={conflict} conflictDetail={conflictDetail} waitingKind={waitingKind} waitingSince={waitingSince} now={now} />
          </AnimatedValue>
        </span>
        <span className="hidden text-right text-xs text-muted-foreground tabular-nums @[640px]:block">
          {changes.files > 0 && (
            <Hint
              label={
                changes.additions > 0 || changes.deletions > 0
                  ? t("home.row.filesHint", { count: changes.files, additions: changes.additions, deletions: changes.deletions })
                  : t("repositories.tree.changedHint", { count: changes.files })
              }
            >
              <span data-row-files="">{t("home.row.files", { count: changes.files })}</span>
            </Hint>
          )}
        </span>
        <span className="hidden truncate text-xs text-muted-foreground @[640px]:block">{agentName}</span>
        <span className="text-right text-xs text-muted-foreground tabular-nums">
          {activityAt && (
            <Hint label={lastActivityHint(activityAt, now)}>
              <span data-row-age="">{shortAge(activityAt, now)}</span>
            </Hint>
          )}
        </span>
      </Button>
      <span className="pointer-events-none relative flex flex-none items-center justify-end gap-1 pr-4 [&>*>*]:pointer-events-auto">
        <span data-attention-slot="" className="flex flex-none justify-start @[480px]:w-14">
          <LaneAttentionButton items={attention} now={now} onSelect={onAttention} />
        </span>
        <span data-shortcut-slot="" className="hidden w-10 flex-none justify-end @[960px]:flex">
          {shortcut && (
            <Hint label={t("home.row.shortcutHint", { shortcut })}>
              <span aria-hidden="true" className={cn("inline-flex opacity-0 group-hover/row:opacity-100 group-has-[[data-row-main]:focus-visible:not([data-quiet-focus])]/row:opacity-100", selected && "opacity-100")}>
                <Kbd>{shortcut}</Kbd>
              </span>
            </Hint>
          )}
        </span>
        <Hint label={t("home.row.open", { name: lane.name })}>
          <Button size="icon-xs" variant="ghost" aria-label={t("home.row.open", { name: lane.name })} className="pointer-events-auto" onClick={() => onOpen(lane)}>
            <ChevronRight />
          </Button>
        </Hint>
      </span>
    </li>
  );
});
