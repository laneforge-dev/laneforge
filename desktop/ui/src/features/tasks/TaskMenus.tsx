import { useRef, useState, type ReactNode } from "react";
import { Archive, ArrowUpRight, Copy, GitBranch, MoreHorizontal, Play, RefreshCw, Trash2 } from "lucide-react";
import { GitHubMark } from "@/components/icons/GitHubMark";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { t } from "@/i18n";
import { focusWithoutRing, lastInputWasPointer } from "@/lib/inputModality";
import { openExternal } from "@/lib/openExternal";
import { flipGhostAttribute } from "@/lib/motion";
import { taskPriorities, taskStatuses, type TaskContract, type TaskPriority, type TaskStatus } from "../../api/types/tasks";
import { taskKey, taskPriorityLabel, taskStatusLabel } from "../../domain/tasks/taskLabels";
import { archiveTask, moveTaskToStatus, taskProblem, trashTask, updateTask, useIssueRepositories } from "../../domain/tasks/taskStore";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { Contained, LinkIssueDialog, RefreshIssueDialog } from "./TaskIssueDialogs";
import { PriorityIcon, TaskStatusIcon } from "./taskParts";
import { Hint } from "../../components/Hint";

export function reportFailure(error: unknown): void {
  toast.error(taskProblem(error, t("tasks.toast.unknown")));
}

function changeStatus(task: TaskContract, status: TaskStatus): void {
  void moveTaskToStatus(task.id, status);
}

function changePriority(task: TaskContract, priority: TaskPriority): void {
  if (task.priority !== priority) {
    void updateTask(task.id, { priority }).catch(reportFailure);
  }
}

async function copyText(text: string, copied: string, failed: string): Promise<void> {
  try {
    if (!navigator.clipboard) {
      throw new Error(failed);
    }
    await navigator.clipboard.writeText(text);
    toast.message(copied);
  } catch {
    toast.error(failed);
  }
}

export function copyKey(task: TaskContract): void {
  const key = taskKey(task);
  void copyText(key, t("tasks.toast.copied", { key }), t("tasks.toast.copyFailed", { key }));
}

export function copyKeyAndTitle(task: TaskContract): void {
  const key = taskKey(task);
  void copyText(`${key} ${task.title}`, t("tasks.toast.keyAndTitleCopied", { key }), t("tasks.toast.keyAndTitleCopyFailed", { key }));
}

export function StatusItems({ task }: { task: TaskContract }) {
  return (
    <DropdownMenuRadioGroup value={task.status} onValueChange={(next) => changeStatus(task, next as TaskStatus)}>
      {taskStatuses.map((status) => (
        <DropdownMenuRadioItem key={status} value={status}>
          <TaskStatusIcon status={status} />
          {taskStatusLabel(status)}
        </DropdownMenuRadioItem>
      ))}
    </DropdownMenuRadioGroup>
  );
}

export function PriorityItems({ task }: { task: TaskContract }) {
  return (
    <DropdownMenuRadioGroup value={task.priority} onValueChange={(next) => changePriority(task, next as TaskPriority)}>
      {taskPriorities.map((priority) => (
        <DropdownMenuRadioItem key={priority} value={priority}>
          <PriorityIcon priority={priority} />
          {taskPriorityLabel(priority)}
        </DropdownMenuRadioItem>
      ))}
    </DropdownMenuRadioGroup>
  );
}

function movedTrigger(taskId: string): HTMLElement | null {
  const triggers = document.querySelectorAll<HTMLElement>(`[data-task-menu-trigger="${CSS.escape(taskId)}"]`);
  return Array.from(triggers).find((candidate) => candidate.closest(`[${flipGhostAttribute}]`) === null) ?? null;
}

interface TaskActionsMenuProps {
  task: TaskContract;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
  onOpen?: () => void;
  onStartLane: () => void;
  lane?: LaneEntry;
  trigger?: ReactNode;
}

export function TaskActionsMenu({ task, open, onOpenChange, onOpen, onStartLane, lane, trigger }: TaskActionsMenuProps) {
  const key = taskKey(task);
  const issueRepositories = useIssueRepositories();
  const canLinkIssue = !task.issue && (issueRepositories === null || issueRepositories.has(task.repositoryId));
  const [dialog, setDialog] = useState<"link-issue" | "refresh-issue" | null>(null);
  const lastTrigger = useRef<HTMLElement | null>(null);
  const rememberTrigger = (node: HTMLElement | null) => {
    if (node) {
      lastTrigger.current = node;
    }
  };
  const returnFocusToMovedTrigger = (event: Event) => {
    if (lastTrigger.current?.isConnected !== false) {
      return;
    }

    const moved = movedTrigger(task.id);
    if (!moved) {
      return;
    }

    event.preventDefault();
    if (lastInputWasPointer()) {
      focusWithoutRing(moved);
    } else {
      moved.focus();
    }
  };
  return (
    <>
    <DropdownMenu open={open} onOpenChange={onOpenChange}>
      {trigger ? (
        <DropdownMenuTrigger ref={rememberTrigger} asChild>
          {trigger}
        </DropdownMenuTrigger>
      ) : (
        <Hint label={t("tasks.actions.more", { key })}>
          <DropdownMenuTrigger ref={rememberTrigger} asChild>
            <Button size="icon-xs" variant="ghost" data-task-menu-trigger={task.id} aria-label={t("tasks.actions.more", { key })} onClick={(event) => event.stopPropagation()}>
              <MoreHorizontal />
            </Button>
          </DropdownMenuTrigger>
        </Hint>
      )}
      <DropdownMenuContent align="end" className="w-56" onClick={(event) => event.stopPropagation()} onCloseAutoFocus={returnFocusToMovedTrigger}>
        <DropdownMenuLabel className="flex min-w-0 items-center gap-2">
          <span className="font-mono whitespace-nowrap">{key}</span>
          <span className="truncate font-normal">{task.title}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        {onOpen && (
          <DropdownMenuItem onSelect={onOpen}>
            <ArrowUpRight />
            {t("tasks.actions.open")}
          </DropdownMenuItem>
        )}
        {lane ? (
          <DropdownMenuItem onSelect={() => navigate(laneRoute(task.repositoryId, lane.id))}>
            <GitBranch />
            {t("tasks.actions.openLane")}
          </DropdownMenuItem>
        ) : (
          <DropdownMenuItem onSelect={onStartLane}>
            <Play />
            {t("tasks.actions.startLane")}
          </DropdownMenuItem>
        )}
        <DropdownMenuSub>
          <DropdownMenuSubTrigger>
            <TaskStatusIcon status={task.status} />
            {t("tasks.field.status")}
          </DropdownMenuSubTrigger>
          <DropdownMenuSubContent className="w-48">
            <StatusItems task={task} />
          </DropdownMenuSubContent>
        </DropdownMenuSub>
        <DropdownMenuSub>
          <DropdownMenuSubTrigger>
            <PriorityIcon priority={task.priority} />
            {t("tasks.field.priority")}
          </DropdownMenuSubTrigger>
          <DropdownMenuSubContent className="w-48">
            <PriorityItems task={task} />
          </DropdownMenuSubContent>
        </DropdownMenuSub>
        <DropdownMenuItem onSelect={() => copyKey(task)}>
          <Copy />
          {t("tasks.actions.copyKey")}
        </DropdownMenuItem>
        {(canLinkIssue || task.issue) && <DropdownMenuSeparator />}
        {canLinkIssue && (
          <DropdownMenuItem onSelect={() => setDialog("link-issue")}>
            <GitHubMark aria-hidden="true" />
            {t("tasks.actions.linkIssue")}
          </DropdownMenuItem>
        )}
        {task.issue && (
          <>
            <DropdownMenuItem onSelect={() => setDialog("refresh-issue")}>
              <RefreshCw />
              {t("tasks.actions.refreshFromIssue", { number: task.issue.number })}
            </DropdownMenuItem>
            <DropdownMenuItem onSelect={() => void openExternal(task.issue?.url ?? "")}>
              <GitHubMark aria-hidden="true" />
              {t("tasks.actions.openIssue")}
            </DropdownMenuItem>
          </>
        )}
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={() => void archiveTask(task.id).catch(reportFailure)}>
          <Archive />
          {t("tasks.actions.archive")}
        </DropdownMenuItem>
        <DropdownMenuItem variant="destructive" onSelect={() => void trashTask(task.id).catch(reportFailure)}>
          <Trash2 />
          {t("tasks.actions.trash")}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
    <Contained>
      <LinkIssueDialog task={task} open={dialog === "link-issue"} onClose={() => setDialog(null)} />
      {task.issue && <RefreshIssueDialog task={task} open={dialog === "refresh-issue"} onClose={() => setDialog(null)} />}
    </Contained>
    </>
  );
}
