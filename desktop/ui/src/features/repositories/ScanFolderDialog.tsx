import { useEffect, useMemo, useRef, useState } from "react";
import { useFlipList } from "@/lib/motion";
import { useSearchShortcut } from "../../components/keyboard/useSearchShortcut";
import { FolderSearch, Search } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { ApiError } from "../../api/apiError";
import type { DiscoveredRepository, DiscoverRepositoriesResponse } from "../../api/types/repositories";
import { Checkbox } from "@/components/ui/checkbox";
import { folderName, relativeTime } from "../../lib/format";
import { useStore } from "../../state/createStore";
import { repositoriesStore, requireClient, uiStore } from "../../state/stores";
import { addDiscoveredRepositories, closeScanFolder, openScanFolder, pickScanFolder } from "../../domain/repositories/scanFolder";
import { Callout } from "../../components/Callout";
import { EmptyState } from "../../components/EmptyState";
import { Hint } from "../../components/Hint";
import { formatProblem, t } from "@/i18n";

const skippedModulesFolder = "node_modules";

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
      ? { kind: "blocked", label: t("repositories.scanFolder.noBaseBranch"), reason: t("repositories.scanFolder.noBaseBranchReason") }
      : { kind: "blocked", label: t("repositories.scanFolder.noCommits"), reason: t("repositories.scanFolder.noCommitsReason") };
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
  const searchInput = useRef<HTMLInputElement>(null);
  const content = useRef<HTMLDivElement>(null);
  const results = useRef<HTMLDivElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(results, query.trim());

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
        (response) => {
          if (abort.signal.aborted) {
            return;
          }
          const known = new Set(repositoriesStore.get().map((repository) => repository.path));
          setSelected(new Set(response.repositories.filter((repository) => availability(repository, known).kind === "selectable").map((repository) => repository.path)));
          setScan({ kind: "loaded", response });
        },
        (error: unknown) =>
          !abort.signal.aborted &&
          setScan({ kind: "failed", message: error instanceof ApiError ? formatProblem(error) : t("repositories.scanFolder.scanFailed") })
      );
    return () => abort.abort();
  }, [path, attempt]);

  useEffect(() => {
    if (scan.kind === "loaded" && content.current?.contains(document.activeElement)) {
      const active = document.activeElement;
      if (active === content.current || active === document.body) {
        searchInput.current?.focus();
      }
    }
  }, [scan.kind]);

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
      <DialogContent
        ref={content}
        tabIndex={-1}
        onOpenAutoFocus={(event) => {
          event.preventDefault();
          if (scan.kind === "loaded") {
            searchInput.current?.focus();
          } else {
            content.current?.focus();
          }
        }}
        className="flex h-[min(85vh,calc(100vh-40px))] w-[min(960px,calc(100vw-64px))] max-w-none flex-col overflow-hidden sm:max-w-none">
        <DialogHeader>
          <DialogTitle>{t("repositories.scan.pickerTitle")}</DialogTitle>
          <DialogDescription className="mt-1">
            {t("repositories.scanFolder.descriptionDepth", { count: maxDepth })} <span className="font-mono text-text">{path}</span>
            {t("repositories.scanFolder.descriptionHidden")} <span className="font-mono">{skippedModulesFolder}</span>{" "}
            {t("repositories.scanFolder.descriptionSkipped")}
          </DialogDescription>
        </DialogHeader>
        <div className="flex flex-none items-center gap-2">
          <div className="relative min-w-0 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-2.5 size-3.5 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
            <Input
              ref={searchInput}
              type="search"
              aria-label={t("repositories.scanFolder.searchLabel")}
              placeholder={t("repositories.scanFolder.searchPlaceholder")}
              className="pl-8"
              value={query}
              disabled={scan.kind !== "loaded"}
              onChange={(event) => setQuery(event.target.value)}
            />
          </div>
          <Button type="button" variant="outline" disabled={busy} onClick={() => void chooseAnother()}>
            <FolderSearch aria-hidden="true" />
            {t("repositories.scanFolder.chooseAnother")}
          </Button>
        </div>
        <div ref={results} className="min-h-0 flex-1 overflow-x-hidden overflow-y-auto">
          {scan.kind === "scanning" ? (
            <div className="flex flex-col items-center gap-3 py-10 text-center">
              <p role="status" className="text-muted-foreground">
                {t("repositories.scanFolder.scanning", { folder: folderLabel })}
              </p>
              <Button type="button" variant="outline" size="sm" onClick={cancelScan}>
                {t("repositories.scanFolder.cancelScan")}
              </Button>
            </div>
          ) : scan.kind === "cancelled" ? (
            <div className="flex flex-col items-center gap-3 py-10 text-center">
              <p role="status" className="text-muted-foreground">
                {t("repositories.scanFolder.cancelled")}
              </p>
              <Button type="button" variant="outline" size="sm" onClick={() => setAttempt((current) => current + 1)}>
                {t("repositories.scanFolder.scanAgain")}
              </Button>
            </div>
          ) : scan.kind === "failed" ? (
            <Callout role="alert" tone="error">
              {scan.message}
            </Callout>
          ) : visible.length === 0 ? (
            <EmptyState size="sm" title={needle ? t("repositories.scanFolder.noMatch") : t("repositories.scanFolder.empty", { folder: folderLabel })} />
          ) : (
            <section aria-label={t("repositories.scanFolder.listLabel", { folder: folderLabel })}>
              <header className="sticky top-0 z-10 flex min-w-0 items-center gap-2 bg-surface px-2 py-2">
                <Checkbox
                  aria-label={t("repositories.scanFolder.selectAll")}
                  checked={
                    selectable.length > 0 && chosenVisible === selectable.length
                      ? true
                      : chosenVisible > 0
                        ? "indeterminate"
                        : false
                  }
                  disabled={busy || selectable.length === 0}
                  onCheckedChange={(checked) => setMany(selectable.map((repository) => repository.path), checked === true)}
                />
                <h3 className="min-w-0 flex-1 truncate font-medium">
                  {folderLabel} <span className="font-normal text-muted-foreground">· {visible.length}</span>
                </h3>
              </header>
              <ul className="m-0 grid list-none gap-px p-0">
                {visible.map((repository) => {
                  const state = availability(repository, registeredPaths);
                  return (
                    <li key={repository.path} data-flip-key={repository.path}>
                      <Hint label={state.kind === "blocked" ? state.reason : repository.path}>
                      <label className="grid min-h-8 min-w-0 cursor-pointer grid-cols-[14px_minmax(0,1fr)_auto] items-center gap-3 rounded-md px-2 py-1.5 transition-colors duration-fast hover:bg-raised has-[:disabled]:cursor-default">
                        <Checkbox
                          aria-label={t("repositories.scanFolder.select", { name: repository.name })}
                          checked={state.kind === "added" || selected.has(repository.path)}
                          disabled={busy || state.kind !== "selectable"}
                          onCheckedChange={(checked) => setMany([repository.path], checked === true)}
                        />
                        <span className="flex min-w-0 items-baseline gap-2">
                          <span className="truncate font-medium">{repository.name}</span>
                          {repository.relativePath !== repository.name && (
                            <span className="truncate font-mono text-xs text-muted-foreground">{repository.relativePath}</span>
                          )}
                        </span>
                        <span className="flex min-w-0 items-center gap-2 text-xs whitespace-nowrap text-muted-foreground">
                          <span className="max-w-[180px] truncate font-mono">
                            {repository.branch ?? t("repositories.scanFolder.detached")}
                          </span>
                          <span>{repository.lastCommitAt ? relativeTime(repository.lastCommitAt) : t("repositories.scanFolder.noCommitsYet")}</span>
                          {state.kind === "added" && <span className="text-text">{t("repositories.scanFolder.added")}</span>}
                          {state.kind === "blocked" && <span className="text-muted-foreground">{state.label}</span>}
                        </span>
                      </label>
                      </Hint>
                    </li>
                  );
                })}
              </ul>
            </section>
          )}
        </div>
        <DialogFooter divided className="flex-none items-center">
          <span className="mr-auto text-xs text-muted-foreground">
            {scan.kind === "loaded"
              ? [
                  t("repositories.scanFolder.count", { count: found.length }),
                  ...(addedCount > 0 ? [t("repositories.scanFolder.alreadyAdded", { count: addedCount })] : [])
                ].join(" · ")
              : ""}
          </span>
          <Button type="button" variant="ghost" onClick={closeScanFolder}>
            {t("common.cancel")}
          </Button>
          <Button type="button" variant="default" disabled={busy || toAdd.length === 0} onClick={() => void addSelected()}>
            {t("repositories.scanFolder.add", { count: toAdd.length })}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
