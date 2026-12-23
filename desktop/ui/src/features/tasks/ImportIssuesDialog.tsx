import { useEffect, useState } from "react";
import { toast } from "sonner";
import { Callout } from "@/components/Callout";
import { EmptyState } from "@/components/EmptyState";
import { Field } from "@/components/Field";
import { ReasonHint } from "@/components/IconAction";
import { listRowClass } from "@/components/listRow";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { GitHubIssue } from "../../api/types/tasks";
import { importIssues, loadIssueRepositories, loadIssues, taskProblem, useIssueRepositories } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { TaskPrefixPicker } from "./TaskPrefixPicker";
import { Mono } from "./taskParts";
import { suggestedPrefix } from "../../domain/tasks/taskInput";

interface ImportIssuesDialogProps {
  open: boolean;
  repositoryId: string | null;
  onClose: () => void;
}

type IssuesState = { kind: "idle" } | { kind: "loading" } | { kind: "loaded"; issues: GitHubIssue[] } | { kind: "error"; message: string };

export function ImportIssuesDialog({ open, repositoryId: requested, onClose }: ImportIssuesDialogProps) {
  const allRepositories = useStore(repositoriesStore);
  const withRemote = useIssueRepositories();
  const [checking, setChecking] = useState(true);
  const repositories = withRemote === null ? (checking ? [] : allRepositories) : allRepositories.filter((candidate) => withRemote.has(candidate.id));
  const [repositoryId, setRepositoryId] = useState("");
  const [issues, setIssues] = useState<IssuesState>({ kind: "idle" });
  const [selected, setSelected] = useState<number[]>([]);
  const [busy, setBusy] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const repository = repositories.find((candidate) => candidate.id === repositoryId);
  const needsPrefix = repository !== undefined && !repository.taskPrefix;
  const requestedWithoutRemote = requested !== null && withRemote !== null && !withRemote.has(requested);

  useEffect(() => {
    if (!open) {
      return;
    }

    let active = true;
    setChecking(true);
    void loadIssueRepositories().finally(() => active && setChecking(false));
    return () => {
      active = false;
    };
  }, [open]);

  useEffect(() => {
    if (open) {
      setRepositoryId(requested ?? (repositories.length === 1 ? repositories[0].id : ""));
      setSelected([]);
    }
  }, [open, requested, repositories.length === 1 ? repositories[0].id : null]);

  useEffect(() => {
    if (!open || !repository) {
      setIssues({ kind: "idle" });
      return;
    }

    let active = true;
    setIssues({ kind: "loading" });
    setSelected([]);
    loadIssues(repositoryId).then(
      (loaded) => active && setIssues({ kind: "loaded", issues: loaded }),
      (error: unknown) => active && setIssues({ kind: "error", message: taskProblem(error, t("tasks.import.loadFailed")) })
    );
    return () => {
      active = false;
    };
  }, [open, repository?.id, attempt]);

  const available = issues.kind === "loaded" ? issues.issues.filter((issue) => !issue.imported) : [];
  const importBlockedReason = needsPrefix ? t("tasks.import.prefixMissing") : selected.length > 0 ? null : available.length > 0 ? t("tasks.import.noneSelected") : t("tasks.import.noneAvailable");

  const submit = async () => {
    if (!repository || selected.length === 0) {
      return;
    }

    setBusy(true);
    try {
      const tasks = await importIssues(repository.id, selected);
      toast.success(t("tasks.import.done", { count: tasks.length }), { description: repository.name });
      onClose();
    } catch (error) {
      toast.error(t("tasks.import.failed"), { description: taskProblem(error, t("tasks.toast.unknown")) });
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(next) => !next && !busy && onClose()}>
      <DialogContent className="sm:max-w-[640px]">
        <DialogHeader>
          <DialogTitle>{t("tasks.import.title")}</DialogTitle>
          <DialogDescription>{t("tasks.import.description")}</DialogDescription>
        </DialogHeader>
        {requestedWithoutRemote && <p className="text-[12.5px] text-muted-foreground">{t("tasks.import.noRemote")}</p>}
        {!requested && withRemote !== null && repositories.length === 0 && <p className="text-[12.5px] text-muted-foreground">{t("tasks.import.noRemotes")}</p>}
        {!requested && (withRemote === null || repositories.length > 0) && (
          <Field id="import-repository" label={t("tasks.field.repository")}>
            <Select value={repositoryId || undefined} onValueChange={setRepositoryId} disabled={withRemote === null && checking}>
              <SelectTrigger id="import-repository">
                <SelectValue placeholder={t("tasks.new.chooseRepository")} />
              </SelectTrigger>
              <SelectContent>
                {repositories.map((candidate) => (
                  <SelectItem key={candidate.id} value={candidate.id}>
                    {candidate.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>
        )}
        {issues.kind === "loading" && (
          <div role="status" aria-label={t("tasks.import.loading")} className="grid gap-2">
            <Skeleton className="h-9" />
            <Skeleton className="h-9" />
            <Skeleton className="h-9" />
          </div>
        )}
        {issues.kind === "error" && (
          <Callout
            role="alert"
            tone="error"
            title={issues.message}
            action={
              <Button size="xs" onClick={() => setAttempt((current) => current + 1)}>
                {t("tasks.retry")}
              </Button>
            }
          />
        )}
        {issues.kind === "loaded" && issues.issues.length === 0 && <EmptyState size="sm" title={t("tasks.import.empty")} />}
        {issues.kind === "loaded" && issues.issues.length > 0 && (
          <ul aria-label={t("tasks.import.listLabel")} className="-mx-2 grid max-h-80 overflow-auto">
            {issues.issues.map((issue) => (
              <li key={issue.nodeId}>
                <label className={cn(listRowClass, "grid min-h-10 cursor-pointer grid-cols-[16px_56px_minmax(0,1fr)_auto] gap-3 text-[12.5px]")}>
                  <Checkbox
                    checked={issue.imported || selected.includes(issue.number)}
                    disabled={issue.imported}
                    aria-label={t("tasks.import.select", { number: issue.number })}
                    onCheckedChange={(checked) => setSelected((current) => (checked === true ? [...current, issue.number] : current.filter((number) => number !== issue.number)))}
                  />
                  <Mono className="text-muted-foreground">{t("tasks.issueNumber", { number: issue.number })}</Mono>
                  <span className="truncate">{issue.title}</span>
                  <span className="flex items-center gap-1">
                    {issue.imported ? (
                      <Badge variant="secondary">{t("tasks.import.imported")}</Badge>
                    ) : (
                      issue.labels.slice(0, 2).map((label) => (
                        <Badge key={label} variant="secondary" className="max-w-32 font-normal" title={label}>
                          <span className="min-w-0 truncate leading-normal">{label}</span>
                        </Badge>
                      ))
                    )}
                  </span>
                </label>
              </li>
            ))}
          </ul>
        )}
        {repository && needsPrefix && (
          <p className="flex items-center gap-2 text-[12px] text-muted-foreground">
            {t("tasks.new.prefixRequired", { repository: repository.name, example: `${suggestedPrefix(repository.name)}-1` })}
            <TaskPrefixPicker repository={repository} className="min-h-7 px-2" />
          </p>
        )}
        <DialogFooter className="items-center">
          {available.length > 0 && (
            <Button
              type="button"
              size="sm"
              variant="ghost"
              className="mr-auto"
              onClick={() => setSelected(selected.length === available.length ? [] : available.map((issue) => issue.number))}
            >
              {selected.length === available.length ? t("tasks.import.selectNone") : t("tasks.import.selectAll")}
            </Button>
          )}
          <Button type="button" variant="ghost" onClick={onClose} disabled={busy}>
            {t("common.cancel")}
          </Button>
          <ReasonHint label={t("tasks.import.submit", { count: selected.length })} reason={importBlockedReason}>
            <Button type="button" variant="default" loading={busy} disabled={importBlockedReason !== null} onClick={() => void submit()}>
              {t("tasks.import.submit", { count: selected.length })}
            </Button>
          </ReasonHint>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
