import { agentLabel as storeAgentLabel, useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { useEffect, useMemo, useRef, useState } from "react";
import { useFlipList } from "@/lib/motion";
import { useSearchShortcut } from "../../components/keyboard/useSearchShortcut";
import { ChevronRight, Search } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";
import { ApiError } from "../../api/apiError";
import { Checkbox } from "@/components/ui/checkbox";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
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
import { addRepositoryAndImport, closeImportSessions, importAndReport, openInitializeGit, sessionKey } from "../../domain/repositories/importSessions";
import { laneNameOfFolder } from "../../domain/lanes/laneModel";
import { Callout } from "../../components/Callout";
import { EmptyState } from "../../components/EmptyState";
import { formatProblem, t } from "@/i18n";

const importWindowDays = 30;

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

function titleOf(session: SessionImportCandidate): string {
  return session.title ?? session.firstPrompt ?? t("repositories.importSessions.untitled");
}

function folderStatus(folder: SessionImportFolder, repository: Repository | undefined, lane: string | null): string {
  switch (folder.state) {
    case "Registered":
      if (!repository) {
        return t("repositories.importSessions.status.registered");
      }

      return lane ? t("repositories.importSessions.status.repositoryLane", { repository: repository.name, lane }) : repository.name;
    case "GitRepository":
      return t("repositories.importSessions.status.gitRepository");
    case "NotGit":
      return t("repositories.importSessions.status.notGit");
    case "Missing":
      return t("repositories.importSessions.status.missing");
  }
}

function folderView(folder: SessionImportFolder, repositories: Repository[], radar: Record<string, RadarSnapshot>): FolderView {
  const repository = repositories.find((candidate) => candidate.id === folder.repositoryId);
  const lane = repository && folder.state === "Registered" ? laneNameOfFolder(folder.path, repository, radar[repository.id]) : null;
  return { folder, name: folderName(folder.path), status: folderStatus(folder, repository, lane), lane, sessions: folder.sessions.filter((session) => !session.imported) };
}

function matches(view: FolderView, session: SessionImportCandidate, needle: string): boolean {
  return [session.title, session.firstPrompt, session.branch, view.folder.path, view.lane, storeAgentLabel(session.agentId)]
    .some((text) => text?.toLowerCase().includes(needle));
}

function keyOf(session: SessionImportCandidate): SessionImportKey {
  return { agentId: session.agentId, externalSessionId: session.externalSessionId };
}

function isMissing(view: FolderView): boolean {
  return view.folder.state === "Missing";
}

function SessionDetails({ state }: { state: DetailsState | undefined }) {
  if (!state || state.kind === "loading") {
    return (
      <p role="status" className="text-muted-foreground">
        {t("repositories.importSessions.readingTranscript")}
      </p>
    );
  }

  if (state.kind === "failed") {
    return (
      <p role="alert" className="text-destructive">
        {state.message}
      </p>
    );
  }

  const { details } = state;
  const facts: [string, string][] = [
    [t("repositories.importSessions.fact.messages"), details.truncated ? `${details.messageCount}+` : String(details.messageCount)],
    [t("repositories.importSessions.fact.model"), details.model ?? t("repositories.importSessions.unknown")],
    [t("repositories.importSessions.fact.branch"), details.branch ?? t("repositories.importSessions.unknown")],
    [t("repositories.importSessions.fact.folder"), details.cwd ?? t("repositories.importSessions.unknown")],
    [t("repositories.importSessions.fact.transcript"), details.transcriptPath]
  ];
  return (
    <div className="grid gap-2">
      <p className="max-h-40 overflow-y-auto break-words whitespace-pre-wrap text-text">{details.firstPrompt ?? t("repositories.importSessions.noPrompt")}</p>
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
  const agentLabel = useAgentLabel();
  const request = useStore(uiStore).importSessions;
  const liveRepositories = useStore(repositoriesStore);
  const liveRadar = useStore(radarStore);
  const open = request !== null;
  const [scan, setScan] = useState<ScanState>({ kind: "loading" });
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [query, setQuery] = useState("");
  const searchInput = useRef<HTMLInputElement>(null);
  const results = useRef<HTMLDivElement>(null);
  useSearchShortcut(searchInput);
  useFlipList(results, query.trim());
  const [collapsed, setCollapsed] = useState<Set<string>>(new Set());
  const [missingOpen, setMissingOpen] = useState(false);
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
    setMissingOpen(false);
    setExpanded(new Set());
    setDetails({});
    requireClient()
      .scanSessions()
      .then(
        (response) => active && setScan({ kind: "loaded", folders: response.folders }),
        (error: unknown) =>
          active && setScan({ kind: "failed", message: error instanceof ApiError ? formatProblem(error) : t("repositories.importSessions.scanFailed") })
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
    .filter((session) => selected.has(sessionKey(session)))
    .map(keyOf);
  const available = views.filter((view) => !isMissing(view));
  const missing = views.filter(isMissing);
  const sessionCount = available.reduce((total, view) => total + view.sessions.length, 0);
  const missingCount = missing.reduce((total, view) => total + view.sessions.length, 0);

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
            [key]: { kind: "failed", message: error instanceof ApiError ? formatProblem(error) : t("repositories.importSessions.transcriptFailed") }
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
    const keys = view.sessions.filter((session) => selected.has(sessionKey(session))).map(keyOf);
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
          {t("repositories.importSessions.addAndImport")}
        </Button>
      );
    }

    if (view.folder.state === "NotGit") {
      return (
        <Button size="sm" variant="outline" disabled={busy} onClick={() => openInitializeGit(view.folder.path, keys)}>
          {t("repositories.importSessions.initializeGit")}
        </Button>
      );
    }

    return null;
  };

  const sessionRow = (view: FolderView, session: SessionImportCandidate, selectable: boolean) => {
    const key = sessionKey(session);
    const title = titleOf(session);
    const isExpanded = expanded.has(key);
    const where = !selectable ? view.name : view.lane ? t("repositories.importSessions.lane", { lane: view.lane }) : (session.branch ?? null);
    return (
      <li key={key} data-flip-key={key}>
        <div className={cn("grid min-h-8 min-w-0 grid-cols-[20px_14px_minmax(0,1fr)_auto] items-center gap-2 rounded-md px-2 py-1.5 transition-colors duration-fast hover:bg-raised", !selectable && "text-muted-foreground")}>
          <Button
            variant="ghost"
            size="icon-xs"
            aria-expanded={isExpanded}
            aria-label={t(isExpanded ? "repositories.importSessions.hideDetails" : "repositories.importSessions.showDetails", { title })}
            className="size-5 rounded-md"
            onClick={() => toggleDetails(session)}
          >
            <ChevronRight className={cn("size-3.5 transition-transform duration-base", isExpanded && "rotate-90")} aria-hidden="true" />
          </Button>
          {selectable ? (
            <Checkbox
              aria-label={t("repositories.importSessions.select", { title })}
              checked={selected.has(key)}
              onCheckedChange={(checked) => setMany([key], checked === true)}
            />
          ) : (
            <span aria-hidden="true" />
          )}
          <span className="min-w-0 truncate" title={session.firstPrompt ?? title}>
            {title}
          </span>
          <span className="flex min-w-0 items-center gap-2 text-xs whitespace-nowrap text-muted-foreground">
            <span>{agentLabel(session.agentId)}</span>
            {where && (
              <span className="max-w-[180px] truncate font-mono" title={selectable ? where : view.folder.path}>
                {where}
              </span>
            )}
            <span>{relativeTime(session.lastActivityAt)}</span>
          </span>
        </div>
        {isExpanded && (
          <div className="mt-px rounded-md bg-raised/60 py-2 pr-3 pl-[52px] text-sm">
            <SessionDetails state={details[key]} />
          </div>
        )}
      </li>
    );
  };

  return (
    <Dialog open={open} onOpenChange={(next) => !next && closeImportSessions()}>
      <DialogContent className="flex h-[min(85vh,calc(100vh-40px))] w-[min(960px,calc(100vw-64px))] max-w-none flex-col overflow-hidden sm:max-w-none">
        <DialogHeader>
          <DialogTitle>{repositoryName ? t("repositories.importSessions.titleIn", { repository: repositoryName }) : t("repositories.importSessions.title")}</DialogTitle>
          <DialogDescription className="mt-1">
            {t("repositories.importSessions.description", { days: importWindowDays })}
          </DialogDescription>
        </DialogHeader>
        <div className="relative flex-none">
          <Search className="pointer-events-none absolute top-1/2 left-2.5 size-3.5 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
          <Input
            ref={searchInput}
            type="search"
            aria-label={t("repositories.importSessions.searchLabel")}
            placeholder={t("repositories.importSessions.searchPlaceholder")}
            className="pl-8"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
          />
        </div>
        <div ref={results} className="min-h-0 flex-1 overflow-x-hidden overflow-y-auto">
          {scan.kind === "loading" ? (
            <p role="status" className="py-10 text-center text-muted-foreground">
              {t("repositories.importSessions.loading")}
            </p>
          ) : scan.kind === "failed" ? (
            <Callout role="alert" tone="error">
              {scan.message}
            </Callout>
          ) : views.length === 0 ? (
            <EmptyState size="sm" title={query.trim() ? t("repositories.importSessions.noMatch") : t("repositories.importSessions.empty")} />
          ) : (
            <>
              {available.map((view) => {
                const isCollapsed = collapsed.has(view.folder.path);
                const chosen = view.sessions.filter((session) => selected.has(sessionKey(session))).length;
                return (
                  <Collapsible key={view.folder.path} asChild open={!isCollapsed} onOpenChange={() => toggleIn(setCollapsed, view.folder.path)}>
                    <section aria-label={t("repositories.importSessions.folder", { name: view.name })} className="pb-2">
                      <header data-flip-key={`folder/${view.folder.path}`} className="sticky top-0 z-10 flex min-w-0 items-center gap-2 bg-surface px-2 py-2">
                        <CollapsibleTrigger asChild>
                          <Button
                            variant="ghost"
                            size="icon-xs"
                            aria-label={t(isCollapsed ? "repositories.importSessions.expand" : "repositories.importSessions.collapse", { name: view.name })}
                            className="size-5 flex-none rounded-md"
                          >
                            <ChevronRight className={cn("size-3.5 transition-transform duration-base", !isCollapsed && "rotate-90")} aria-hidden="true" />
                          </Button>
                        </CollapsibleTrigger>
                        <Checkbox
                          aria-label={t("repositories.importSessions.selectAllIn", { name: view.name })}
                          checked={view.sessions.length > 0 && chosen === view.sessions.length ? true : chosen > 0 ? "indeterminate" : false}
                          onCheckedChange={(checked) => setMany(view.sessions.map(sessionKey), checked === true)}
                        />
                        <div className="min-w-0 flex-1" title={view.folder.path}>
                          <h3 className="truncate font-medium">
                            {view.name} <span className="font-normal text-muted-foreground">· {view.sessions.length}</span>
                          </h3>
                          <p className="truncate text-xs text-muted-foreground">{view.status}</p>
                        </div>
                        {folderAction(view)}
                      </header>
                      <CollapsibleContent asChild>
                        <ul className="m-0 grid list-none gap-px p-0">{view.sessions.map((session) => sessionRow(view, session, true))}</ul>
                      </CollapsibleContent>
                    </section>
                  </Collapsible>
                );
              })}
              {missing.length > 0 && (
                <Collapsible asChild open={missingOpen} onOpenChange={setMissingOpen}>
                  <section aria-label={t("repositories.importSessions.missing.region")} className="pb-2">
                    <header data-flip-key="folder/missing" className="sticky top-0 z-10 flex min-w-0 items-center gap-2 bg-surface px-2 py-2">
                      <CollapsibleTrigger asChild>
                        <Button
                          variant="ghost"
                          size="icon-xs"
                          aria-label={t(missingOpen ? "repositories.importSessions.missing.collapse" : "repositories.importSessions.missing.expand")}
                          className="size-5 flex-none rounded-md"
                        >
                          <ChevronRight className={cn("size-3.5 transition-transform duration-base", missingOpen && "rotate-90")} aria-hidden="true" />
                        </Button>
                      </CollapsibleTrigger>
                      <div className="min-w-0 flex-1">
                        <h3 className="truncate font-medium text-muted-foreground">
                          {t("repositories.importSessions.missing.title")} <span className="font-normal">· {missingCount}</span>
                        </h3>
                        <p className="truncate text-xs text-muted-foreground">{t("repositories.importSessions.missing.reason")}</p>
                      </div>
                    </header>
                    <CollapsibleContent asChild>
                      <ul className="m-0 grid list-none gap-px p-0">{missing.flatMap((view) => view.sessions.map((session) => sessionRow(view, session, false)))}</ul>
                    </CollapsibleContent>
                  </section>
                </Collapsible>
              )}
            </>
          )}
        </div>
        <DialogFooter divided className="flex-none items-center">
          <span className="mr-auto text-xs text-muted-foreground">
            {scan.kind !== "loaded"
              ? ""
              : sessionCount === 0 && missingCount > 0
                ? t("repositories.importSessions.noneImportable")
                : importable.length === 0 && sessionCount > 0
                  ? t("repositories.importSessions.selectHint", { count: sessionCount })
                  : t("repositories.importSessions.count", { count: sessionCount })}
          </span>
          <Button type="button" variant="ghost" onClick={closeImportSessions}>
            {t("common.cancel")}
          </Button>
          <Button type="button" variant="default" disabled={busy || importable.length === 0} onClick={() => void importSelected()}>
            {t("repositories.importSessions.submit", { count: importable.length })}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
