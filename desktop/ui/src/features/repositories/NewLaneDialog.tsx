import { useEffect, useMemo, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { GitBranch, Pencil, Undo2 } from "lucide-react";
import { toast } from "sonner";
import { propertyChipClass } from "@/components/Chip";
import { CreateDialogField, CreateDialogFooter, CreateDialogHeader, FormError, FormNotes } from "@/components/CreateDialog";
import { RepositorySelect } from "@/components/repositories/RepositorySelect";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Hint } from "@/components/Hint";
import { cn } from "@/lib/utils";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { TaskContract } from "../../api/types/tasks";
import type { Lane } from "../../api/types/radar";
import { ChipSelect } from "../../components/ChipSelect";
import { addRepositoryFromPicker } from "../../domain/repositories/addRepository";
import { navigate } from "../../router/useRoute";
import { createLane, loadRepositoryBranches } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { hostStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { branchSlug, isValidLaneName, normalizeLaneName, taskBranchSlug, uniqueBranch } from "../../domain/lanes/laneName";
import { focusLaneStartPrompt, openLaneToStart } from "../../components/lanes/laneStartPrompt";
import { closeNewLane, lanePrefix, takenBranches } from "../../domain/lanes/newLane";
import { lastLaneRepository, rememberLaneRepository } from "../../domain/lanes/lastLaneRepository";
import { TaskChipRow } from "../../components/tasks/TaskChipRow";
import { isTaskPickerShortcut } from "../../components/tasks/taskPickerShortcut";
import { taskKey } from "../../domain/tasks/taskLabels";
import { branchNameProblem } from "../../domain/tasks/taskInput";
import { followPrefill, taskBranchKey, taskLaneName } from "../../domain/tasks/taskPicker";
import { startTaskLane, taskProblem, tasksStore } from "../../domain/tasks/taskStore";

interface FieldErrors {
  repository?: string;
  laneName?: string;
  branch?: string;
  baseBranch?: string;
  form?: string;
}

const nameInputId = "new-lane-name";
const repositoryNoteId = "new-lane-repository-note";
const branchInputId = "new-lane-branch";
const branchErrorId = "new-lane-branch-error";
const derivedBranchId = "new-lane-derived-branch";

function branchTakenMessage(): string {
  return t("repositories.newLane.branchTaken");
}

function initialLaneName(task: TaskContract | null): string {
  return task ? taskLaneName(task) : "";
}

function derivedLaneBranch(name: string, task: TaskContract | null, taken: ReadonlySet<string>): string {
  const slug = task ? taskBranchSlug(taskBranchKey(task), normalizeLaneName(name)) : branchSlug(name);
  return uniqueBranch(lanePrefix, slug, taken);
}

export function taskKeys(tasks: readonly TaskContract[]): string {
  return tasks.map(taskKey).join(", ");
}

function branchProblemMessage(branch: string, taken: ReadonlySet<string>): string | undefined {
  const problem = branchNameProblem(branch);
  if (problem) {
    return t(problem === "empty" ? "repositories.newLane.branchRequired" : "repositories.newLane.branchInvalid");
  }

  return taken.has(branch.trim()) ? branchTakenMessage() : undefined;
}

const fieldOrder = ["repository", "laneName", "branch"] as const;

function firstFieldError(errors: FieldErrors): FieldErrors {
  const first = fieldOrder.find((field) => errors[field]);
  return first ? { [first]: errors[first] } : {};
}

function duplicateLaneName(lanes: readonly Lane[], name: string): string | null {
  const wanted = normalizeLaneName(name).toLocaleLowerCase();
  if (wanted === "") {
    return null;
  }

  return lanes.find((candidate) => candidate.kind === "Branch" && !candidate.deletionPending && candidate.name.toLocaleLowerCase() === wanted)?.name ?? null;
}

export function NewLaneDialog() {
  const ui = useStore(uiStore);
  const repositories = useStore(repositoriesStore);
  const host = useStore(hostStore);
  const client = host.kind === "connected" ? host.client : null;
  const open = ui.newLane !== null;
  const [repositoryId, setRepositoryId] = useState("");
  const [laneName, setLaneName] = useState("");
  const [laneTouched, setLaneTouched] = useState(false);
  const [customBranch, setCustomBranch] = useState<string | null>(null);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [busy, setBusy] = useState(false);
  const [branches, setBranches] = useState<string[]>([]);
  const [knownBranches, setKnownBranches] = useState<string[]>([]);
  const [baseBranch, setBaseBranch] = useState("");
  const repository = repositories.find((candidate) => candidate.id === repositoryId);
  const tasksById = useStore(tasksStore).byId;
  const radar = useStore(radarStore);
  const [linkedTasks, setLinkedTasks] = useState<TaskContract[]>([]);
  const [prefill, setPrefill] = useState<string | null>(null);
  const [taskPickerOpen, setTaskPickerOpen] = useState(false);
  const focusNameAfterChoice = useRef(false);
  const laneCreated = useRef(false);
  const tasks = linkedTasks.map((linked) => tasksById[linked.id] ?? linked);
  const firstTask = tasks.length > 0 ? tasks[0] : null;
  const taken = useMemo(() => (repositoryId ? takenBranches(repositoryId, knownBranches) : new Set<string>()), [repositoryId, knownBranches, open]);
  const derivedBranch = derivedLaneBranch(laneName, firstTask, taken);
  const editingBranch = customBranch !== null;

  useEffect(() => {
    if (!ui.newLane) {
      return;
    }

    const isKnown = (id: string | null | undefined): id is string => Boolean(id) && repositories.some((candidate) => candidate.id === id);
    const requested = ui.newLane.repositoryId;
    const lastUsed = lastLaneRepository();
    const initialRepository = isKnown(requested) ? requested : isKnown(lastUsed) ? lastUsed : repositories.length === 1 ? repositories[0].id : "";
    setRepositoryId(initialRepository);
    const requestedTask = ui.newLane.taskId ? tasksStore.get().byId[ui.newLane.taskId] : undefined;
    const initialTask = requestedTask && requestedTask.repositoryId === initialRepository ? requestedTask : null;
    const initialName = initialLaneName(initialTask);
    setLinkedTasks(initialTask ? [initialTask] : []);
    setTaskPickerOpen(false);
    setLaneName(initialName);
    setPrefill(initialName);
    setLaneTouched(false);
    setCustomBranch(null);
    setErrors({});
  }, [ui.newLane]);

  useEffect(() => {
    const fallback = repositories.find((candidate) => candidate.id === repositoryId)?.baseBranch ?? "";
    setBaseBranch(fallback);
    setBranches(fallback ? [fallback] : []);
    setKnownBranches([]);
    if (!open || !repositoryId || !client) {
      return;
    }

    let active = true;
    void loadRepositoryBranches(repositoryId).then(
      (result) => {
        if (active) {
          const names = result.branches.filter((candidate) => !candidate.isLane).map((candidate) => candidate.name);
          setBranches([result.baseBranch, ...names.filter((name) => name !== result.baseBranch)]);
          setKnownBranches(result.branches.map((candidate) => candidate.name));
          setBaseBranch(result.baseBranch);
        }
      },
      () => undefined
    );
    return () => {
      active = false;
    };
  }, [open, repositoryId, repositories, client]);

  useEffect(() => {
    if (!open) {
      return;
    }

    const kept = tasks.filter((candidate) => candidate.repositoryId === repositoryId);
    if (kept.length !== tasks.length) {
      setLinkedTasks(kept);
    }
    if (!laneTouched) {
      const name = initialLaneName(kept[0] ?? null);
      setLaneName(name);
      setPrefill(name);
    }
  }, [repositoryId]);

  const chooseTasks = (next: TaskContract[]) => {
    setLinkedTasks(next);
    setErrors((current) => ({ ...current, form: undefined }));
    const auto = initialLaneName(next[0] ?? null);
    const name = followPrefill(laneName, prefill, auto);
    if (name !== laneName || laneName === "") {
      setLaneName(name);
      setPrefill(auto);
      setLaneTouched(false);
      setErrors((current) => ({ ...current, laneName: undefined }));
    }
  };

  const requestClose = () => {
    if (!busy) {
      closeNewLane();
    }
  };
  const setOpen = (next: boolean) => {
    if (!next) {
      requestClose();
    }
  };
  const laneError = laneName.trim() !== "" && !isValidLaneName(laneName) ? t("repositories.newLane.invalidName") : undefined;
  const branchError = errors.branch ?? (customBranch !== null && !busy ? branchProblemMessage(customBranch, taken) : undefined);
  const nameError = errors.laneName ?? laneError;
  const duplicateName = !nameError && repository ? duplicateLaneName(radar[repositoryId]?.lanes ?? [], laneName) : null;

  const reset = () => {
    setLaneName("");
    setLaneTouched(false);
    setCustomBranch(null);
    setLinkedTasks([]);
    closeNewLane();
  };

  const editBranch = () => {
    setCustomBranch(derivedBranch);
    setErrors((current) => ({ ...current, branch: undefined }));
    window.requestAnimationFrame(() => document.getElementById(branchInputId)?.focus());
  };

  const resetBranch = () => {
    setCustomBranch(null);
    setErrors((current) => ({ ...current, branch: undefined }));
    document.getElementById(nameInputId)?.focus();
  };

  const submit = async () => {
    const name = normalizeLaneName(laneName);
    const local: FieldErrors = {
      repository: repositoryId ? undefined : t("repositories.newLane.chooseRepositoryError"),
      laneName: name === "" ? t("repositories.newLane.enterName") : laneError,
      branch: branchError
    };
    if (local.repository || local.laneName || local.branch) {
      setErrors(firstFieldError(local));
      if (local.repository) {
        document.querySelector<HTMLElement>("[data-testid='new-lane-repository']")?.focus();
      } else if (local.laneName) {
        document.getElementById(nameInputId)?.focus();
      } else if (local.branch) {
        document.getElementById(branchInputId)?.focus();
      }
      return;
    }

    const chosenBranch = customBranch?.trim() || null;
    const customBase = baseBranch && baseBranch !== repository?.baseBranch ? baseBranch : null;
    const keys = taskKeys(tasks);
    setBusy(true);
    rememberLaneRepository(repositoryId);
    try {
      if (firstTask) {
        const additional = tasks.slice(1).map((linked) => linked.id);
        let laneId: string;
        try {
          const response = await startTaskLane(firstTask.id, {
            laneName: name,
            ...(chosenBranch && { branchName: chosenBranch }),
            ...(customBase && { baseBranch: customBase }),
            ...(additional.length > 0 && { additionalTaskIds: additional }),
            startAgent: false
          });
          laneId = response.laneId;
        } catch (error) {
          setErrors(taskLaneFailure(error, keys));
          return;
        }
        laneCreated.current = true;
        reset();
        void openLaneToStart(repositoryId, laneId);
      } else {
        const lane = await createLane(repositoryId, { name, ...(chosenBranch && { branch: chosenBranch }), ...(customBase && { baseBranch: customBase }) });
        laneCreated.current = true;
        reset();
        navigate({ name: "lane", repositoryId, laneId: lane.id, view: "chat", path: null });
        focusLaneStartPrompt();
      }
    } catch (error) {
      setErrors(toFieldErrors(error));
    } finally {
      setBusy(false);
    }
  };

  const onFormSubmit = (event: FormEvent) => {
    event.preventDefault();
    void submit();
  };

  const submitWithKeyboard = (event: KeyboardEvent<HTMLFormElement>) => {
    if (event.key === "Enter" && (event.metaKey || event.ctrlKey) && !event.nativeEvent.isComposing) {
      event.preventDefault();
      if (!busy) {
        void submit();
      }
      return;
    }

    if (isTaskPickerShortcut(event) && !event.nativeEvent.isComposing) {
      event.preventDefault();
      if (repositoryId) {
        setTaskPickerOpen((current) => !current);
      }
    }
  };

  const baseLabel = baseBranch || repository?.baseBranch || "main";

  const branchChip = editingBranch ? (
    <span className="flex min-w-0 max-w-full items-center gap-1">
      <Input
        id={branchInputId}
        aria-label={t("repositories.newLane.branch")}
        value={customBranch ?? ""}
        autoComplete="off"
        spellCheck={false}
        aria-invalid={branchError ? true : undefined}
        aria-describedby={branchError ? branchErrorId : undefined}
        className="h-7 min-h-7 w-[260px] max-w-full min-w-0 py-0 font-mono text-[12px]"
        onChange={(event) => {
          setCustomBranch(event.target.value);
          setErrors((current) => ({ ...current, branch: undefined, form: undefined }));
        }}
      />
      <Hint label={t("repositories.newLane.resetBranch", { branch: derivedBranch })}>
        <Button type="button" size="icon-xs" variant="ghost" aria-label={t("repositories.newLane.resetBranch", { branch: derivedBranch })} onClick={resetBranch}>
          <Undo2 aria-hidden="true" />
        </Button>
      </Hint>
    </span>
  ) : (
    <Button
      type="button"
      variant="ghost"
      size="xs"
      aria-label={t("repositories.newLane.editBranch")}
      aria-describedby={derivedBranchId}
      className={cn(propertyChipClass, "max-w-[280px] min-w-0")}
      onClick={editBranch}
    >
      <GitBranch className="text-muted-foreground" aria-hidden="true" />
      <span id={derivedBranchId} className="min-w-0 truncate font-mono text-[11.5px]" data-testid="new-lane-derived-branch">
        {derivedBranch}
      </span>
      <Pencil className="size-3 text-muted-foreground" aria-hidden="true" />
    </Button>
  );

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogContent
        className="gap-3 overflow-x-hidden sm:max-w-[640px] [&>*]:min-w-0"
        onOpenAutoFocus={(event) => {
          const nameInput = document.getElementById(nameInputId);
          if (nameInput) {
            event.preventDefault();
            nameInput.focus();
          }
        }}
        onCloseAutoFocus={(event) => {
          if (laneCreated.current) {
            laneCreated.current = false;
            event.preventDefault();
          }
        }}
      >
        <CreateDialogHeader title={t("repositories.newLane.title")} description={t("repositories.newLane.description")}>
          {repositories.length > 0 && (
            <RepositorySelect
              repositories={repositories}
              value={repositoryId}
              invalid={errors.repository !== undefined}
              describedBy={errors.repository || errors.form ? repositoryNoteId : undefined}
              testId="new-lane-repository"
              onChange={(value) => {
                setRepositoryId(value);
                setErrors((current) => ({ ...current, repository: undefined, laneName: undefined, branch: undefined, baseBranch: undefined }));
                focusNameAfterChoice.current = true;
              }}
              onCloseAutoFocus={(event) => {
                if (focusNameAfterChoice.current) {
                  focusNameAfterChoice.current = false;
                  event.preventDefault();
                  document.getElementById(nameInputId)?.focus();
                }
              }}
            />
          )}
          {repositories.length > 0 && (
            <ChipSelect
              label={t("repositories.newLane.baseBranch")}
              value={baseBranch}
              options={branches.map((candidate) => ({ value: candidate, label: candidate }))}
              placeholder={baseLabel}
              searchLabel={t("repositories.newLane.searchBranches")}
              icon={<GitBranch className="text-muted-foreground" aria-hidden="true" />}
              disabled={!repositoryId}
              invalid={errors.baseBranch !== undefined}
              mono
              testId="new-lane-base"
              side="bottom"
              onChange={(value) => {
                setBaseBranch(value);
                setErrors((current) => ({ ...current, baseBranch: undefined }));
              }}
            />
          )}
        </CreateDialogHeader>
        {repositories.length === 0 ? (
          <p className="text-muted-foreground">
            <Button
              type="button"
              variant="link"
              className="h-auto p-0"
              onClick={() => {
                closeNewLane();
                void addRepositoryFromPicker();
              }}
            >
              {t("repositories.newLane.addRepository")}
            </Button>{" "}
            {t("repositories.newLane.first")}
          </p>
        ) : (
          <form onSubmit={onFormSubmit} onKeyDown={submitWithKeyboard} noValidate className="grid min-w-0 gap-3">
            <CreateDialogField
              id={nameInputId}
              error={nameError}
              note={
                duplicateName && repository ? (
                  <p data-testid="new-lane-duplicate" className="m-0">
                    {t("repositories.newLane.duplicateName", { repository: repository.name, lane: duplicateName })}
                  </p>
                ) : null
              }
            >
              <Input
                aria-label={t("repositories.newLane.name")}
                value={laneName}
                autoComplete="off"
                spellCheck={false}
                maxLength={120}
                placeholder={t("repositories.newLane.namePlaceholder")}
                className="h-10 text-[15px]"
                onChange={(event) => {
                  setLaneTouched(true);
                  setLaneName(event.target.value);
                  setErrors((current) => ({ ...current, laneName: undefined, form: undefined, ...(!editingBranch && { branch: undefined }) }));
                }}
              />
            </CreateDialogField>
            <TaskChipRow
              testId="new-lane-branch-line"
              leading={branchChip}
              label={t("repositories.newLane.tasks")}
              repository={repository}
              tasks={tasks}
              onChange={chooseTasks}
              pickerOpen={taskPickerOpen}
              onPickerOpenChange={setTaskPickerOpen}
              onRemoved={() => document.getElementById(nameInputId)?.focus()}
              side="top"
            />
            <FormNotes>
              {(errors.repository || errors.form) && <FormError id={repositoryNoteId}>{errors.repository ?? errors.form}</FormError>}
              {branchError && <FormError id={branchErrorId}>{branchError}</FormError>}
              {errors.baseBranch && <FormError>{errors.baseBranch}</FormError>}
            </FormNotes>
            <CreateDialogFooter submitLabel={t("repositories.newLane.create")} loadingLabel={t("repositories.newLane.creating")} busy={busy} onCancel={requestClose} />
          </form>
        )}
      </DialogContent>
    </Dialog>
  );
}

function taskLaneFailure(error: unknown, keys: string): FieldErrors {
  const fields = toFieldErrors(error);
  if (fields.laneName || fields.branch || fields.baseBranch) {
    return fields;
  }

  toast.error(t("repositories.newLane.task.failed", { key: keys }), { description: fields.form ?? taskProblem(error, t("tasks.toast.unknown")) });
  return {};
}

function toFieldErrors(error: unknown): FieldErrors {
  if (!(error instanceof ApiError)) {
    return { form: t("repositories.newLane.hostDown") };
  }

  switch (error.errorCode) {
    case "Lane.AlreadyExists":
      return { branch: branchTakenMessage() };
    case "Repository.BaseBranchNotFound":
      return { baseBranch: formatProblem(error) };
    case "Validation.Failed":
      return {
        laneName: error.fieldError("name") ?? error.fieldError("laneName") ?? undefined,
        branch: error.fieldError("branch") ?? error.fieldError("branchName") ?? undefined,
        baseBranch: error.fieldError("baseBranch") ?? undefined,
        form: error.fieldError("laneId") ?? undefined
      };
    default:
      return { form: formatProblem(error) };
  }
}
