import { useMemo, useRef, useState } from "react";
import { Ellipsis } from "lucide-react";
import { toast } from "sonner";
import { t } from "@/i18n";
import { ariaKeyShortcuts } from "@/lib/keys";
import { focusWithoutRing, lastInputWasPointer } from "@/lib/inputModality";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import type { DisplayText } from "../../api/types/common";
import type { Repository } from "../../api/types/repositories";
import type { AppCommandId } from "../../app/appCommands";
import { DeleteLaneDialog, type DeletableLane } from "./lanes/DeleteLaneDialog";
import { Hint } from "../../components/Hint";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { openInEditor } from "../../domain/laneGit/laneGitActions";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { pendingBySession } from "../../domain/lanes/sessionState";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import { buildLaneRow } from "../../domain/radar/laneRows";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { shownWorkspaceRadar } from "../../domain/radar/archivedLanes";
import { buildWorkspaceRadar } from "../../domain/radar/workspaceRadar";
import { tasksStore } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { agentsStore, radarStore } from "../../state/stores";
import { LinkTaskDialog, type LinkableLane } from "./lanes/LinkTaskDialog";
import { LaneMenuGroups } from "./lanes/LaneMenuGroups";
import { laneEntryMenuGroups, laneMenuGroups, lanePageGroups, type LaneMenuGroupModel, type LaneMenuItemId, type LaneMenuItemModel } from "../../domain/radar/laneMenu";
import type { LaneGitPanel } from "./git/LaneGitPanel";
import { useLaneCommands } from "./useLaneCommands";

const pageCommands: Partial<Record<LaneMenuItemId, AppCommandId>> = {
  editor: "open-lane-in-editor",
  commit: "commit-lane",
  push: "push-lane",
  ship: "ship-lane"
};

function pageShortcut(item: LaneMenuItemModel): string[] | undefined {
  const command = pageCommands[item.id];
  return command ? commandKeys(command)?.keys : undefined;
}

const emptyErrors = new Map<string, DisplayText>();

function useLaneMenuGroups(lane: LaneEntry, repository: Repository, git: LaneGitPanel | null, actions: { link: () => void; remove: () => void }): LaneMenuGroupModel[] {
  const radar = useStore(radarStore);
  const agents = useStore(agentsStore);
  const inputs = useStore(pendingInputsStore);
  const tasks = useStore(tasksStore).byId;
  const agentLabel = useAgentLabel();
  const row = useMemo(() => {
    const sessions = Object.values(agents);
    const build = lane.archived ? buildWorkspaceRadar : shownWorkspaceRadar;
    const repo = build([repository], radar, sessions)[0];
    const model = repo?.lanes.find((candidate) => candidate.id === lane.id);
    return repo && model ? buildLaneRow(repo, model, pendingBySession(inputs), emptyErrors, Object.values(tasks), agentLabel) : null;
  }, [repository, radar, agents, inputs, tasks, lane.id, lane.archived, agentLabel]);

  const groups = row
    ? laneMenuGroups(row, {
        repositoryId: repository.id,
        repositoryPath: repository.path,
        baseBranch: row.model.lane.baseBranch,
        entry: lane,
        canGit: git !== null,
        canPush: git?.canPush ?? false,
        requestGit: (command) => {
          const reason = git?.run(command);
          if (reason) {
            toast.message(reason);
          }
        },
        ...actions
      })
    : laneEntryMenuGroups(lane, actions);
  return lanePageGroups(groups, git?.discard ?? null);
}

export function LaneActionsMenu({ lane, repository, git }: { lane: LaneEntry; repository: Repository; git: LaneGitPanel | null }) {
  const [open, setOpen] = useState(false);
  const [removing, setRemoving] = useState<DeletableLane | null>(null);
  const [linking, setLinking] = useState<LinkableLane | null>(null);
  const afterClose = useRef<(() => void) | null>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  const target = { repositoryId: lane.repositoryId, id: lane.id, label: lane.name };
  const groups = useLaneMenuGroups(lane, repository, git, { link: () => setLinking(target), remove: () => setRemoving(target) });
  const keys = commandKeys("lane-actions")?.keys;
  const label = t("repositories.lane.git.more");

  useLaneCommands({
    "lane-actions": () => setOpen((current) => !current),
    "open-lane-in-editor": () => void openInEditor(lane.repositoryId, lane.id)
  });

  if (groups.length === 0) {
    return null;
  }

  return (
    <>
      <DropdownMenu open={open} onOpenChange={setOpen}>
        <Hint label={label} keys={keys}>
          <DropdownMenuTrigger ref={trigger} asChild>
            <Button size="icon-sm" variant="ghost" aria-label={label} aria-keyshortcuts={keys ? ariaKeyShortcuts(keys) : undefined}>
              <Ellipsis aria-hidden="true" />
            </Button>
          </DropdownMenuTrigger>
        </Hint>
        <DropdownMenuContent
          align="end"
          className="min-w-56"
          onCloseAutoFocus={(event) => {
            const action = afterClose.current;
            if (action) {
              afterClose.current = null;
              event.preventDefault();
              if (lastInputWasPointer()) {
                focusWithoutRing(trigger.current);
              } else {
                trigger.current?.focus();
              }
              action();
            }
          }}
        >
          <LaneMenuGroups
            groups={groups}
            shortcutKeys={pageShortcut}
            onSelect={(item) => {
              afterClose.current = item.run;
            }}
          />
        </DropdownMenuContent>
      </DropdownMenu>
      <DeleteLaneDialog lane={removing} onClose={() => setRemoving(null)} />
      <LinkTaskDialog lane={linking} onClose={() => setLinking(null)} />
    </>
  );
}
