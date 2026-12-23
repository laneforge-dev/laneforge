import { useState, type ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { Segmented } from "../../components/Segmented";
import { CrossFade } from "@/components/motion";
import { GitBranch, GitMerge } from "lucide-react";
import { Hint } from "../../components/Hint";
import { StatusDot } from "../../components/StatusDot";
import { StatusIcon } from "../../components/StatusIcon";
import { laneConflictLabel } from "../../domain/radar/baseConflicts";
import { LaneStatusHint } from "../../components/lanes/LaneStatusHint";
import { Topbar } from "../../components/shell/Topbar";
import type { Repository } from "../../api/types/repositories";
import { laneRoute, type LaneTab, type RepositoriesRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { useLanePanes } from "./lanePanes";
import { laneTone, type LaneEntry } from "../../domain/lanes/laneModel";
import { LaneStartBox } from "../../components/lanes/LaneStartBox";
import { AttachmentDropZone } from "../../components/attachments/AttachmentDropZone";
import { useAttachments } from "../../components/attachments/useAttachments";
import { useLaneGitPanel, type LaneGitPanel } from "./git/LaneGitPanel";
import { canStartIn, openNewLane } from "../../domain/lanes/newLane";
import { ariaKeyShortcuts } from "@/lib/keys";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { useLaneCommands } from "./useLaneCommands";
import { TruncatedText } from "@/components/TruncatedText";
import { LaneActionsMenu } from "./LaneActionsMenu";
import { useStore } from "../../state/createStore";
import { agentsLoadedStore } from "../../state/stores";
import { LaneTitle } from "./LaneTitle";
import { tasksStore } from "../../domain/tasks/taskStore";
import { taskKey } from "../../domain/tasks/taskLabels";
import { LaneLifecycleNote } from "./LaneLifecycleNote";
import { laneLifecycle } from "../../domain/lanes/laneLifecycle";

type LaneViewRoute = Extract<RepositoriesRoute, { name: "lane" | "revision" }>;

interface LaneViewProps {
  route: LaneViewRoute;
  repository: Repository | undefined;
  lane: LaneEntry | undefined;
  loading: boolean;
}

function LaneSubtitle({ lane, repository, showChanges }: { lane: LaneEntry; repository: Repository; showChanges: boolean }) {
  const changed = showChanges ? t("repositories.lane.changedFiles", { count: lane.radarLane?.changedFiles.length ?? 0 }) : null;
  const base = lane.radarLane?.baseBranch ?? repository.baseBranch;
  const branch = lane.isMain ? repository.baseBranch : lane.branch;
  const from = !lane.isMain && base !== repository.baseBranch ? t("repositories.lane.from", { branch: base }) : null;
  const text = [lane.isMain ? t("repositories.lane.mainCheckout", { branch: repository.baseBranch }) : (branch ?? t("repositories.lane.noBranch")), from, changed]
    .filter(Boolean)
    .join(" · ");
  return (
    <TruncatedText text={text} className="block text-xs">
      {lane.isMain ? (
        t("repositories.lane.mainCheckout", { branch: repository.baseBranch })
      ) : branch ? (
        <span className="font-mono" data-testid="lane-branch">
          {branch}
        </span>
      ) : (
        t("repositories.lane.noBranch")
      )}
      {from && ` · ${from}`}
      {changed && ` · ${changed}`}
    </TruncatedText>
  );
}

function LinkedTasks({ lane }: { lane: LaneEntry }) {
  const tasks = useStore(tasksStore).byId;
  const ids = [lane.id, lane.radarLane?.id].filter(Boolean);
  const linked = Object.values(tasks)
    .filter((task) => task.repositoryId === lane.repositoryId && !task.deletedAt && task.laneIds.some((id) => ids.includes(id)))
    .sort((left, right) => left.number - right.number);
  if (linked.length === 0) {
    return null;
  }

  return (
    <span className="flex flex-none items-center gap-1 @max-[720px]/topbar:hidden" aria-label={t("repositories.lane.linkedTasks")}>
      {linked.map((task) => (
        <Hint key={task.id} label={task.title}>
          <Button
            size="xs"
            variant="ghost"
            className="h-5 min-h-5 rounded-md bg-raised px-1.5 font-mono text-[11px] text-muted-foreground hover:text-text"
            onClick={() => navigate({ name: "task", taskId: task.id })}
          >
            {taskKey(task)}
          </Button>
        </Hint>
      ))}
    </span>
  );
}

function CenteredPane({ children }: { children: ReactNode }) {
  return <div className="flex min-h-0 flex-1 flex-col overflow-y-auto">{children}</div>;
}

function StartInLane({ lane }: { lane: LaneEntry }) {
  if (!canStartIn(lane)) {
    return (
      <CenteredPane>
        <EmptyState
          title={t("repositories.lane.noAgent")}
          body={
            <>
              {t("repositories.lane.onlyCreated")}{" "}
              <Button variant="link" size="xs" className="min-h-0 px-0" onClick={() => openNewLane(lane.repositoryId)}>
                {t("repositories.lane.createLane")}
              </Button>{" "}
              {t("repositories.lane.toStart")}
            </>
          }
        />
      </CenteredPane>
    );
  }

  return <StartableLane lane={lane} />;
}

function StartableLane({ lane }: { lane: LaneEntry }) {
  const attachments = useAttachments(lane.id);

  return (
    <AttachmentDropZone onFiles={attachments.add} className="flex min-h-0 flex-1 flex-col">
      <div className="flex min-h-0 flex-1 flex-col overflow-y-auto">
        <div className="m-auto grid w-full max-w-[640px] gap-2 px-6 py-8 text-center">
          <h2 className="text-sm">{t("repositories.lane.noAgent")}</h2>
          <p className="text-balance text-muted-foreground">{t("repositories.lane.worktreeHint")}</p>
        </div>
      </div>
      <LaneStartBox lane={lane} attachments={attachments} />
    </AttachmentDropZone>
  );
}

interface LaneChatProps {
  lane: LaneEntry;
  baseBranch: string;
  focusRunId: string | null;
  focusSequence: number | null;
  toolbarSlot: HTMLElement | null;
  onSessionTitle: (title: string | null) => void;
}

function LaneChat({ lane, baseBranch, focusRunId, focusSequence, toolbarSlot, onSessionTitle }: LaneChatProps) {
  const { Agent } = useLanePanes();
  const agentsLoaded = useStore(agentsLoadedStore);
  const latest = lane.runs.at(-1);
  const lifecycle = laneLifecycle(lane);
  const note = lifecycle === "active" ? null : <LaneLifecycleNote lane={lane} lifecycle={lifecycle} baseBranch={baseBranch} />;
  if (!latest && note) {
    return (
      <div className="flex min-h-0 flex-1 flex-col">
        <CenteredPane>
          <EmptyState title={t("repositories.lane.noAgent")} body={t(lifecycle === "merged" ? "repositories.lane.lifecycle.mergedEmpty" : "repositories.lane.lifecycle.archivedEmpty")} />
        </CenteredPane>
        {note}
      </div>
    );
  }

  if (!latest) {
    return agentsLoaded ? (
      <StartInLane lane={lane} />
    ) : (
      <div className="relative min-h-0 flex-1">
        <LoadingOverlay label={t("repositories.lane.loading")} />
      </div>
    );
  }

  return (
    <Agent
      key={latest.id}
      id={latest.id}
      focusSequence={focusSequence}
      focusRunId={focusRunId}
      earlierRuns={lane.runs.slice(0, -1)}
      readOnly={lane.isMain || note !== null}
      readOnlyNote={note}
      embedded
      toolbarSlot={toolbarSlot}
      onSessionTitle={onSessionTitle}
    />
  );
}

function LaneDiff({ route, lane, onDiscard }: { route: LaneViewRoute; lane: LaneEntry; onDiscard?: (path: string) => void }) {
  const { Diff, RevisionDiff } = useLanePanes();
  const radarLaneId = lane.radarLane?.id;
  if (!radarLaneId) {
    return (
      <EmptyState
        title={lane.isMain ? t("repositories.lane.noUncommitted") : t("repositories.lane.noDiff")}
        body={lane.isMain ? t("repositories.lane.noUncommittedBody") : t("repositories.lane.noDiffBody")}
      />
    );
  }

  return route.name === "revision" ? (
    <RevisionDiff repositoryId={route.repositoryId} laneId={radarLaneId} kind={route.kind} sha={route.sha} path={route.path} />
  ) : (
    <Diff repositoryId={route.repositoryId} laneId={radarLaneId} path={route.path} onDiscard={onDiscard} />
  );
}

function gitLaneId(lane: LaneEntry): string | null {
  return lane.radarLane && !lane.isMain && lane.branch && lane.radarLane.worktreePath ? lane.radarLane.id : null;
}

function gitRevision(lane: LaneEntry): string {
  const radar = lane.radarLane;
  if (!radar) {
    return "";
  }

  return [
    radar.headCommit,
    radar.aheadBy,
    radar.behindBy,
    radar.hasUncommittedChanges,
    radar.changedFiles.map((file) => `${file.path}:${file.uncommitted}`).join(","),
    lane.status,
    lane.runs.map((run) => `${run.id}:${run.status}`).join(",")
  ].join("|");
}

function GitLaneView(props: LaneViewProps & { lane: LaneEntry; repository: Repository; radarLaneId: string | null }) {
  const hasGit = props.radarLaneId !== null;
  const git = useLaneGitPanel({ lane: props.lane, radarLaneId: props.radarLaneId ?? "", revision: gitRevision(props.lane), menuCommands: hasGit });
  return <LaneLayout route={props.route} repository={props.repository} lane={props.lane} git={hasGit ? git : null} />;
}

export function LaneView({ route, repository, lane, loading }: LaneViewProps) {
  if (!repository) {
    return <EmptyState title={t("radar.notFound.title")} body={t("radar.notFound.body")} />;
  }

  if (!lane) {
    return loading ? (
      <div className="relative h-full">
        <LoadingOverlay label={t("repositories.lane.loading")} />
      </div>
    ) : (
      <EmptyState title={t("repositories.lane.notFound")} body={t("repositories.lane.notFoundBody")} />
    );
  }

  return <GitLaneView route={route} repository={repository} lane={lane} loading={loading} radarLaneId={gitLaneId(lane)} />;
}

function LaneLayout({ route, repository, lane, git }: { route: LaneViewRoute; repository: Repository; lane: LaneEntry; git: LaneGitPanel | null }) {
  const view: LaneTab = route.name === "revision" ? "diff" : route.view;
  const select = (next: LaneTab) => navigate(laneRoute(repository.id, lane.id, next));
  const viewKeys = commandKeys("toggle-lane-view")?.keys;
  useLaneCommands({ "toggle-lane-view": () => select(view === "chat" ? "diff" : "chat") });
  const conflict = lane.status === "deleting" ? null : laneConflictLabel(lane.radarLane);
  const [sessionSlot, setSessionSlot] = useState<HTMLElement | null>(null);
  const [sessionTitle, setSessionTitle] = useState<string | null>(null);
  const shownSessionTitle = lane.runs.length > 0 ? sessionTitle : null;

  return (
    <section className="flex h-full min-h-0 min-w-0 flex-col" aria-label={t("repositories.lane.label", { lane: lane.name })}>
      <Topbar
        title={
          <span className="flex min-w-0 items-center gap-2">
            <LaneStatusHint lane={lane} label={conflict} side="bottom">
              {conflict ? (
                <StatusIcon tone="error" icon={GitMerge} data-lane-conflict="" className="size-3" />
              ) : (
                <StatusDot tone={laneTone(lane.status)} compact />
              )}
            </LaneStatusHint>
            <LaneTitle lane={lane} hint={shownSessionTitle} />
          </span>
        }
        subtitle={
          <span className="flex min-w-0 items-center gap-2">
            <span className="min-w-12 shrink">
              <LaneSubtitle lane={lane} repository={repository} showChanges={!git} />
            </span>
            {git?.operation}
            <LinkedTasks lane={lane} />
            {git?.status}
          </span>
        }
      >
        {git?.alerts}
        {git?.toolbar}
        <span ref={setSessionSlot} data-slot="lane-session-actions" className="flex flex-none items-center gap-2 text-xs empty:hidden" />
        {!git && !lane.isMain && lane.radarLane && (
          <Hint label={t("repositories.lane.noGitActions")}>
            <span role="note" tabIndex={0} aria-label={t("repositories.lane.noGitActions")} className="inline-flex size-[30px] items-center justify-center rounded-md text-muted-foreground focus-ring">
              <GitBranch aria-hidden="true" className="size-4" />
            </span>
          </Hint>
        )}
        {git?.actions}
        <Hint label={t("repositories.lane.viewHint")} keys={viewKeys}>
          <span className="inline-flex" aria-keyshortcuts={viewKeys ? ariaKeyShortcuts(viewKeys) : undefined}>
            <Segmented
              label={t("repositories.lane.view")}
              value={view}
              options={[
                { value: "chat", label: t("repositories.lane.chat") },
                { value: "diff", label: t("repositories.lane.diff") }
              ]}
              onChange={select}
            />
          </span>
        </Hint>
        <LaneActionsMenu lane={lane} repository={repository} git={git} />
      </Topbar>
      {git?.dialogs}
      <CrossFade value={view} className="flex min-h-0 flex-1 flex-col">
        <div hidden={view !== "chat"} className={view === "chat" ? "flex min-h-0 flex-1 flex-col" : "hidden"}>
          <LaneChat
            lane={lane}
            baseBranch={lane.radarLane?.baseBranch ?? repository.baseBranch}
            focusRunId={route.name === "lane" ? (route.run ?? null) : null}
            focusSequence={route.name === "lane" ? (route.event ?? null) : null}
            toolbarSlot={sessionSlot}
            onSessionTitle={setSessionTitle}
          />
        </div>
        {view === "diff" && <LaneDiff route={route} lane={lane} onDiscard={git ? (path) => git.requestDiscard([path]) : undefined} />}
      </CrossFade>
    </section>
  );
}
