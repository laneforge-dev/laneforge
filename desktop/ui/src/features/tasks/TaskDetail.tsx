import { useEffect, useRef, useState, type ReactNode } from "react";
import { ClipboardCopy, FileText, ImageIcon, MoreHorizontal, Paperclip, Pencil, Play, Plus, RefreshCw, RotateCcw, Trash2, Unlink } from "lucide-react";
import { toast } from "sonner";
import { Callout } from "@/components/Callout";
import { Chip } from "@/components/Chip";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { EmptyState } from "@/components/EmptyState";
import { HeaderAction, HeaderButton } from "@/components/HeaderAction";
import { Hint } from "@/components/Hint";
import { QuietCard } from "@/components/QuietCard";
import { ariaKeyShortcuts } from "@/lib/keys";
import { StatusDot } from "@/components/StatusDot";
import { Topbar } from "@/components/shell/Topbar";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { Input } from "@/components/ui/input";
import { Separator } from "@/components/ui/separator";
import { Skeleton } from "@/components/ui/skeleton";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t } from "@/i18n";
import { relativeTime } from "@/lib/format";
import { useRevealAfterLoading } from "@/lib/motion";
import { usePageShortcut } from "@/lib/usePageShortcut";
import { cn } from "@/lib/utils";
import { ApiError } from "../../api/apiError";
import type { TaskAttachment, TaskContract } from "../../api/types/tasks";
import { laneStatusLabel, laneTone } from "../../domain/lanes/laneModel";
import { attachmentMarkdown, downloadTaskAttachment, isImageAttachment, removeAttachmentReferences, removeTaskAttachment, uploadTaskFiles, type TaskAttachmentRef } from "../../domain/tasks/taskAttachments";
import { maximumTitleLength } from "../../domain/tasks/taskInput";
import { taskKey, taskPriorityLabel, taskStatusLabel } from "../../domain/tasks/taskLabels";
import { checkTaskItem, fetchTask, purgeTask, storeTask, taskProblem, tasksStore, trashArchivedTask, unlinkLane, updateTask } from "../../domain/tasks/taskStore";
import { laneRoute } from "../../router/route";
import { sharedElementProps } from "../../router/routeTransition";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { addDraftUploads, changeDescriptionDraft, descriptionDraft, dropDescriptionDraft, dropUnchangedDescriptionDraft, startDescriptionDraft, useDescriptionDraft } from "./descriptionDrafts";
import { LabelPicker } from "./LabelPicker";
import { LinkLanePicker } from "./LinkLanePicker";
import { RefreshIssueDialog } from "./TaskIssueDialogs";
import { PriorityItems, StatusItems, TaskActionsMenu, copyKeyAndTitle, reportFailure } from "./TaskMenus";
import { MarkdownEditor } from "../../components/markdown/MarkdownEditor";
import { MarkdownView } from "../../components/markdown/MarkdownView";
import { restoreRemovedTask } from "./restoreRemovedTask";
import { linkedLanes, useLaneLookup } from "./taskLanes";
import { ChecklistProgress, LabelChip, Mono, NeedsYouBadge, PriorityIcon, TaskStatusIcon, provenanceText } from "./taskParts";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";

const detailShortcuts = {
  more: { key: "m", label: "M" },
  copyTask: { key: "y", label: "Y" },
  startLane: { key: "l", label: "L" }
} as const;

interface TaskDetailProps {
  taskId: string;
  onBack: () => void;
  onStartLane: (task: TaskContract) => void;
}

function PropertyRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid min-h-8 grid-cols-[96px_minmax(0,1fr)] items-start gap-3 text-[13px]">
      <span className="flex min-h-8 items-center text-muted-foreground">{label}</span>
      <div className="flex min-h-8 min-w-0 flex-wrap items-center gap-1.5">{children}</div>
    </div>
  );
}

function IconAction({ label, onClick, children, disabled }: { label: string; onClick?: () => void; children: ReactNode; disabled?: boolean }) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <Button size="icon-sm" variant="ghost" aria-label={label} onClick={onClick} disabled={disabled}>
          {children}
        </Button>
      </TooltipTrigger>
      <TooltipContent>{label}</TooltipContent>
    </Tooltip>
  );
}

function LaneLinkButton({ branch, onClick, children }: { branch: string | null; onClick: () => void; children: ReactNode }) {
  const button = (
    <Button size="xs" variant="link" className="block h-auto min-h-0 min-w-0 truncate p-0" onClick={onClick}>
      {children}
    </Button>
  );
  return branch ? <Hint label={branch}>{button}</Hint> : button;
}

type Fallback = { kind: "loading" } | { kind: "found"; task: TaskContract } | { kind: "missing" } | { kind: "error"; message: string };

function isMissing(error: unknown): boolean {
  return error instanceof ApiError && (error.status === 404 || error.status === 400);
}

function useDetailTask(taskId: string): { task: TaskContract | null; fallback: Fallback | null; retry: () => void } {
  const active = useStore(tasksStore).byId[taskId] ?? null;
  const [fallback, setFallback] = useState<Fallback | null>(null);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (active) {
      setFallback(null);
      return;
    }

    let current = true;
    setFallback({ kind: "loading" });
    fetchTask(taskId).then(
        (task) => {
          if (current) {
            storeTask(task);
            setFallback({ kind: "found", task });
          }
        },
        (error: unknown) => current && setFallback(isMissing(error) ? { kind: "missing" } : { kind: "error", message: taskProblem(error, t("tasks.detail.loadFailed")) })
      );
    return () => {
      current = false;
    };
  }, [taskId, active === null, attempt]);

  return { task: active ?? (fallback?.kind === "found" ? fallback.task : null), fallback, retry: () => setAttempt((value) => value + 1) };
}

function TitleEditor({ task, readOnly }: { task: TaskContract; readOnly: boolean }) {
  const [draft, setDraft] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const finish = () => {
    setDraft(null);
    setError(null);
  };
  const save = (fromBlur: boolean) => {
    const title = draft?.trim() ?? "";
    if (!title) {
      if (fromBlur) {
        finish();
        toast.message(t("tasks.detail.titleKept"));
      } else {
        setError(t("tasks.new.titleRequired"));
      }
      return;
    }

    finish();
    if (title !== task.title) {
      void updateTask(task.id, { title }).catch(reportFailure);
    }
  };

  if (draft === null || readOnly) {
    return (
      <h1
        className={cn("rounded-md wrap-anywhere text-[22px] leading-tight font-semibold tracking-[-.01em]", !readOnly && "-mx-2 cursor-text px-2 transition-colors hover:bg-surface/60")}
        onClick={() => !readOnly && setDraft(task.title)}
        {...sharedElementProps({ name: "task", taskId: task.id })}
      >
        {task.title}
      </h1>
    );
  }

  return (
    <div className="grid gap-1">
      <Input
        autoFocus
        aria-label={t("tasks.field.title")}
        aria-invalid={error !== null || undefined}
        aria-describedby={error ? "task-title-error" : undefined}
        value={draft}
        maxLength={maximumTitleLength}
        className="h-11 text-[20px] font-semibold"
        onChange={(event) => {
          setDraft(event.target.value);
          setError(null);
        }}
        onBlur={() => save(true)}
        onKeyDown={(event) => {
          if (event.key === "Enter") {
            event.preventDefault();
            save(false);
          }
          if (event.key === "Escape") {
            finish();
          }
        }}
      />
      {error && (
        <p id="task-title-error" role="alert" className="text-[12px] text-destructive">
          {error}
        </p>
      )}
    </div>
  );
}

export function TaskDetail({ taskId, onBack, onStartLane }: TaskDetailProps) {
  const agentLabel = useAgentLabel();
  const { task, fallback, retry } = useDetailTask(taskId);
  const reveal = useRevealAfterLoading(task === null && (fallback === null || fallback.kind === "loading"));
  const repositories = useStore(repositoriesStore);
  const lanes = useLaneLookup();
  const draft = useDescriptionDraft(taskId);
  const [saving, setSaving] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [confirmRefresh, setConfirmRefresh] = useState(false);
  const [confirmPurge, setConfirmPurge] = useState(false);
  const [confirmDiscard, setConfirmDiscard] = useState(false);
  const [menuOpen, setMenuOpen] = useState(false);
  const [removing, setRemoving] = useState(false);
  const picker = useRef<HTMLInputElement>(null);

  useEffect(() => {
    setConfirmDiscard(false);
    return () => dropUnchangedDescriptionDraft(taskId);
  }, [taskId]);

  const activeTask = task !== null && task.archivedAt === null && task.deletedAt === null ? task : null;
  const copyTask = () => {
    if (task) {
      copyKeyAndTitle(task);
    }
  };
  usePageShortcut(detailShortcuts.more, () => setMenuOpen(true), activeTask !== null);
  usePageShortcut(detailShortcuts.copyTask, copyTask, task !== null);
  usePageShortcut(detailShortcuts.startLane, () => activeTask && onStartLane(activeTask), activeTask !== null);

  if (!task) {
    return (
      <div className="flex min-h-0 flex-1 flex-col">
        <Topbar onBack={onBack} backLabel={t("tasks.detail.back")} title={t("tasks.detail.title")} />
        {(fallback === null || fallback.kind === "loading") && (
          <div role="status" aria-label={t("tasks.detail.loading")} className="mx-auto grid w-full max-w-[760px] gap-3 px-10 py-8">
            <Skeleton className="h-7 w-2/3" />
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-4 w-5/6" />
          </div>
        )}
        {fallback?.kind === "missing" && <EmptyState title={t("tasks.detail.missing")} body={t("tasks.detail.missingBody")} action={<Button size="sm" onClick={onBack}>{t("tasks.removed.back")}</Button>} />}
        {fallback?.kind === "error" && (
          <EmptyState title={t("tasks.detail.loadFailed")} body={<span role="alert">{fallback.message}</span>} action={<Button size="sm" onClick={retry}>{t("tasks.retry")}</Button>} />
        )}
      </div>
    );
  }

  const repository = repositories.find((candidate) => candidate.id === task.repositoryId);
  const removed = task.archivedAt !== null || task.deletedAt !== null;
  const editing = removed ? null : (draft?.text ?? null);
  const draftOutdated = draft !== null && draft.original !== task.description;
  const attachments = task.attachments;
  const key = taskKey(task);
  const labelNames = task.labels.map((label) => label.name);
  const linked = linkedLanes(task, lanes);

  const changeLabels = (labels: string[]) => {
    const current = (tasksStore.get().byId[task.id] ?? task).labels.map((label) => label.name);
    if (labels.length === current.length && labels.every((name) => current.includes(name))) {
      return;
    }

    void updateTask(task.id, { labels }).catch(reportFailure);
  };

  const startEditing = () => startDescriptionDraft(task.id, task.description);

  const uploadWhileEditing = async (files: File[]): Promise<TaskAttachmentRef[]> => {
    const uploaded = await uploadTaskFiles(task.id, files);
    addDraftUploads(task.id, uploaded.map((attachment) => attachment.id));
    return uploaded;
  };

  const cancelEditing = () => {
    const saved = tasksStore.get().byId[task.id]?.description ?? task.description;
    const unused = (descriptionDraft(task.id)?.uploads ?? []).filter((id) => !saved.includes(`attachment:${id}`));
    dropDescriptionDraft(task.id);
    for (const id of unused) {
      void removeTaskAttachment(task.id, id).catch(() => undefined);
    }
  };

  const requestCancelEditing = () => {
    if (draft?.text === draft?.original) {
      cancelEditing();
    } else {
      setConfirmDiscard(true);
    }
  };

  const discardEditing = () => {
    setConfirmDiscard(false);
    cancelEditing();
  };

  const saveDescription = async (description: string) => {
    setSaving(true);
    try {
      const result = await updateTask(task.id, { description });
      if (result) {
        dropDescriptionDraft(task.id);
      }
    } catch (error) {
      reportFailure(error);
    } finally {
      setSaving(false);
    }
  };

  const removeAttachment = async (attachmentId: string) => {
    try {
      await removeTaskAttachment(task.id, attachmentId);
      changeDescriptionDraft(task.id, (text) => removeAttachmentReferences(text, attachmentId));
    } catch (error) {
      reportFailure(error);
    }
  };

  const downloadAttachment = async (attachment: TaskAttachment) => {
    try {
      await downloadTaskAttachment(task.id, attachment);
      toast.success(t("tasks.toast.downloading", { name: attachment.name }), { id: `attachment-${attachment.id}` });
    } catch (error) {
      reportFailure(error);
    }
  };

  const attachFiles = async (files: File[]) => {
    if (files.length === 0) {
      return;
    }

    setUploading(true);
    try {
      if (editing !== null) {
        const added = await uploadWhileEditing(files);
        changeDescriptionDraft(task.id, (text) => [text.trimEnd(), ...added.map(attachmentMarkdown)].filter(Boolean).join("\n\n"));
        return;
      }

      const uploaded = await uploadTaskFiles(task.id, files);
      const latest = tasksStore.get().byId[task.id] ?? task;
      const appended = [latest.description.trimEnd(), ...uploaded.map(attachmentMarkdown)].filter(Boolean).join("\n\n");
      await updateTask(task.id, { description: appended });
    } catch (error) {
      reportFailure(error);
    } finally {
      setUploading(false);
    }
  };

  const restore = async () => {
    setRemoving(true);
    try {
      await restoreRemovedTask(task);
      retry();
    } catch (error) {
      reportFailure(error);
    } finally {
      setRemoving(false);
    }
  };

  const moveToTrash = async () => {
    setRemoving(true);
    try {
      await trashArchivedTask(task, retry);
      retry();
    } catch (error) {
      reportFailure(error);
    } finally {
      setRemoving(false);
    }
  };

  const purge = async () => {
    setConfirmPurge(false);
    setRemoving(true);
    try {
      await purgeTask(task.id);
      dropDescriptionDraft(task.id);
      onBack();
    } catch (error) {
      reportFailure(error);
      setRemoving(false);
    }
  };

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <Topbar
        onBack={onBack}
        backLabel={t("tasks.detail.back")}
        title={
          <span className="flex min-w-0 items-center gap-2">
            <span className="truncate">{key}</span>
            {task.needsYou && <NeedsYouBadge />}
          </span>
        }
        subtitle={t("tasks.detail.subtitle", { repository: repository?.name ?? task.repositoryId, status: taskStatusLabel(task.status) })}
      >
        {!removed && (
          <Hint label={t("tasks.actions.more", { key })} keys={[detailShortcuts.more.label]}>
            <span className="inline-flex">
              <TaskActionsMenu
                task={task}
                open={menuOpen}
                onOpenChange={setMenuOpen}
                onStartLane={() => onStartLane(task)}
                lane={linked.at(0)}
                trigger={
                  <HeaderButton aria-label={t("tasks.actions.more", { key })} aria-keyshortcuts={ariaKeyShortcuts([detailShortcuts.more.label])}>
                    <MoreHorizontal aria-hidden="true" />
                  </HeaderButton>
                }
              />
            </span>
          </Hint>
        )}
        <HeaderAction label={t("tasks.detail.copyKeyAndTitle")} icon={<ClipboardCopy aria-hidden="true" />} keys={[detailShortcuts.copyTask.label]} onClick={copyTask} />
        {!removed && <HeaderAction primary label={t("tasks.actions.startLane")} icon={<Play aria-hidden="true" />} keys={[detailShortcuts.startLane.label]} onClick={() => onStartLane(task)} />}
        {removed &&
          (task.deletedAt ? (
            <HeaderAction label={t("tasks.trash.purge")} icon={<Trash2 aria-hidden="true" />} disabled={removing} onClick={(event) => event.detail <= 1 && setConfirmPurge(true)} />
          ) : (
            <HeaderAction label={t("tasks.actions.trash")} icon={<Trash2 aria-hidden="true" />} disabled={removing} onClick={() => void moveToTrash()} />
          ))}
        {removed && <HeaderAction primary label={t("tasks.removed.restore")} icon={<RotateCcw aria-hidden="true" />} disabled={removing} onClick={() => void restore()} />}
      </Topbar>
      {removed && (
        <Callout role="status" className="mx-6 mt-3" title={task.deletedAt ? t("tasks.detail.inTrash") : t("tasks.detail.archived")} />
      )}
      <ConfirmDialog
        open={confirmPurge}
        tone="danger"
        title={t("tasks.trash.purgeTitle", { key })}
        body={t("tasks.trash.purgeBody")}
        confirmLabel={t("tasks.trash.purge")}
        onConfirm={() => void purge()}
        onCancel={() => setConfirmPurge(false)}
      />
      <ConfirmDialog
        open={confirmDiscard}
        tone="danger"
        title={t("tasks.detail.discardTitle")}
        body={t("tasks.detail.discardBody")}
        confirmLabel={t("tasks.detail.discard")}
        cancelLabel={t("tasks.detail.keepEditing")}
        onConfirm={discardEditing}
        onCancel={() => setConfirmDiscard(false)}
      />
      <div className={cn("grid min-h-0 flex-1 grid-rows-1 grid-cols-[minmax(0,1fr)_300px] max-[1000px]:grid-cols-[minmax(0,1fr)_240px]", reveal)}>
        <div data-task-main="" className="min-h-0 overflow-auto">
          <Input
            ref={picker}
            type="file"
            multiple
            hidden
            aria-hidden="true"
            tabIndex={-1}
            onChange={(event) => {
              const files = Array.from(event.target.files ?? []);
              event.target.value = "";
              void attachFiles(files);
            }}
          />
          <div className="mx-auto grid max-w-[760px] grid-cols-1 gap-5 px-10 py-8 max-[720px]:px-4">
            <TitleEditor key={task.id} task={task} readOnly={removed} />
            <section aria-label={t("tasks.field.description")} className="grid grid-cols-1 gap-2">
              <div className="flex items-center gap-2 text-[12px] text-muted-foreground">
                <strong className="font-semibold text-text">{t("tasks.field.description")}</strong>
                <ChecklistProgress done={task.checklist.done} total={task.checklist.total} />
                {editing === null && !removed && (
                  <span className="ml-auto">
                    <IconAction label={t("tasks.detail.edit")} onClick={startEditing}>
                      <Pencil />
                    </IconAction>
                  </span>
                )}
              </div>
              {editing === null ? (
                <div className="-mx-2 rounded-md px-2 py-1 text-[14px] transition-colors hover:bg-surface/60" onDoubleClick={() => !removed && startEditing()}>
                  <MarkdownView text={task.description} taskId={task.id} emptyText={t("tasks.detail.noDescription")} onCheck={removed ? undefined : (index, checked) => void checkTaskItem(task.id, index, checked)} />
                </div>
              ) : (
                <div className="grid grid-cols-1 gap-2">
                  <MarkdownEditor
                    label={t("tasks.field.description")}
                    autoFocus
                    value={editing}
                    onChange={(text) => changeDescriptionDraft(task.id, () => text)}
                    minHeight={220}
                    taskId={task.id}
                    onFiles={uploadWhileEditing}
                    onSubmit={() => void saveDescription(editing)}
                    onEscape={requestCancelEditing}
                  />
                  {draftOutdated && (
                    <p role="status" className="text-[12px] text-muted-foreground">
                      {t("tasks.detail.draftOutdated")}
                    </p>
                  )}
                  <div className="flex justify-end gap-2">
                    <Button size="sm" variant="ghost" onClick={requestCancelEditing} disabled={saving}>
                      {t("common.cancel")}
                    </Button>
                    <Button size="sm" loading={saving} onClick={() => void saveDescription(editing)}>
                      {t("tasks.detail.save")}
                    </Button>
                  </div>
                </div>
              )}
            </section>
            {task.updatedBy && <span className="text-[11px] wrap-anywhere text-muted-foreground">{t("tasks.detail.editedBy", { who: provenanceText(task.updatedBy, agentLabel(task.updatedBy.agent)), when: relativeTime(task.updatedAt) })}</span>}
            <Separator className="data-[orientation=horizontal]:mx-0" />
            <section aria-label={t("tasks.detail.attachments")} className="grid grid-cols-1 gap-2">
              <div className="flex items-center gap-2 text-[12px]">
                {removed ? (
                  <Paperclip className="size-3.5 text-muted-foreground" aria-hidden="true" />
                ) : (
                  <Tooltip>
                    <TooltipTrigger asChild>
                      <Button
                        variant="link"
                        size="xs"
                        aria-label={t("tasks.detail.addFilesHint")}
                        loading={uploading}
                        className="-ml-1 min-h-0 px-1 text-muted-foreground hover:text-text [&_svg:not([class*='size-'])]:size-3.5"
                        onClick={() => picker.current?.click()}
                      >
                        <Paperclip />
                      </Button>
                    </TooltipTrigger>
                    <TooltipContent>{t("tasks.detail.addFilesHint")}</TooltipContent>
                  </Tooltip>
                )}
                <strong className="font-semibold">{t("tasks.detail.attachments")}</strong>
                <span className="text-muted-foreground">{attachments.length}</span>
              </div>
              <div className="flex flex-wrap gap-2">
                {attachments.map((attachment) => {
                  const Glyph = isImageAttachment(attachment) ? ImageIcon : FileText;
                  return (
                    <Chip
                      key={attachment.id}
                      className="pl-0.5"
                      onRemove={removed ? undefined : () => void removeAttachment(attachment.id)}
                      removeLabel={t("tasks.detail.removeAttachment", { name: attachment.name })}
                    >
                      <Button
                        size="xs"
                        variant="ghost"
                        className="h-5 min-h-5 max-w-full gap-1.5 rounded-sm px-1.5 font-normal text-text"
                        aria-label={t("tasks.detail.openAttachment", { name: attachment.name })}
                        onClick={() => void downloadAttachment(attachment)}
                      >
                        <Glyph className="size-3.5 text-muted-foreground" aria-hidden="true" />
                        <span className="truncate">{attachment.name}</span>
                      </Button>
                    </Chip>
                  );
                })}
                {attachments.length === 0 && <span className="text-[12px] text-muted-foreground">{t("tasks.detail.noAttachments")}</span>}
              </div>
            </section>
          </div>
        </div>
        <aside aria-label={t("tasks.detail.properties")} className="m-2 ml-0 grid max-h-[calc(100%-1rem)] grid-cols-1 content-start gap-1 self-start overflow-x-hidden overflow-y-auto rounded-lg border border-divider bg-surface px-4 py-4">
          <PropertyRow label={t("tasks.field.status")}>
            <DropdownMenu>
              <DropdownMenuTrigger asChild disabled={removed}>
                <Button size="xs" variant="ghost" className="-ml-2 text-text">
                  <TaskStatusIcon status={task.status} />
                  {taskStatusLabel(task.status)}
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="start" className="w-48">
                <StatusItems task={task} />
              </DropdownMenuContent>
            </DropdownMenu>
          </PropertyRow>
          <PropertyRow label={t("tasks.field.priority")}>
            <DropdownMenu>
              <DropdownMenuTrigger asChild disabled={removed}>
                <Button size="xs" variant="ghost" className="-ml-2 text-text">
                  <PriorityIcon priority={task.priority} />
                  {taskPriorityLabel(task.priority)}
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="start" className="w-48">
                <PriorityItems task={task} />
              </DropdownMenuContent>
            </DropdownMenu>
          </PropertyRow>
          <PropertyRow label={t("tasks.field.labels")}>
            {removed ? (
              task.labels.map((label) => <LabelChip key={label.id} label={label} />)
            ) : (
              <LabelPicker
                repository={repository ?? { id: task.repositoryId, name: task.repositoryId }}
                value={labelNames}
                known={task.labels}
                onChange={changeLabels}
                showNames
                size="xs"
              />
            )}
          </PropertyRow>
          <PropertyRow label={t("tasks.field.repository")}><span className="min-w-0 wrap-anywhere">{repository?.name ?? task.repositoryId}</span></PropertyRow>
          {task.issue && (
            <PropertyRow label={t("tasks.field.issue")}>
              <Mono>{t("tasks.issueNumber", { number: task.issue.number })}</Mono>
              {!removed && (
                <IconAction label={t("tasks.actions.refreshFromIssue", { number: task.issue.number })} onClick={() => setConfirmRefresh(true)}>
                  <RefreshCw />
                </IconAction>
              )}
              <RefreshIssueDialog task={task} open={confirmRefresh} onClose={() => setConfirmRefresh(false)} />
            </PropertyRow>
          )}
          <Separator className="my-3 data-[orientation=horizontal]:-mx-4" />
          <div className="flex items-center text-[12px]">
            <strong className="font-semibold">{t("tasks.detail.lanes")}</strong>
            {!removed && (
              <Tooltip>
                <LinkLanePicker task={task} onStartLane={() => onStartLane(task)}>
                  <TooltipTrigger asChild>
                    <Button size="icon-sm" variant="ghost" className="ml-auto" aria-label={t("tasks.lanes.link")}>
                      <Plus aria-hidden="true" />
                    </Button>
                  </TooltipTrigger>
                </LinkLanePicker>
                <TooltipContent>{t("tasks.lanes.link")}</TooltipContent>
              </Tooltip>
            )}
          </div>
          {linked.length === 0 && <EmptyState size="sm" title={t("tasks.lanes.none")} />}
          {linked.map((lane) => {
            const laneId = lane.id;
            const name = lane.name;
            return (
              <QuietCard key={laneId} compact className="group gap-1.5 p-2.5">
                <span className="flex min-w-0 items-center gap-2">
                  <StatusDot tone={laneTone(lane.status)} compact />
                  <LaneLinkButton branch={lane.isMain ? null : (lane.branch ?? null)} onClick={() => navigate(laneRoute(task.repositoryId, laneId))}>
                    {name}
                  </LaneLinkButton>
                  {!removed && (
                    <span className="ml-auto">
                      <Tooltip>
                        <TooltipTrigger asChild>
                          <Button
                            size="icon-xs"
                            variant="ghost"
                            aria-label={t("tasks.lanes.unlink", { lane: name })}
                            onClick={() => void unlinkLane(task.id, laneId).catch(reportFailure)}
                          >
                            <Unlink />
                          </Button>
                        </TooltipTrigger>
                        <TooltipContent>{t("tasks.lanes.unlink", { lane: name })}</TooltipContent>
                      </Tooltip>
                    </span>
                  )}
                </span>
                <span className="text-[11px] text-muted-foreground">{laneStatusLabel(lane.status)}</span>
              </QuietCard>
            );
          })}
          <Separator className="my-3 data-[orientation=horizontal]:-mx-4" />
          <PropertyRow label={t("tasks.detail.created")}>
            <span className="min-w-0 wrap-anywhere text-muted-foreground">{task.createdBy ? t("tasks.detail.whenBy", { when: relativeTime(task.createdAt), who: provenanceText(task.createdBy, agentLabel(task.createdBy.agent)) }) : relativeTime(task.createdAt)}</span>
          </PropertyRow>
          <PropertyRow label={t("tasks.detail.updated")}>
            <span className="text-muted-foreground">{relativeTime(task.updatedAt)}</span>
          </PropertyRow>
        </aside>
      </div>
    </div>
  );
}
