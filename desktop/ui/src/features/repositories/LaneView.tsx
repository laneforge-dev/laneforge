import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { Segmented } from "../../components/Segmented";
import { Topbar } from "../../components/shell/Topbar";
import type { Repository } from "../../api/types/repositories";
import { laneRoute, type LaneTab, type RepositoriesRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { AgentView } from "../agent/AgentView";
import { DiffView } from "../diff/DiffView";
import { RevisionDiffView } from "../diff/RevisionDiffView";
import type { LaneEntry } from "./laneModel";
import { LaneStartBox } from "./LaneStartBox";
import { AttachmentDropZone } from "../agent/attachments/AttachmentDropZone";
import { useAttachments } from "../agent/attachments/useAttachments";
import { useLaneGitPanel, type LaneGitPanel } from "./git/LaneGitPanel";
import { canStartIn, openNewLane } from "./newLane";

type LaneViewRoute = Extract<RepositoriesRoute, { name: "lane" | "revision" }>;

interface LaneViewProps {
  route: LaneViewRoute;
  repository: Repository | undefined;
  lane: LaneEntry | undefined;
  loading: boolean;
}

function plural(count: number, word: string): string {
  return `${count} ${word}${count === 1 ? "" : "s"}`;
}

function laneSubtitle(lane: LaneEntry, repository: Repository): string {
  const changed = lane.radarLane?.changedFiles.length ?? 0;
  const branch = lane.isMain ? `${repository.baseBranch} (main checkout)` : (lane.branch ?? "no branch");
  return [repository.name, branch, lane.isMain ? null : `from ${repository.baseBranch}`, plural(changed, "changed file")]
    .filter(Boolean)
    .join(" · ");
}

function CenteredPane({ children }: { children: ReactNode }) {
  return <div className="flex min-h-0 flex-1 flex-col overflow-y-auto">{children}</div>;
}

function StartInLane({ lane }: { lane: LaneEntry }) {
  if (!canStartIn(lane)) {
    return (
      <CenteredPane>
        <EmptyState
          title="No agent in this lane yet"
          body="Laneforge starts agents only in lanes it created. Create a lane to start an agent."
          action={
            <Button variant="default" onClick={() => openNewLane(lane.repositoryId)}>
              New lane…
            </Button>
          }
        />
      </CenteredPane>
    );
  }

  return <StartableLane laneId={lane.id} />;
}

function StartableLane({ laneId }: { laneId: string }) {
  const attachments = useAttachments(laneId);

  return (
    <AttachmentDropZone onFiles={attachments.add} className="flex min-h-0 flex-1 flex-col">
      <div className="flex min-h-0 flex-1 flex-col overflow-y-auto">
        <div className="m-auto grid w-full max-w-[640px] gap-2 px-6 py-8 text-center">
          <h2 className="text-sm">No agent in this lane yet</h2>
          <p className="text-balance text-muted-foreground">The agent works in this lane's worktree. Every run shows up here as one chat.</p>
        </div>
      </div>
      <LaneStartBox laneId={laneId} attachments={attachments} />
    </AttachmentDropZone>
  );
}

function LaneChat({ lane, focusRunId, focusSequence }: { lane: LaneEntry; focusRunId: string | null; focusSequence: number | null }) {
  const latest = lane.runs.at(-1);
  if (!latest) {
    return <StartInLane lane={lane} />;
  }

  return (
    <AgentView
      key={latest.id}
      id={latest.id}
      focusSequence={focusSequence}
      focusRunId={focusRunId}
      earlierRuns={lane.runs.slice(0, -1)}
      readOnly={lane.isMain}
      showThemeToggle={false}
    />
  );
}

function LaneDiff({ route, lane, onDiscard }: { route: LaneViewRoute; lane: LaneEntry; onDiscard?: (path: string) => void }) {
  const radarLaneId = lane.radarLane?.id;
  if (!radarLaneId) {
    return (
      <EmptyState
        title={lane.isMain ? "No uncommitted changes" : "No diff for this lane"}
        body={lane.isMain ? "The main checkout has no uncommitted changes." : "This lane's worktree no longer exists."}
      />
    );
  }

  return route.name === "revision" ? (
    <RevisionDiffView repositoryId={route.repositoryId} laneId={radarLaneId} kind={route.kind} sha={route.sha} path={route.path} />
  ) : (
    <DiffView repositoryId={route.repositoryId} laneId={radarLaneId} path={route.path} onDiscard={onDiscard} />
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

  return [radar.headCommit, radar.aheadBy, radar.behindBy, radar.hasUncommittedChanges, radar.changedFiles.map((file) => `${file.path}:${file.uncommitted}`).join(",")].join("|");
}

function GitLaneView(props: LaneViewProps & { lane: LaneEntry; repository: Repository; radarLaneId: string }) {
  const git = useLaneGitPanel({ lane: props.lane, radarLaneId: props.radarLaneId, revision: gitRevision(props.lane) });
  return <LaneLayout {...props} git={git} />;
}

export function LaneView({ route, repository, lane, loading }: LaneViewProps) {
  if (!repository) {
    return <EmptyState title="Repository not found" body="It may have been removed from Laneforge." />;
  }

  if (!lane) {
    return loading ? (
      <div className="relative h-full">
        <LoadingOverlay label="Loading the lane…" />
      </div>
    ) : (
      <EmptyState title="Lane not found" body="It may have been removed." />
    );
  }

  const radarLaneId = gitLaneId(lane);
  return radarLaneId ? (
    <GitLaneView route={route} repository={repository} lane={lane} loading={loading} radarLaneId={radarLaneId} />
  ) : (
    <LaneLayout route={route} repository={repository} lane={lane} git={null} />
  );
}

function LaneLayout({ route, repository, lane, git }: { route: LaneViewRoute; repository: Repository; lane: LaneEntry; git: LaneGitPanel | null }) {
  const view: LaneTab = route.name === "revision" ? "diff" : route.view;
  const select = (next: LaneTab) => navigate(laneRoute(repository.id, lane.id, next));

  return (
    <section className="flex h-full min-h-0 min-w-0 flex-col" aria-label={`Lane ${lane.name}`}>
      <Topbar title={lane.name} subtitle={laneSubtitle(lane, repository)}>
        <Segmented
          label="Lane view"
          value={view}
          options={[
            { value: "chat", label: "Chat" },
            { value: "diff", label: "Diff" }
          ]}
          onChange={select}
        />
      </Topbar>
      {git?.toolbar && (
        <div
          role="toolbar"
          aria-label="Lane Git"
          className="flex flex-none flex-wrap items-center gap-2 border-b border-line px-6 py-2 max-[720px]:px-3.5"
        >
          {git.toolbar}
        </div>
      )}
      {git?.banner}
      {git?.dialogs}
      <div className="flex min-h-0 flex-1 flex-col">
        {view === "chat" ? (
          <LaneChat
            lane={lane}
            focusRunId={route.name === "lane" ? (route.run ?? null) : null}
            focusSequence={route.name === "lane" ? (route.event ?? null) : null}
          />
        ) : (
          <LaneDiff route={route} lane={lane} onDiscard={git ? (path) => git.requestDiscard([path]) : undefined} />
        )}
      </div>
    </section>
  );
}
