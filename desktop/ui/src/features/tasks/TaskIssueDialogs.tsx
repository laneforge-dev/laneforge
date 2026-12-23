import { useEffect, useRef, useState, type ReactNode, type SyntheticEvent } from "react";
import { useSearchShortcut } from "@/components/keyboard/useSearchShortcut";
import { useFlipList } from "@/lib/motion";
import { toast } from "sonner";
import { EmptyState } from "@/components/EmptyState";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { SearchFieldFrame, searchInputClass } from "@/components/SearchField";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";
import type { GitHubIssue, TaskContract } from "../../api/types/tasks";
import { taskKey } from "../../domain/tasks/taskLabels";
import { linkIssue, loadIssues, refreshFromIssue, taskProblem } from "../../domain/tasks/taskStore";
import { Mono } from "./taskParts";

function stop(event: SyntheticEvent) {
  event.stopPropagation();
}

export function Contained({ children }: { children: ReactNode }) {
  return (
    <span className="contents" onClick={stop} onContextMenu={stop} onDoubleClick={stop} onPointerDown={stop}>
      {children}
    </span>
  );
}

function issueNumberIn(query: string): number | null {
  const match = /^#?(\d{1,9})$/.exec(query.trim());
  return match ? Number(match[1]) : null;
}

type IssuesState = { kind: "loading" } | { kind: "loaded"; issues: GitHubIssue[] } | { kind: "error"; message: string };

interface LinkIssueDialogProps {
  task: TaskContract;
  open: boolean;
  onClose: () => void;
}

export function LinkIssueDialog({ task, open, onClose }: LinkIssueDialogProps) {
  const [query, setQuery] = useState("");
  const searchInput = useRef<HTMLInputElement>(null);
  const results = useRef<HTMLDivElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(results, query.trim());
  const [issues, setIssues] = useState<IssuesState>({ kind: "loading" });
  const [busy, setBusy] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const key = taskKey(task);
  const needle = query.trim().toLowerCase();
  const number = issueNumberIn(query);
  const matches =
    issues.kind === "loaded"
      ? issues.issues.filter((issue) => !issue.imported && (issue.title.toLowerCase().includes(needle) || String(issue.number).includes(needle.replace(/^#/, ""))))
      : [];

  useEffect(() => {
    if (!open) {
      return;
    }

    let active = true;
    setQuery("");
    setError(null);
    setIssues({ kind: "loading" });
    loadIssues(task.repositoryId).then(
      (loaded) => active && setIssues({ kind: "loaded", issues: loaded }),
      (problem: unknown) => active && setIssues({ kind: "error", message: taskProblem(problem, t("tasks.import.loadFailed")) })
    );
    return () => {
      active = false;
    };
  }, [open, task.repositoryId]);

  const link = async (issueNumber: number) => {
    setBusy(issueNumber);
    setError(null);
    try {
      await linkIssue(task.id, issueNumber);
      onClose();
    } catch (problem) {
      setError(taskProblem(problem, t("tasks.toast.unknown")));
    } finally {
      setBusy(null);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(next) => !next && busy === null && onClose()}>
      <DialogContent className="sm:max-w-[520px]">
        <DialogHeader>
          <DialogTitle>{t("tasks.linkIssue.title", { key })}</DialogTitle>
          <DialogDescription>{t("tasks.linkIssue.description")}</DialogDescription>
        </DialogHeader>
        <SearchFieldFrame className="w-full">
          <Input
            autoFocus
            ref={searchInput}
            aria-label={t("tasks.linkIssue.search")}
            placeholder={t("tasks.linkIssue.search")}
            value={query}
            className={`${searchInputClass} min-h-0 p-0`}
            onChange={(event) => setQuery(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === "Enter" && number !== null) {
                event.preventDefault();
                void link(number);
              }
            }}
          />
        </SearchFieldFrame>
        <div ref={results} role="list" aria-label={t("tasks.linkIssue.listLabel")} className="grid max-h-72 gap-0.5 overflow-auto">
          {issues.kind === "loading" && (
            <div role="status" aria-label={t("tasks.import.loading")} className="grid gap-2">
              <Skeleton className="h-8" />
              <Skeleton className="h-8" />
            </div>
          )}
          {issues.kind === "error" && <p className="px-2 py-1.5 text-[12.5px] text-muted-foreground">{issues.message}</p>}
          {issues.kind === "loaded" && matches.length === 0 && <EmptyState size="sm" title={t("tasks.linkIssue.empty")} />}
          {matches.map((issue) => (
            <Button key={issue.nodeId} data-flip-key={issue.nodeId} role="listitem" size="sm" variant="ghost" className="justify-start text-text" loading={busy === issue.number} disabled={busy !== null} onClick={() => void link(issue.number)}>
              <Mono className="text-muted-foreground">{t("tasks.issueNumber", { number: issue.number })}</Mono>
              <span className="truncate">{issue.title}</span>
            </Button>
          ))}
          {number !== null && !matches.some((issue) => issue.number === number) && (
            <Button size="sm" variant="ghost" className="justify-start" loading={busy === number} disabled={busy !== null} onClick={() => void link(number)}>
              {t("tasks.linkIssue.byNumber", { number })}
            </Button>
          )}
        </div>
        {error && (
          <p role="alert" className="text-[12px] text-destructive">
            {error}
          </p>
        )}
      </DialogContent>
    </Dialog>
  );
}

interface RefreshIssueDialogProps {
  task: TaskContract;
  open: boolean;
  onClose: () => void;
}

export function RefreshIssueDialog({ task, open, onClose }: RefreshIssueDialogProps) {
  const key = taskKey(task);
  const number = task.issue?.number ?? 0;
  return (
    <ConfirmDialog
      open={open}
      title={t("tasks.refreshIssue.title", { key, number })}
      body={t("tasks.refreshIssue.body")}
      confirmLabel={t("tasks.refreshIssue.confirm")}
      onCancel={onClose}
      onConfirm={() => {
        onClose();
        void refreshFromIssue(task.id)
          .then((result) => result && toast.success(t("tasks.toast.refreshed", { key })))
          .catch((problem: unknown) => toast.error(taskProblem(problem, t("tasks.toast.unknown"))));
      }}
    />
  );
}
