import { agentLabel } from "../agentCatalog/agentCatalogStore";
import { useEffect, useMemo, useState } from "react";
import { ChevronRight, Search } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";
import { ApiError } from "../../api/apiError";
import { TriStateCheckbox } from "../../components/TriStateCheckbox";
import type { Repository } from "../../api/types/repositories";
import type { RadarSnapshot } from "../../api/types/radar";
import type {
  SessionImportCandidate,
  SessionImportDetails,
  SessionImportFolder,
  SessionImportKey
} from "../../api/types/sessionImports";
import { folderName, relativeTime } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { radarStore, repositoriesStore, requireClient, uiStore } from "../../state/stores";
import { addRepositoryAndImport, closeImportSessions, importAndReport, openInitializeGit, sessionKey } from "./importSessions";
import { laneNameOfFolder } from "./laneModel";

type ScanState =
  | { kind: "loading" }
  | { kind: "failed"; message: string }
  | { kind: "loaded"; folders: SessionImportFolder[] };

type DetailsState = { kind: "loading" } | { kind: "failed"; message: string } | { kind: "loaded"; details: SessionImportDetails };

interface FolderView {
  folder: SessionImportFolder;
  name: string;
  status: string;
  lane: string | null;
  sessions: SessionImportCandidate[];
}

const untitled = "Untitled session";

function titleOf(session: SessionImportCandidate): string {
  return session.title ?? session.firstPrompt ?? untitled;
}

function folderStatus(folder: SessionImportFolder, repository: Repository | undefined, lane: string | null): string {
  switch (folder.state) {
    case "Registered":
      return repository ? `${repository.name}${lane ? ` · lane ${lane}` : ""}` : "Registered repository";
    case "GitRepository":
      return "Git repository, not added yet";
    case "NotGit":
      return "Not a Git repository";
    case "Missing":
      return "Folder no longer exists";
  }
}

function folderView(folder: SessionImportFolder, repositories: Repository[], radar: Record<string, RadarSnapshot>): FolderView {
  const repository = repositories.find((candidate) => candidate.id === folder.repositoryId);
  const lane = repository && folder.state === "Registered" ? laneNameOfFolder(folder.path, repository, radar[repository.id]) : null;
  return { folder, name: folderName(folder.path), status: folderStatus(folder, repository, lane), lane, sessions: folder.sessions };
}

function matches(view: FolderView, session: SessionImportCandidate, needle: string): boolean {
  return [session.title, session.firstPrompt, session.branch, view.folder.path, view.lane, agentLabel(session.agentId)]
    .some((text) => text?.toLowerCase().includes(needle));
}

function keyOf(session: SessionImportCandidate): SessionImportKey {
  return { agentId: session.agentId, externalSessionId: session.externalSessionId };
}

function isSelectable(view: FolderView, session: SessionImportCandidate): boolean {
  return !session.imported && view.folder.state !== "Missing";
}

function SessionDetails({ state }: { state: DetailsState | undefined }) {
  if (!state || state.kind === "loading") {
    return (
      <p role="status" className="text-muted-foreground">
        Reading the transcript…
      </p>
    );
  }

  if (state.kind === "failed") {
    return (
      <p role="alert" className="text-warn">
        {state.message}
      </p>
    );
  }

  const { details } = state;
  const facts: [string, string][] = [
    ["Messages", details.truncated ? `${details.messageCount}+` : String(details.messageCount)],
    ["Model", details.model ?? "Unknown"],
    ["Branch", details.branch ?? "Unknown"],
    ["Folder", details.cwd ?? "Unknown"],
    ["Transcript", details.transcriptPath]
  ];
  return (
    <div className="grid gap-2">
      <p className="max-h-40 overflow-y-auto break-words whitespace-pre-wrap text-text">{details.firstPrompt ?? "No prompt yet."}</p>
      <dl className="grid grid-cols-[max-content_minmax(0,1fr)] gap-x-3 gap-y-0.5 text-xs">
        {facts.map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="text-muted-foreground">{label}</dt>
            <dd className="truncate font-mono" title={value}>
              {value}
            </dd>
          </div>
        ))}
      </dl>
    </div>
  );
}

export function ImportSessionsDialog() {
  const request = useStore(uiStore).importSessions;
  const liveRepositories = useStore(repositoriesStore);
  const liveRadar = useStore(radarStore);
  const open = request !== null;
  const [scan, setScan] = useState<ScanState>({ kind: "loading" });
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [query, setQuery] = useState("");
  const [collapsed, setCollapsed] = useState<Set<string>>(new Set());
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [details, setDetails] = useState<Record<string, DetailsState>>({});
  const [busySnapshot, setBusySnapshot] = useState<{ repositories: typeof liveRepositories; radar: typeof liveRadar } | null>(null);
  const busy = busySnapshot !== null;
  const repositories = busySnapshot?.repositories ?? liveRepositories;
  const radar = busySnapshot?.radar ?? liveRadar;
  const setBusy = (next: boolean) => setBusySnapshot(next ? { repositories: liveRepositories, radar: liveRadar } : null);

  useEffect(() => {
    if (!open) {
      return;
    }

    let active = true;
    setScan({ kind: "loading" });
    setSelected(new Set());
    setQuery("");
    setCollapsed(new Set());
    setExpanded(new Set());
    setDetails({});
    requireClient()
      .scanSessions()
      .then(
        (response) => active && setScan({ kind: "loaded", folders: response.folders }),
        (error: unknown) =>
          active && setScan({ kind: "failed", message: error instanceof ApiError ? error.message : "Sessions could not be scanned." })
      );
    return () => {
      active = false;
    };
  }, [open]);

  const views = useMemo(() => {
    if (scan.kind !== "loaded") {
      return [];
    }

    const needle = query.trim().toLowerCase();
    return scan.folders
      .filter((folder) => !request?.repositoryId || folder.repositoryId === request.repositoryId)
      .map((folder) => folderView(folder, repositories, radar))
      .map((view) => (needle ? { ...view, sessions: view.sessions.filter((session) => matches(view, session, needle)) } : view))
      .filter((view) => view.sessions.length > 0);
  }, [scan, request?.repositoryId, repositories, radar, query]);

  const repositoryName = repositories.find((candidate) => candidate.id === request?.repositoryId)?.name;
  const importable = views
    .filter((view) => view.folder.state === "Registered")
    .flatMap((view) => view.sessions)
    .filter((session) => !session.imported && selected.has(sessionKey(session)))
    .map(keyOf);
  const sessionCount = views.reduce((total, view) => total + view.sessions.length, 0);

  const setMany = (keys: string[], checked: boolean) =>
    setSelected((current) => {
      const next = new Set(current);
      for (const key of keys) {
        if (checked) {
          next.add(key);
        } else {
          next.delete(key);
        }
      }

      return next;
    });

  const toggleIn = (setter: typeof setCollapsed, key: string) =>
    setter((current) => {
      const next = new Set(current);
      if (!next.delete(key)) {
        next.add(key);
      }

      return next;
    });

  const toggleDetails = (session: SessionImportCandidate) => {
    const key = sessionKey(session);
    toggleIn(setExpanded, key);
    if (details[key] && details[key].kind !== "failed") {
      return;
    }

    setDetails((current) => ({ ...current, [key]: { kind: "loading" } }));
    requireClient()
      .getSessionImportDetails(keyOf(session))
      .then(
        (loaded) => setDetails((current) => ({ ...current, [key]: { kind: "loaded", details: loaded } })),
        (error: unknown) =>
          setDetails((current) => ({
            ...current,
            [key]: { kind: "failed", message: error instanceof ApiError ? error.message : "The transcript could not be read." }
          }))
      );
  };

  const importSelected = async () => {
    setBusy(true);
    try {
      const result = await importAndReport(importable);
      if (result && result.imported.length > 0) {
        closeImportSessions();
        navigate({ name: "session", id: result.imported[0].id });
      }
    } finally {
      setBusy(false);
    }
  };

  const folderAction = (view: FolderView) => {
    const keys = view.sessions.filter((session) => !session.imported && selected.has(sessionKey(session))).map(keyOf);
    if (view.folder.state === "GitRepository") {
      return (
        <Button
          size="sm"
          variant="outline"
          disabled={busy || keys.length === 0}
          onClick={() => {
            setBusy(true);
            void addRepositoryAndImport(view.folder.repositoryPath ?? view.folder.path, keys).finally(() => setBusy(false));
          }}
        >
          Add repository and import
        </Button>
      );
    }

    if (view.folder.state === "NotGit") {
      return (
        <Button size="sm" variant="outline" disabled={busy} onClick={() => openInitializeGit(view.folder.path, keys)}>
          Initialize Git here…
        </Button>
      );
    }

    return null;
  };

  return (
    <Dialog open={open} onOpenChange={(next) => !next && closeImportSessions()}>
      <DialogContent className="flex h-[min(85vh,calc(100vh-40px))] w-[min(960px,calc(100vw-64px))] max-w-none flex-col overflow-hidden sm:max-w-none">
        <DialogHeader>
          <DialogTitle>{repositoryName ? `Import sessions into ${repositoryName}` : "Import sessions"}</DialogTitle>
          <DialogDescription className="mt-1">
            Claude Code and Codex sessions of the last 30 days that ran outside Laneforge. An imported session joins the branch lane of
            its worktree, or the read-only main lane for the main checkout.
          </DialogDescription>
        </DialogHeader>
        <div className="relative flex-none">
          <Search className="pointer-events-none absolute top-1/2 left-2.5 size-3.5 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
          <Input
            type="search"
            aria-label="Search sessions"
            placeholder="Search by title, prompt, folder or branch"
            className="pl-8"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
          />
        </div>
        <div className="min-h-0 flex-1 overflow-x-hidden overflow-y-auto rounded-[var(--r-md)] border border-line">
          {scan.kind === "loading" ? (
            <p role="status" className="py-10 text-center text-muted-foreground">
              Looking for sessions…
            </p>
          ) : scan.kind === "failed" ? (
            <p role="alert" className="py-10 text-center text-warn">
              {scan.message}
            </p>
          ) : views.length === 0 ? (
            <p className="py-10 text-center text-muted-foreground">{query.trim() ? "No sessions match your search." : "No sessions found."}</p>
          ) : (
            views.map((view) => {
              const isCollapsed = collapsed.has(view.folder.path);
              const selectable = view.sessions.filter((session) => isSelectable(view, session));
              const chosen = selectable.filter((session) => selected.has(sessionKey(session))).length;
              return (
                <section key={view.folder.path} aria-label={`Folder ${view.name}`} className="border-b border-line last:border-b-0">
                  <header className="sticky top-0 z-10 flex min-w-0 items-center gap-2 border-b border-line bg-raised px-3 py-2">
                    <button
                      type="button"
                      aria-expanded={!isCollapsed}
                      aria-label={`${isCollapsed ? "Expand" : "Collapse"} ${view.name}`}
                      className="grid size-5 flex-none cursor-pointer place-items-center rounded text-muted-foreground hover:text-text"
                      onClick={() => toggleIn(setCollapsed, view.folder.path)}
                    >
                      <ChevronRight className={cn("size-3.5 transition-transform", !isCollapsed && "rotate-90")} aria-hidden="true" />
                    </button>
                    <TriStateCheckbox
                      aria-label={`Select all in ${view.name}`}
                      checked={selectable.length > 0 && chosen === selectable.length}
                      indeterminate={chosen > 0 && chosen < selectable.length}
                      disabled={selectable.length === 0}
                      onChange={(event) => setMany(selectable.map(sessionKey), event.target.checked)}
                    />
                    <div className="min-w-0 flex-1" title={view.folder.path}>
                      <h3 className="truncate font-semibold">
                        {view.name} <span className="font-normal text-muted-foreground">· {view.sessions.length}</span>
                      </h3>
                      <p className="truncate text-xs text-muted-foreground">{view.status}</p>
                    </div>
                    {folderAction(view)}
                  </header>
                  {!isCollapsed && (
                    <ul className="m-0 list-none p-0">
                      {view.sessions.map((session) => {
                        const key = sessionKey(session);
                        const title = titleOf(session);
                        const isExpanded = expanded.has(key);
                        const where = view.lane ? `lane ${view.lane}` : (session.branch ?? null);
                        return (
                          <li key={key} className="border-t border-line first:border-t-0">
                            <div className="grid min-w-0 grid-cols-[20px_14px_minmax(0,1fr)_auto] items-center gap-2 px-3 py-1.5 hover:bg-raised">
                              <button
                                type="button"
                                aria-expanded={isExpanded}
                                aria-label={`${isExpanded ? "Hide" : "Show"} details for ${title}`}
                                className="grid size-5 cursor-pointer place-items-center rounded text-muted-foreground hover:text-text"
                                onClick={() => toggleDetails(session)}
                              >
                                <ChevronRight className={cn("size-3.5 transition-transform", isExpanded && "rotate-90")} aria-hidden="true" />
                              </button>
                              <input
                                type="checkbox"
                                aria-label={`Select ${title}`}
                                className="size-3.5 accent-[var(--accent)]"
                                checked={session.imported || selected.has(key)}
                                disabled={!isSelectable(view, session)}
                                onChange={(event) => setMany([key], event.target.checked)}
                              />
                              <span className="min-w-0 truncate" title={session.firstPrompt ?? title}>
                                {title}
                              </span>
                              <span className="flex min-w-0 items-center gap-2 text-xs whitespace-nowrap text-muted-foreground">
                                <span>{agentLabel(session.agentId)}</span>
                                {where && (
                                  <span className="max-w-[180px] truncate font-mono" title={where}>
                                    {where}
                                  </span>
                                )}
                                <span>{relativeTime(session.lastActivityAt)}</span>
                                {session.imported && <span className="text-text">Imported</span>}
                              </span>
                            </div>
                            {isExpanded && (
                              <div className="border-t border-line bg-raised py-2 pr-3 pl-[52px] text-sm">
                                <SessionDetails state={details[key]} />
                              </div>
                            )}
                          </li>
                        );
                      })}
                    </ul>
                  )}
                </section>
              );
            })
          )}
        </div>
        <DialogFooter className="flex-none items-center">
          <span className="mr-auto text-xs text-muted-foreground">
            {scan.kind === "loaded" ? `${sessionCount} ${sessionCount === 1 ? "session" : "sessions"}` : ""}
          </span>
          <Button type="button" variant="ghost" onClick={closeImportSessions}>
            Cancel
          </Button>
          <Button type="button" disabled={busy || importable.length === 0} onClick={() => void importSelected()}>
            {importable.length === 1 ? "Import 1 session" : `Import ${importable.length} sessions`}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
