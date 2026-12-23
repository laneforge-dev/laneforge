import { useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import { ArrowUpRight, CheckCheck, FileDiff, MessageSquareText, X } from "lucide-react";
import { IconAction } from "../../components/IconAction";
import { HeaderAction } from "../../components/HeaderAction";
import { t } from "@/i18n";
import { firstPresentFocusable, presenceProps } from "@/components/motion";
import { useFocusFallback } from "@/lib/focusRescue";
import { useLeavingItems } from "@/lib/motion";
import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { EmptyState } from "../../components/EmptyState";
import { ContinueButton } from "../../components/agents/ContinueButton";
import { PendingInputCard } from "../../components/agents/PendingInputCard";
import { StatusDot } from "../../components/StatusDot";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { chatTail, contextHint, contextUsage } from "../../domain/lanes/cockpitLanes";
import { Hint } from "../../components/Hint";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { LaneStatusMark } from "../../components/lanes/LaneStatusMark";
import type { WorkspaceConflict } from "../../domain/pendingInputs/workspaceConflicts";
import { hasUnreadResponse } from "../../domain/pendingInputs/unreadResponses";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { markAgentRead, openAgentEvents } from "../../state/actions";
import { useAgentEvents } from "../../state/useAgentEvents";
import { observedCardLabel } from "./observedCardLabel";
import { problemText } from "./problemText";
import { SessionChat } from "./SessionChat";
import { SessionComposer } from "./SessionComposer";
import { LaneStartBox } from "../../components/lanes/LaneStartBox";
import { useAttachments } from "../../components/attachments/useAttachments";
import { ConflictRequestCard } from "./ConflictRequestCard";
import { BaseConflictCard } from "./BaseConflictCard";
import { laneBaseConflict } from "../../domain/radar/baseConflicts";
import { LaneName } from "../../components/lanes/LaneName";
import { laneChanges } from "./homeLanes";

interface LanePanelProps {
  lane: LaneEntry;
  run: AgentSession | undefined;
  inputs: PendingInput[];
  conflicts: WorkspaceConflict[];
  onClose: () => void;
}

const tailLength = 12;
const eventWindow = 400;

function inputKey(input: PendingInput): string {
  return input.id;
}

function UnreadNotice({ run }: { run: AgentSession }) {
  const agentLabel = useAgentLabel();
  const [working, setWorking] = useState(false);
  const markRead = async () => {
    setWorking(true);
    try {
      await markAgentRead(run.id);
    } catch (error) {
      toast.error(problemText(error, "home.panel.markReadFailed"));
    } finally {
      setWorking(false);
    }
  };

  return (
    <div className="flex min-w-0 items-center gap-2 px-5 py-2 text-xs">
      <span className="flex min-w-0 flex-1 items-center gap-2">
        <StatusDot tone="observed" compact />
        {t("home.panel.unread", { agent: agentLabel(run.agentId) })}
      </span>
      <span className="flex flex-none items-center gap-0.5">
        <IconAction label={working ? t("home.panel.markingRead") : t("home.panel.markRead")} accessibleLabel={t("home.panel.markRead")} size="icon-sm" loading={working} onClick={() => void markRead()}>
          <CheckCheck aria-hidden="true" />
        </IconAction>
        <IconAction label={t("home.panel.openResponse")} size="icon-sm" onClick={() => navigate({ name: "session", id: run.id, ...(run.lastResponseSequence ? { event: run.lastResponseSequence } : {}) })}>
          <MessageSquareText aria-hidden="true" />
        </IconAction>
      </span>
    </div>
  );
}

export function LanePanel({ lane, run, inputs, conflicts, onClose }: LanePanelProps) {
  const startAttachments = useAttachments(lane.id);
  const shownInputs = useLeavingItems(inputs, inputKey);
  const requestsFallback = useFocusFallback<HTMLUListElement>((list) => firstPresentFocusable(list) ?? list.closest("aside")?.querySelector<HTMLElement>("form textarea"));
  const agentLabel = useAgentLabel();
  const events = useAgentEvents(run?.id);
  const root = lane.radarLane?.worktreePath ?? run?.cwd ?? null;
  const entries = useMemo(() => chatTail(events, tailLength, root, run), [events, root, run]);
  const context = useMemo(() => contextUsage(events), [events]);
  const changes = laneChanges(lane);
  const baseConflict = lane.status === "deleting" ? null : laneBaseConflict(lane.radarLane);
  const panel = useRef<HTMLElement>(null);
  const runId = run?.id;
  const unread = lane.runs.filter((candidate) => !candidate.archivedAt && hasUnreadResponse(candidate));
  const canMessage = run && !lane.isMain && run.kind === "Managed";
  const canContinue = run && !lane.isMain && run.kind === "Observed";
  const open = () => navigate(laneRoute(lane.repositoryId, lane.id));
  const openDiff = () => navigate(laneRoute(lane.repositoryId, lane.id, "diff"));

  useEffect(() => {
    if (runId) {
      void openAgentEvents(runId, eventWindow).catch(() => undefined);
    }
  }, [runId]);

  const focusComposerWhenManaged = (updated: AgentSession) => {
    if (updated.kind === "Managed") {
      requestAnimationFrame(() => panel.current?.querySelector("textarea")?.focus({ preventScroll: true }));
    }
  };

  const meta = [
    lane.repositoryName,
    run ? agentLabel(run.agentId) : null,
    changes.files > 0 ? t("home.row.files", { count: changes.files }) : null
  ].filter(Boolean).join(" · ");

  return (
    <aside ref={panel} aria-label={t("home.panel.label", { name: lane.name })} className="flex min-h-0 min-w-0 flex-col overflow-hidden rounded-lg border border-divider bg-surface">
      <header className="grid gap-1 px-4 pt-3.5 pb-3">
        <div className="flex min-w-0 items-center gap-2">
          <LaneStatusMark lane={lane} />
          <LaneName as="h3" name={lane.name} branch={lane.isMain ? null : lane.branch} className="text-[13px] font-semibold" side="bottom" />
          <span className="-mr-1.5 ml-auto flex flex-none items-center gap-0.5">
            {conflicts.length === 0 && <HeaderAction label={t("home.panel.openDiff")} icon={<FileDiff aria-hidden="true" />} size="icon-xs" onClick={openDiff} />}
            <HeaderAction label={t("home.panel.openLane")} icon={<ArrowUpRight aria-hidden="true" />} keys={["↵"]} size="icon-xs" onClick={open} />
            <HeaderAction label={t("common.close")} icon={<X aria-hidden="true" />} keys={["Esc"]} size="icon-xs" onClick={onClose} />
          </span>
        </div>
        <p className="truncate text-xs text-muted-foreground">
          {meta}
          {context && (
            <>
              {" · "}
              <Hint label={contextHint(context)}>
                <span data-context-usage="">{t("home.panel.context", { percent: context.percent })}</span>
              </Hint>
            </>
          )}
          {(changes.additions > 0 || changes.deletions > 0) && (
            <>
              {" "}
              <Hint label={t("home.panel.linesHint", { additions: changes.additions, deletions: changes.deletions })}>
                <span data-line-changes="">
                  <span className="text-good">+{changes.additions}</span> <span>−{changes.deletions}</span>
                </span>
              </Hint>
            </>
          )}
        </p>
      </header>
      <div className="flex min-h-0 flex-1 flex-col overflow-y-auto overscroll-contain">
        {shownInputs.length > 0 && (
          <ul ref={requestsFallback} aria-label={t("home.panel.requests")} className="m-0 grid flex-none list-none grid-cols-[minmax(0,1fr)] gap-2 px-3 pb-2">
            {shownInputs.map(({ item: input, leaving }) => (
              <li key={input.id} {...presenceProps("panel", leaving, "min-w-0")}>
                <PendingInputCard input={input} shortcuts compact />
              </li>
            ))}
          </ul>
        )}
        {(baseConflict || conflicts.length > 0) && (
          <div className="grid flex-none gap-2 px-3 pb-2">
            {baseConflict && <BaseConflictCard lane={lane} conflict={baseConflict} />}
            {conflicts.map((conflict) => <ConflictRequestCard key={conflict.key} conflict={conflict} laneId={lane.id} />)}
          </div>
        )}
        {unread.map((candidate) => <UnreadNotice key={candidate.id} run={candidate} />)}
        {run ? (
          <div className="flex-none">
            <SessionChat entries={entries} agentId={run.agentId} collapsed={false} scrollable={false} log empty={t(canMessage ? "cockpit.chat.empty" : "cockpit.chat.emptyReadOnly")} />
          </div>
        ) : (
          inputs.length === 0 && !baseConflict && conflicts.length === 0 ? (
            <EmptyState title={t(lane.isMain ? "home.panel.mainReadOnly" : "home.panel.noRun")} body={t("home.panel.noRunBody")} />
          ) : null
        )}
      </div>
      {!run && !lane.isMain && <LaneStartBox key={lane.id} lane={lane} attachments={startAttachments} className="mx-3 mb-3" />}
      {canMessage && run ? (
        <SessionComposer key={run.id} session={run} name={lane.name} pending={inputs.find((input) => input.sessionId === run.id)?.kind ?? null} />
      ) : (
        run && (
          <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 text-xs text-muted-foreground">
            <span>{lane.isMain ? t("home.panel.mainReadOnly") : observedCardLabel(run)}</span>
            {canContinue && <ContinueButton session={run} onContinued={focusComposerWhenManaged} />}
          </div>
        )
      )}
    </aside>
  );
}
