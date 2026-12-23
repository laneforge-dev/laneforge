import { useEffect, useState, type FormEvent, type KeyboardEvent } from "react";
import { GitBranch } from "lucide-react";
import { Chip } from "@/components/Chip";
import { ChipSelect } from "@/components/ChipSelect";
import { CreateDialogField, CreateDialogFooter, CreateDialogHeader, FormError, FormNotes, PropertyRow } from "@/components/CreateDialog";
import { RepositorySelect } from "@/components/repositories/RepositorySelect";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { TaskContract } from "../../api/types/tasks";
import { branchNameProblem, suggestedBranchName } from "../../domain/tasks/taskInput";
import { taskKey } from "../../domain/tasks/taskLabels";
import { startTaskLane, taskProblem } from "../../domain/tasks/taskStore";
import { openLaneToStart } from "../../components/lanes/laneStartPrompt";
import { loadRepositoryBranches } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";

interface StartLaneDialogProps {
  task: TaskContract | null;
  onClose: () => void;
}

interface Errors {
  branchName?: string;
  baseBranch?: string;
  form?: string;
}

const branchInputId = "start-lane-branch";

function toErrors(error: unknown): Errors {
  if (error instanceof ApiError) {
    const branch = error.fieldError("branchName");
    if (branch) {
      return { branchName: branch };
    }

    const base = error.fieldError("baseBranch");
    if (base) {
      return { baseBranch: base };
    }
  }

  return { form: taskProblem(error, t("tasks.startLane.failed")) };
}

function isSubmitKey(event: KeyboardEvent): boolean {
  return event.key === "Enter" && (event.metaKey || event.ctrlKey) && !event.nativeEvent.isComposing;
}

export function StartLaneDialog({ task, onClose }: StartLaneDialogProps) {
  const repositories = useStore(repositoriesStore);
  const [branchName, setBranchName] = useState("");
  const [touched, setTouched] = useState(false);
  const [errors, setErrors] = useState<Errors>({});
  const [busy, setBusy] = useState(false);
  const [branches, setBranches] = useState<string[]>([]);
  const [baseBranch, setBaseBranch] = useState("");
  const open = task !== null;
  const repositoryId = task?.repositoryId ?? "";
  const repository = repositories.find((candidate) => candidate.id === repositoryId);

  useEffect(() => {
    if (open) {
      setBranchName(task ? suggestedBranchName(taskKey(task), task.title) : "");
      setTouched(false);
      setErrors({});
    }
  }, [open, task?.id]);

  useEffect(() => {
    const fallback = repository?.baseBranch ?? "";
    setBaseBranch(fallback);
    setBranches(fallback ? [fallback] : []);
    if (!open || !repositoryId) {
      return;
    }

    let active = true;
    void loadRepositoryBranches(repositoryId).then(
      (result) => {
        if (active) {
          const names = result.branches.filter((candidate) => !candidate.isLane).map((candidate) => candidate.name);
          setBranches([result.baseBranch, ...names.filter((name) => name !== result.baseBranch)]);
          setBaseBranch(result.baseBranch);
        }
      },
      () => undefined
    );
    return () => {
      active = false;
    };
  }, [open, repositoryId, repository?.baseBranch]);

  if (!task) {
    return null;
  }

  const key = taskKey(task);
  const problem = branchNameProblem(branchName);
  const branchError = errors.branchName ?? (touched && problem ? t(problem === "empty" ? "tasks.startLane.branchRequired" : "tasks.startLane.branchInvalid") : undefined);
  const baseLabel = baseBranch || repository?.baseBranch || "main";

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    setTouched(true);
    if (problem || busy) {
      return;
    }

    const customBase = baseBranch && baseBranch !== repository?.baseBranch ? baseBranch : null;
    setBusy(true);
    try {
      const response = await startTaskLane(task.id, { branchName: branchName.trim(), ...(customBase && { baseBranch: customBase }), startAgent: false });
      onClose();
      void openLaneToStart(task.repositoryId, response.laneId);
    } catch (error) {
      setErrors(toErrors(error));
    } finally {
      setBusy(false);
    }
  };

  const submitWithKeyboard = (event: KeyboardEvent<HTMLFormElement>) => {
    if (isSubmitKey(event)) {
      event.preventDefault();
      void submit();
    }
  };

  return (
    <Dialog open={open} onOpenChange={(next) => !next && !busy && onClose()}>
      <DialogContent className="gap-3 overflow-x-hidden sm:max-w-[560px] [&>*]:min-w-0">
        <CreateDialogHeader title={t("tasks.startLane.title")} description={t("tasks.startLane.description", { key })}>
          {repository && <RepositorySelect repositories={[repository]} value={repository.id} disabled onChange={() => undefined} />}
          {repository && (
            <ChipSelect
              label={t("tasks.startLane.baseBranch")}
              value={baseBranch}
              options={branches.map((candidate) => ({ value: candidate, label: candidate }))}
              placeholder={baseLabel}
              searchLabel={t("tasks.startLane.searchBranches")}
              icon={<GitBranch className="text-muted-foreground" aria-hidden="true" />}
              invalid={errors.baseBranch !== undefined}
              mono
              testId="start-lane-base"
              side="bottom"
              onChange={(value) => {
                setBaseBranch(value);
                setErrors((current) => ({ ...current, baseBranch: undefined, form: undefined }));
              }}
            />
          )}
        </CreateDialogHeader>
        <form onSubmit={(event) => void submit(event)} onKeyDown={submitWithKeyboard} noValidate className="grid min-w-0 gap-3">
          <CreateDialogField id={branchInputId} error={branchError}>
            <Input
              aria-label={t("tasks.startLane.branch")}
              autoFocus
              autoComplete="off"
              spellCheck={false}
              className="h-10 font-mono text-[14px]"
              value={branchName}
              placeholder={t("tasks.startLane.branchPlaceholder")}
              onChange={(event) => {
                setBranchName(event.target.value);
                setTouched(true);
                setErrors((current) => ({ ...current, branchName: undefined, form: undefined }));
              }}
              onBlur={() => setTouched(true)}
            />
          </CreateDialogField>
          <PropertyRow>
            <ul aria-label={t("tasks.startLane.tasks")} className="m-0 flex min-w-0 list-none flex-wrap items-center gap-1.5 p-0">
              <li data-testid="task-chip" title={task.title} className="flex min-w-0 max-w-[320px]">
                <Chip code={key} className="h-7">
                  {task.title}
                </Chip>
              </li>
            </ul>
          </PropertyRow>
          <FormNotes>
            {errors.baseBranch && <FormError>{errors.baseBranch}</FormError>}
            {errors.form && <FormError>{errors.form}</FormError>}
          </FormNotes>
          <CreateDialogFooter submitLabel={t("tasks.startLane.submit")} busy={busy} onCancel={onClose} />
        </form>
      </DialogContent>
    </Dialog>
  );
}
