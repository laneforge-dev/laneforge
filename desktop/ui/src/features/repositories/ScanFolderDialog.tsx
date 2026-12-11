import { useEffect, useMemo, useState } from "react";
import { FolderSearch, Search } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { ApiError } from "../../api/apiError";
import type { DiscoveredRepository, DiscoverRepositoriesResponse } from "../../api/types/repositories";
import { TriStateCheckbox } from "../../components/TriStateCheckbox";
import { folderName, relativeTime } from "../../lib/format";
import { useStore } from "../../state/createStore";
import { repositoriesStore, requireClient, uiStore } from "../../state/stores";
import { addDiscoveredRepositories, addRepositoriesLabel, closeScanFolder, openScanFolder, pickScanFolder } from "./scanFolder";

type ScanState =
  | { kind: "scanning" }
  | { kind: "cancelled" }
  | { kind: "failed"; message: string }
  | { kind: "loaded"; response: DiscoverRepositoriesResponse };

type Availability = { kind: "selectable" } | { kind: "added" } | { kind: "blocked"; label: string; reason: string };

function availability(repository: DiscoveredRepository, registeredPaths: Set<string>): Availability {
  if (repository.repositoryId || registeredPaths.has(repository.path)) {
    return { kind: "added" };
  }

  if (!repository.baseBranch) {
    return repository.lastCommitAt
      ? { kind: "blocked", label: "No base branch", reason: "No branch to use as the base branch was found." }
      : { kind: "blocked", label: "No commits", reason: "Commit something first: a lane needs a base branch with commits." };
  }

  return { kind: "selectable" };
}

function matches(repository: DiscoveredRepository, needle: string): boolean {
  return [repository.name, repository.relativePath, repository.branch].some((text) => text?.toLowerCase().includes(needle));
}

export function ScanFolderDialog() {
  const request = useStore(uiStore).scanFolder;
  const repositories = useStore(repositoriesStore);
  const path = request?.path ?? null;
  const [scan, setScan] = useState<ScanState>({ kind: "scanning" });
  const [attempt, setAttempt] = useState(0);
  const [controller, setController] = useState<AbortController | null>(null);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [query, setQuery] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!path) {
      return;
    }

    const abort = new AbortController();
    setController(abort);
    setScan({ kind: "scanning" });
    setSelected(new Set());
    setQuery("");
    requireClient()
      .discoverRepositories(path, abort.signal)
      .then(
        (response) => !abort.signal.aborted && setScan({ kind: "loaded", response }),
        (error: unknown) =>
          !abort.signal.aborted &&
          setScan({ kind: "failed", message: error instanceof ApiError ? error.message : "The folder could not be scanned." })
      );
    return () => abort.abort();
  }, [path, attempt]);

  const cancelScan = () => {
    controller?.abort();
    setScan({ kind: "cancelled" });
  };

  const chooseAnother = async () => {
    const next = await pickScanFolder();
    if (next) {
      openScanFolder(next);
      setAttempt((current) => current + 1);
    }
  };

  const registeredPaths = useMemo(() => new Set(repositories.map((repository) => repository.path)), [repositories]);
  const found = scan.kind === "loaded" ? scan.response.repositories : [];
  const needle = query.trim().toLowerCase();
  const visible = needle ? found.filter((repository) => matches(repository, needle)) : found;
  const selectable = visible.filter((repository) => availability(repository, registeredPaths).kind === "selectable");
  const chosenVisible = selectable.filter((repository) => selected.has(repository.path)).length;
  const toAdd = found.filter(
    (repository) => selected.has(repository.path) && availability(repository, registeredPaths).kind === "selectable"
  );
  const addedCount = found.filter((repository) => availability(repository, registeredPaths).kind === "added").length;

  const setMany = (paths: string[], checked: boolean) =>
    setSelected((current) => {
      const next = new Set(current);
      for (const candidate of paths) {
        if (checked) {
          next.add(candidate);
        } else {
          next.delete(candidate);
        }
      }

      return next;
    });

  const addSelected = async () => {
    setBusy(true);
    try {
      const result = await addDiscoveredRepositories(toAdd);
      setMany(result.added.map((repository) => repository.path), false);
    } finally {
      setBusy(false);
    }
  };

  const folderLabel = path ? folderName(path) : "";
  const maxDepth = scan.kind === "loaded" ? scan.response.maxDepth : 3;

  return (
    <Dialog open={path !== null} onOpenChange={(next) => !next && closeScanFolder()}>
      <DialogContent className="flex h-[min(85vh,calc(100vh-40px))] w-[min(960px,calc(100vw-64px))] max-w-none flex-col overflow-hidden sm:max-w-none">
        <DialogHeader>
          <DialogTitle>Scan a folder for repositories</DialogTitle>
          <DialogDescription className="mt-1">
            Git repositories up to {maxDepth} levels inside <span className="font-mono text-text">{path}</span>. Hidden folders,{" "}
            <span className="font-mono">node_modules</span> and linked worktrees are skipped.
          </DialogDescription>
        </DialogHeader>
        <div className="flex flex-none items-center gap-2">
          <div className="relative min-w-0 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-2.5 size-3.5 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
            <Input
              type="search"
              aria-label="Search repositories"
              placeholder="Search by name, path or branch"
              className="pl-8"
              value={query}
              disabled={scan.kind !== "loaded"}
              onChange={(event) => setQuery(event.target.value)}
            />
          </div>
          <Button type="button" variant="outline" disabled={busy} onClick={() => void chooseAnother()}>
            <FolderSearch aria-hidden="true" />
            Choose another folder…
          </Button>
        </div>
        <div className="min-h-0 flex-1 overflow-x-hidden overflow-y-auto rounded-[var(--r-md)] border border-line">
          {scan.kind === "scanning" ? (
            <div className="flex flex-col items-center gap-3 py-10 text-center">
              <p role="status" className="text-muted-foreground">
                Scanning {folderLabel}…
              </p>
              <Button type="button" variant="outline" size="sm" onClick={cancelScan}>
                Cancel scan
              </Button>
            </div>
          ) : scan.kind === "cancelled" ? (
            <div className="flex flex-col items-center gap-3 py-10 text-center">
              <p role="status" className="text-muted-foreground">
                Scan cancelled.
              </p>
              <Button type="button" variant="outline" size="sm" onClick={() => setAttempt((current) => current + 1)}>
                Scan again
              </Button>
            </div>
          ) : scan.kind === "failed" ? (
            <p role="alert" className="py-10 text-center text-warn">
              {scan.message}
            </p>
          ) : visible.length === 0 ? (
            <p className="py-10 text-center text-muted-foreground">
              {needle ? "No repositories match your search." : `No Git repositories found in ${folderLabel}.`}
            </p>
          ) : (
            <section aria-label={`Repositories in ${folderLabel}`}>
              <header className="sticky top-0 z-10 flex min-w-0 items-center gap-2 border-b border-line bg-raised px-3 py-2">
                <TriStateCheckbox
                  aria-label="Select all repositories"
                  checked={selectable.length > 0 && chosenVisible === selectable.length}
                  indeterminate={chosenVisible > 0 && chosenVisible < selectable.length}
                  disabled={busy || selectable.length === 0}
                  onChange={(event) => setMany(selectable.map((repository) => repository.path), event.target.checked)}
                />
                <h3 className="min-w-0 flex-1 truncate font-semibold" title={path ?? undefined}>
                  {folderLabel} <span className="font-normal text-muted-foreground">· {visible.length}</span>
                </h3>
              </header>
              <ul className="m-0 list-none p-0">
                {visible.map((repository) => {
                  const state = availability(repository, registeredPaths);
                  return (
                    <li key={repository.path} className="border-t border-line first:border-t-0">
                      <label
                        className="grid min-w-0 cursor-pointer grid-cols-[14px_minmax(0,1fr)_auto] items-center gap-3 px-3 py-1.5 hover:bg-raised has-[:disabled]:cursor-default"
                        title={state.kind === "blocked" ? state.reason : repository.path}
                      >
                        <input
                          type="checkbox"
                          aria-label={`Select ${repository.name}`}
                          className="size-3.5 accent-[var(--accent)]"
                          checked={state.kind === "added" || selected.has(repository.path)}
                          disabled={busy || state.kind !== "selectable"}
                          onChange={(event) => setMany([repository.path], event.target.checked)}
                        />
                        <span className="flex min-w-0 items-baseline gap-2">
                          <span className="truncate font-medium">{repository.name}</span>
                          {repository.relativePath !== repository.name && (
                            <span className="truncate font-mono text-xs text-muted-foreground">{repository.relativePath}</span>
                          )}
                        </span>
                        <span className="flex min-w-0 items-center gap-2 text-xs whitespace-nowrap text-muted-foreground">
                          <span className="max-w-[180px] truncate font-mono" title={repository.branch ?? "Detached HEAD"}>
                            {repository.branch ?? "detached"}
                          </span>
                          <span>{repository.lastCommitAt ? relativeTime(repository.lastCommitAt) : "no commits"}</span>
                          {state.kind === "added" && <span className="text-text">Added</span>}
                          {state.kind === "blocked" && <span className="text-warn">{state.label}</span>}
                        </span>
                      </label>
                    </li>
                  );
                })}
              </ul>
            </section>
          )}
        </div>
        <DialogFooter className="flex-none items-center">
          <span className="mr-auto text-xs text-muted-foreground">
            {scan.kind === "loaded"
              ? `${found.length} ${found.length === 1 ? "repository" : "repositories"}${addedCount > 0 ? ` · ${addedCount} already added` : ""}`
              : ""}
          </span>
          <Button type="button" variant="ghost" onClick={closeScanFolder}>
            Cancel
          </Button>
          <Button type="button" disabled={busy || toAdd.length === 0} onClick={() => void addSelected()}>
            {addRepositoriesLabel(toAdd.length)}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
