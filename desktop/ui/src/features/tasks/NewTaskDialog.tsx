import { useEffect, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { toast } from "sonner";
import { propertyChipClass } from "@/components/Chip";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { CreateDialogField, CreateDialogFooter, CreateDialogHeader, FormError, FormNotes, PropertyRow } from "@/components/CreateDialog";
import { RepositorySelect, compactSelectTrigger } from "@/components/repositories/RepositorySelect";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { t } from "@/i18n";
import { taskPriorities, taskStatuses, type TaskContract, type TaskPriority, type TaskStatus } from "../../api/types/tasks";
import { discardStagedFiles, settleStagedReferences, stageTaskFiles, uploadStagedFiles } from "../../domain/tasks/taskAttachments";
import { taskKey, taskPriorityLabel, taskStatusLabel } from "../../domain/tasks/taskLabels";
import { createTask, taskPrefixesOf, taskProblem, tasksStore, updateTask } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { LabelPicker } from "./LabelPicker";
import { TaskPrefixPicker } from "./TaskPrefixPicker";
import { MarkdownEditor } from "../../components/markdown/MarkdownEditor";
import { maximumTitleLength, suggestedPrefix } from "../../domain/tasks/taskInput";
import { PriorityIcon, TaskStatusIcon } from "./taskParts";
import { initialTaskRepository, rememberTaskRepository, type NewTaskRequest } from "../../domain/tasks/newTask";
import type { Route } from "../../router/route";
import { navigate, useRoute } from "../../router/useRoute";

interface NewTaskDialogProps {
  request: NewTaskRequest | null;
  onClose: () => void;
}

const itemRow = "flex items-center gap-2";

const repositoryNoteId = "new-task-repository-note";

class AttachmentsFailed extends Error {}

function isSubmitKey(event: KeyboardEvent): boolean {
  return (event.metaKey || event.ctrlKey) && event.key === "Enter";
}

function showsTaskList(route: Route, repositoryId: string): boolean {
  return route.name === "tasks" || (route.name === "repositories" && route.tab === "tasks" && route.repositoryId === repositoryId);
}

function announceCreated(task: TaskContract): void {
  toast.success(
    <span className="flex min-w-0 items-baseline gap-1.5">
      <span className="shrink-0 font-mono text-[12px]">{taskKey(task)}</span>
      <span className="min-w-0 truncate">{task.title}</span>
      <span className="shrink-0">{t("tasks.new.created")}</span>
    </span>,
    { id: `task-created-${task.id}`, action: { label: t("tasks.new.openCreated"), onClick: () => navigate({ name: "task", taskId: task.id }) } }
  );
}

function finishAbandoned(task: TaskContract): void {
  const current = tasksStore.get().byId[task.id] ?? task;
  const settled = settleStagedReferences(current.description);
  discardStagedFiles(current.description);
  if (settled !== current.description) {
    void updateTask(task.id, { description: settled }).catch(() => undefined);
  }
}

export function NewTaskDialog({ request, onClose }: NewTaskDialogProps) {
  const repositories = useStore(repositoriesStore);
  const route = useRoute();
  const [repositoryId, setRepositoryId] = useState("");
  const [title, setTitle] = useState("");
  const [initialTitle, setInitialTitle] = useState("");
  const [description, setDescription] = useState("");
  const [status, setStatus] = useState<TaskStatus>("backlog");
  const [priority, setPriority] = useState<TaskPriority>("none");
  const [labels, setLabels] = useState<string[]>([]);
  const [prefix, setPrefix] = useState("");
  const [titleError, setTitleError] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [repositoryError, setRepositoryError] = useState<string | null>(null);
  const focusTitleAfterChoice = useRef(false);
  const [busy, setBusy] = useState(false);
  const [created, setCreated] = useState<TaskContract | null>(null);
  const [confirmDiscard, setConfirmDiscard] = useState(false);
  const [prefixOpen, setPrefixOpen] = useState(false);
  const [editorKey, setEditorKey] = useState(0);
  const submitting = useRef(false);
  const titleInput = useRef<HTMLInputElement>(null);
  const form = useRef<HTMLFormElement>(null);
  const lastRequest = useRef<NewTaskRequest | null>(null);
  const open = request !== null;
  const repository = repositories.find((candidate) => candidate.id === repositoryId);
  const needsPrefix = repository !== undefined && !repository.taskPrefix;
  const prefixes = taskPrefixesOf(repository);
  const chosenPrefix = prefixes.includes(prefix) ? prefix : (repository?.taskPrefix ?? "");
  const dirty = title.trim() !== initialTitle.trim() || description.trim() !== "";

  useEffect(() => {
    if (!request) {
      return;
    }

    setRepositoryId(initialTaskRepository(request.repositoryId, repositories.map((candidate) => candidate.id)));
    lastRequest.current = request;
    setStatus(request.status);
    setTitle(request.title ?? "");
    setInitialTitle(request.title ?? "");
    setDescription("");
    setPriority("none");
    setLabels([]);
    setPrefix("");
    setTitleError(null);
    setFormError(null);
    setRepositoryError(null);
    setCreated(null);
    setConfirmDiscard(false);
    setEditorKey((current) => current + 1);
  }, [request]);

  const close = () => {
    if (created) {
      finishAbandoned(created);
    } else {
      discardStagedFiles(description);
    }
    setConfirmDiscard(false);
    onClose();
  };

  const requestClose = () => {
    if (busy) {
      return;
    }

    if (dirty && !created) {
      setConfirmDiscard(true);
      return;
    }

    close();
  };

  const chooseRepository = (next: string) => {
    if (next !== repositoryId) {
      setLabels([]);
      setPrefix("");
    }
    setRepositoryId(next);
    setRepositoryError(null);
    setFormError(null);
    focusTitleAfterChoice.current = true;
  };

  const create = async (event?: FormEvent) => {
    event?.preventDefault();
    if (submitting.current) {
      return;
    }

    if (!repository) {
      setRepositoryError(t("tasks.new.chooseRepositoryFirst"));
      return;
    }

    if (needsPrefix) {
      return;
    }

    if (!title.trim()) {
      setTitleError(t("tasks.new.titleRequired"));
      titleInput.current?.focus();
      return;
    }

    submitting.current = true;
    setBusy(true);
    setFormError(null);
    let task = created;
    try {
      task ??= await createTask({
        repositoryId: repository.id,
        title: title.trim(),
        status,
        priority,
        ...(description.trim() && { description }),
        ...(labels.length > 0 && { labels }),
        ...(prefixes.length > 1 && chosenPrefix && { prefix: chosenPrefix })
      });
      setCreated(task);
      rememberTaskRepository(repository.id);
      const latest = tasksStore.get().byId[task.id] ?? task;
      const withUploads = await uploadStagedFiles(task.id, latest.description).catch((error: unknown) => {
        throw new AttachmentsFailed(taskProblem(error, t("tasks.toast.unknown")));
      });
      if (withUploads !== latest.description && !(await updateTask(task.id, { description: withUploads }))) {
        throw new AttachmentsFailed(t("tasks.toast.conflictBody"));
      }

      discardStagedFiles(description);
      setCreated(null);
      const saved = tasksStore.get().byId[task.id] ?? task;
      if (request?.onCreated) {
        request.onCreated(saved);
      } else if (!showsTaskList(route, repository.id)) {
        announceCreated(saved);
      }
      onClose();
    } catch (error) {
      if (task) {
        setFormError(t("tasks.new.attachmentsFailed", { key: taskKey(task), problem: error instanceof Error ? error.message : t("tasks.toast.unknown") }));
      } else {
        setFormError(taskProblem(error, t("tasks.new.failed")));
      }
    } finally {
      submitting.current = false;
      setBusy(false);
    }
  };

  const submitFromAnyField = (event: KeyboardEvent<HTMLDivElement>) => {
    if (!isSubmitKey(event) || event.nativeEvent.isComposing || !(event.target instanceof Node) || !event.currentTarget.contains(event.target)) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();
    void create();
  };

  return (
    <>
      <Dialog open={open} onOpenChange={(next) => !next && requestClose()}>
        <DialogContent
          className="gap-3 overflow-x-hidden sm:max-w-[640px] [&>*]:min-w-0"
          onKeyDownCapture={submitFromAnyField}
          onCloseAutoFocus={(event) => {
            const onClosed = lastRequest.current?.onClosed;
            if (onClosed) {
              event.preventDefault();
              onClosed();
            }
          }}
        >
          <CreateDialogHeader title={t("tasks.new.title")}>
            <RepositorySelect
              repositories={repositories}
              value={repositoryId}
              onChange={chooseRepository}
              disabled={created !== null}
              invalid={repositoryError !== null}
              describedBy={repositoryError || needsPrefix ? repositoryNoteId : undefined}
              onCloseAutoFocus={(event) => {
                if (focusTitleAfterChoice.current) {
                  focusTitleAfterChoice.current = false;
                  event.preventDefault();
                  titleInput.current?.focus();
                }
              }}
            />
            {repository && created === null && prefixes.length === 0 && <TaskPrefixPicker repository={repository} open={prefixOpen} onOpenChange={setPrefixOpen} className={propertyChipClass} />}
            {repository && prefixes.length > 1 && (
              <Select value={chosenPrefix} onValueChange={setPrefix} disabled={created !== null}>
                <SelectTrigger aria-label={t("tasks.field.prefix")} className={`${compactSelectTrigger} font-mono`}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {prefixes.map((candidate) => (
                    <SelectItem key={candidate} value={candidate} className="font-mono">
                      {candidate}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          </CreateDialogHeader>
          {repositories.length === 0 && <p className="text-muted-foreground">{t("tasks.new.noRepositories")}</p>}
          <form ref={form} onSubmit={(event) => void create(event)} noValidate className="grid min-w-0 gap-3">
            <CreateDialogField id="new-task-title" error={titleError}>
              <Input
                ref={titleInput}
                aria-label={t("tasks.field.title")}
                autoFocus
                value={title}
                maxLength={maximumTitleLength}
                readOnly={created !== null}
                placeholder={t("tasks.new.titlePlaceholder")}
                className="h-10 text-[15px]"
                onChange={(event) => {
                  setTitle(event.target.value);
                  setTitleError(null);
                }}
                onKeyDown={(event) => {
                  if (event.key === "Tab" && !event.shiftKey && !event.metaKey && !event.ctrlKey && !event.altKey) {
                    const editor = form.current?.querySelector("textarea");
                    if (editor) {
                      event.preventDefault();
                      editor.focus();
                    }
                  }
                }}
              />
            </CreateDialogField>
            <MarkdownEditor
              key={editorKey}
              label={t("tasks.field.description")}
              value={description}
              onChange={setDescription}
              placeholder={t("tasks.new.descriptionPlaceholder")}
              minHeight={120}
              onSubmit={() => void create()}
              onFiles={created ? undefined : stageTaskFiles}
            />
            <PropertyRow testId="new-task-properties">
              <Select value={status} onValueChange={(value) => setStatus(value as TaskStatus)} disabled={created !== null}>
                <SelectTrigger aria-label={t("tasks.field.status")} className={compactSelectTrigger}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent side="top">
                  {taskStatuses.map((candidate) => (
                    <SelectItem key={candidate} value={candidate}>
                      <span className={itemRow}>
                        <TaskStatusIcon status={candidate} />
                        {taskStatusLabel(candidate)}
                      </span>
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              <Select value={priority} onValueChange={(value) => setPriority(value as TaskPriority)} disabled={created !== null}>
                <SelectTrigger aria-label={t("tasks.field.priority")} className={compactSelectTrigger}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent side="top">
                  {taskPriorities.map((candidate) => (
                    <SelectItem key={candidate} value={candidate}>
                      <span className={itemRow}>
                        <PriorityIcon priority={candidate} />
                        {taskPriorityLabel(candidate)}
                      </span>
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              {repository && created === null && <LabelPicker repository={repository} value={labels} onChange={setLabels} side="top" className={propertyChipClass} />}
            </PropertyRow>
            <FormNotes id={repositoryNoteId}>
              {(repositoryError || formError) && <FormError>{repositoryError ?? formError}</FormError>}
              {!repositoryError && !formError && repository && needsPrefix && (
                <p className="m-0 flex flex-wrap items-center gap-x-1 text-muted-foreground">
                  <span>{t("tasks.new.prefixRequired", { repository: repository.name, example: `${suggestedPrefix(repository.name)}-1` })}</span>
                  <Button type="button" variant="link" size="xs" className="min-h-0 px-0 text-[11.5px]" onClick={() => setPrefixOpen(true)}>
                    {t("tasks.new.setPrefix")}
                  </Button>
                </p>
              )}
            </FormNotes>
            <CreateDialogFooter submitLabel={created ? t("tasks.new.retryAttachments") : t("tasks.new.submit")} busy={busy} disabled={!repository || needsPrefix} onCancel={close} />
          </form>
        </DialogContent>
      </Dialog>
      <ConfirmDialog
        open={confirmDiscard}
        title={t("tasks.new.discardTitle")}
        body={t("tasks.new.discardBody")}
        confirmLabel={t("tasks.new.discard")}
        cancelLabel={t("tasks.new.keepEditing")}
        tone="danger"
        onConfirm={close}
        onCancel={() => setConfirmDiscard(false)}
      />
    </>
  );
}
