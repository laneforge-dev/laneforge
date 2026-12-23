import { Command } from "cmdk";
import { Hint } from "../Hint";
import { EmptyState } from "../EmptyState";
import { commandRowClass } from "../listRow";
import {
  ArrowLeft,
  Code,
  Copy,
  Download,
  FolderGit2,
  FolderPlus,
  FolderSearch,
  Gauge,
  GitBranch,
  GitCommitHorizontal,
  GitMerge,
  House,
  Kanban,
  Keyboard,
  Maximize2,
  Moon,
  PanelLeft,
  Search,
  Settings,
  SquareCheck,
  SquarePlus,
  Square,
  type LucideIcon
} from "lucide-react";
import { useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { Kbd } from "@/components/ui/kbd";
import { formatProblem, t, type MessageKey } from "@/i18n";
import { SearchFieldFrame, searchInputClass } from "../SearchField";
import { KeyCombo } from "../keyboard/KeyCombo";
import { ConfirmDialog } from "../ConfirmDialog";
import { LaneStatusMark } from "../lanes/LaneStatusMark";
import { commandKeys } from "../keyboard/shortcutKeys";
import type { AppCommandId } from "../../app/appCommands";
import { runMenuCommand } from "../../app/menuCommands";
import { useStore, useStoreSelector } from "../../state/createStore";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { navigate, useRoute } from "../../router/useRoute";
import { laneRoute } from "../../router/route";
import { allRepositoryLanes, currentRun, laneStatusLabel, type LaneEntry } from "../../domain/lanes/laneModel";
import { laneConflictMark } from "../../domain/lanes/laneNeedsYou";
import { openInEditor } from "../../domain/laneGit/laneGitActions";
import { copyBranchName } from "../../domain/radar/laneRowActions";
import { openNewTask } from "../../domain/tasks/newTask";
import { useTasks } from "../../domain/tasks/taskStore";
import { taskKey } from "../../domain/tasks/taskLabels";
import type { AgentSession } from "../../api/types/agents";
import { stopAgent } from "../../state/actions";
import { ApiError } from "../../api/apiError";

type LauncherPage = "root" | "lanes";

type LauncherGroup = "create" | "lane" | "search" | "goTo" | "view" | "help" | "repositories" | "lanes" | "tasks";

interface LauncherItem {
  id: string;
  group: LauncherGroup;
  label: string;
  icon?: LucideIcon;
  leading?: ReactNode;
  hint?: string;
  keys?: string[];
  sequence?: boolean;
  keywords?: string;
  exactKey?: string;
  run: () => void;
  keepOpen?: boolean;
}

const groupTitles: Record<LauncherGroup, MessageKey> = {
  create: "command.group.create",
  lane: "command.group.lane",
  search: "command.group.search",
  goTo: "command.group.goTo",
  view: "command.group.view",
  help: "command.group.help",
  repositories: "command.repositories",
  lanes: "command.lanes",
  tasks: "command.tasks"
};

const rootGroups: LauncherGroup[] = ["lane", "create", "search", "goTo", "view", "help"];
const searchGroups: LauncherGroup[] = ["lane", "create", "goTo", "tasks", "lanes", "repositories", "view", "help", "search"];

const recentStorageKey = "laneforge-launcher-recent";
const recentLimit = 4;
const commandRan = { current: false };

const itemClass = `${commandRowClass} min-h-9 cursor-pointer gap-2.5 px-2.5 py-1.5 [&_svg]:size-4 [&_svg]:shrink-0 [&_svg]:text-muted-foreground`;
const groupClass =
  "[&_[cmdk-group-heading]]:px-2.5 [&_[cmdk-group-heading]]:pt-3 [&_[cmdk-group-heading]]:pb-1 [&_[cmdk-group-heading]]:text-[11px] [&_[cmdk-group-heading]]:font-medium [&_[cmdk-group-heading]]:text-muted-foreground";

function readRecent(): string[] {
  try {
    const stored: unknown = JSON.parse(window.localStorage.getItem(recentStorageKey) ?? "[]");
    return Array.isArray(stored) ? stored.filter((id): id is string => typeof id === "string") : [];
  } catch {
    return [];
  }
}

function writeRecent(ids: string[]) {
  try {
    window.localStorage.setItem(recentStorageKey, JSON.stringify(ids));
  } catch {
    return;
  }
}

function setOpen(open: boolean) {
  uiStore.set((current) => ({ ...current, commandMenuOpen: open }));
}

export function launcherScore(label: string, value: string, search: string, exactKey?: string): number {
  const words = search.toLowerCase().split(/\s+/).filter(Boolean);
  const haystack = `${value} ${label}`.toLowerCase();
  if (!words.every((word) => haystack.includes(word))) {
    return 0;
  }

  const title = label.toLowerCase();
  const needle = words.join(" ");
  if (title === needle || exactKey?.toLowerCase() === needle) {
    return 1;
  }

  if (title.startsWith(needle)) {
    return 0.8;
  }

  return words.every((word) => title.includes(word)) ? 0.6 : 0.3;
}

function itemValue(item: LauncherItem): string {
  return `${item.label} ${item.keywords ?? ""} ${item.id}`;
}

function rankGroups(groups: LauncherGroup[], items: LauncherItem[], query: string): LauncherGroup[] {
  const best = new Map(
    groups.map((group) => [
      group,
      Math.max(0, ...items.filter((item) => item.group === group).map((item) => launcherScore(item.label, itemValue(item), query, item.exactKey)))
    ])
  );
  return [...groups].sort((left, right) => (best.get(right) ?? 0) - (best.get(left) ?? 0));
}

function commandItem(id: AppCommandId, group: LauncherGroup, labelKey: MessageKey, icon: LucideIcon, keywords?: string): LauncherItem {
  const binding = commandKeys(id);
  return { id, group, label: t(labelKey), icon, keys: binding?.keys, sequence: binding?.sequence, keywords, run: () => runMenuCommand(id) };
}

function endableRun(lane: LaneEntry): AgentSession | null {
  const run = currentRun(lane, new Set());
  return run && !lane.isMain && run.kind === "Managed" && (run.isLive || run.status === "Resumable") ? run : null;
}

function laneItems(lane: LaneEntry, endSession: (run: AgentSession) => void): LauncherItem[] {
  const run = endableRun(lane);
  const keywords = `lane ${lane.name}`;
  return [
    ...(lane.isMain ? [] : [commandItem("commit-lane", "lane", "command.commitLane", GitCommitHorizontal, `${keywords} commit save`)]),
    ...(lane.isMain ? [] : [commandItem("ship-lane", "lane", "command.shipLane", GitMerge, `${keywords} merge ship pull request`)]),
    ...(run ? [{ id: "end-session", group: "lane" as const, label: t("agent.session.end"), icon: Square, keywords: `${keywords} stop end session agent`, run: () => endSession(run) }] : []),
    { ...commandItem("open-lane-in-editor", "lane", "command.openLaneInEditor", Code, `${keywords} editor code`), run: () => void openInEditor(lane.repositoryId, lane.id) },
    ...(lane.isMain || !lane.branch
      ? []
      : [{ id: "copy-branch", group: "lane" as const, label: t("radar.lanes.menu.copyBranch"), icon: Copy, keywords: `${keywords} copy branch ${lane.branch}`, run: () => void copyBranchName(lane.branch) }])
  ];
}

function useLauncherItems(openLanes: () => void, endSession: (run: AgentSession) => void): LauncherItem[] {
  const agents = useStore(agentsStore);
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const inputs = useStore(pendingInputsStore);
  const tasks = useTasks().byId;
  const route = useRoute();
  const onOverlapPage = route.name === "repositories" && route.repositoryId !== null && route.tab === "overlap";
  const onDiffPage = (route.name === "lane" && route.view === "diff") || route.name === "revision";
  const openLane = route.name === "lane" ? { repositoryId: route.repositoryId, laneId: route.laneId } : null;

  return useMemo(() => {
    const groups = allRepositoryLanes(repositories, radar, Object.values(agents), new Set(inputs.map((input) => input.sessionId)));
    const lanes = groups.flatMap((group) => group.lanes).filter((lane) => !lane.archived);
    const current = openLane
      ? groups.flatMap((group) => [...group.lanes, ...(group.mainLane ? [group.mainLane] : [])]).find((lane) => lane.repositoryId === openLane.repositoryId && lane.id === openLane.laneId)
      : undefined;

    return [
      commandItem("new-lane", "create", "command.newLane", GitBranch),
      commandItem("add-repository", "create", "command.addRepository", FolderPlus),
      commandItem("scan-folder", "create", "command.scanFolder", FolderSearch),
      commandItem("import-sessions", "create", "command.importSessions", Download),
      {
        id: "new-task",
        group: "create",
        label: t("command.newTask"),
        icon: SquarePlus,
        keywords: "task issue todo backlog",
        run: () => openNewTask({ repositoryId: openLane?.repositoryId ?? null, status: "backlog" })
      },
      ...(current ? laneItems(current, endSession) : []),
      {
        id: "search-lanes",
        group: "search",
        label: t("command.searchLanes"),
        icon: Search,
        hint: t("command.laneCount", { count: lanes.length }),
        keepOpen: true,
        run: openLanes
      },
      commandItem("home", "goTo", "rail.home", House, "cockpit needs you inbox"),
      commandItem("tasks", "goTo", "rail.tasks", Kanban, "board backlog"),
      commandItem("repositories", "goTo", "rail.repositories", FolderGit2, "radar"),
      commandItem("limits", "goTo", "command.showLimits", Gauge, "usage rate limits quota tokens costs"),
      commandItem("settings", "goTo", "command.openSettings", Settings, "preferences"),
      commandItem("toggle-theme", "view", "command.toggleTheme", Moon, "theme appearance dark light"),
      commandItem("toggle-sidebar", "view", "command.toggleSidebar", PanelLeft, "main sidebar rail show hide"),
      commandItem("toggle-pane", "view", "command.togglePane", PanelLeft, "page sidebar tree sections strip show hide"),
      ...(onOverlapPage ? [commandItem("toggle-overlap-nav", "view", "command.toggleOverlapNav", PanelLeft, "overlap sidebar pages strip show hide")] : []),
      ...(onDiffPage ? [commandItem("expand-diff", "view", "command.expandDiff", Maximize2, "diff full screen large side by side unified")] : []),
      { ...commandItem("shortcuts", "help", "shortcuts.title", Keyboard, "keybinds hotkeys cheatsheet"), keys: ["?"], sequence: false },
      ...repositories.map<LauncherItem>((repository) => ({
        id: `repository:${repository.id}`,
        group: "repositories",
        label: repository.name,
        icon: FolderGit2,
        keywords: "repository radar",
        run: () => navigate({ name: "repositories", repositoryId: repository.id })
      })),
      ...lanes.map<LauncherItem>((lane) => ({
        id: `lane:${lane.repositoryId}/${lane.id}`,
        group: "lanes",
        label: lane.name,
        leading: <LaneStatusMark lane={lane} />,
        hint: `${lane.repositoryName} · ${laneConflictMark(lane) ?? laneStatusLabel(lane.status)}`,
        keywords: `lane ${lane.branch ?? ""} ${lane.repositoryName}`,
        run: () => navigate(laneRoute(lane.repositoryId, lane.id))
      })),
      ...Object.values(tasks)
        .filter((task) => !task.archivedAt && !task.deletedAt)
        .map<LauncherItem>((task) => ({
          id: `task:${task.id}`,
          group: "tasks",
          label: `${taskKey(task)} ${task.title}`,
          icon: task.status === "done" ? SquareCheck : Square,
          hint: repositories.find((repository) => repository.id === task.repositoryId)?.name,
          keywords: "task",
          exactKey: taskKey(task),
          run: () => navigate({ name: "task", taskId: task.id })
        }))
    ];
  }, [agents, repositories, radar, inputs, tasks, openLanes, endSession, openLane?.repositoryId, openLane?.laneId, onOverlapPage, onDiffPage]);
}

interface LauncherBodyProps {
  query: string;
  onQueryChange: (query: string) => void;
  onEndSession: (run: AgentSession) => void;
}

function LauncherBody({ query, onQueryChange: setQuery, onEndSession }: LauncherBodyProps) {
  const [page, setPage] = useState<LauncherPage>("root");
  const [recent, setRecent] = useState(readRecent);
  const input = useRef<HTMLInputElement>(null);
  const openLanes = useMemo(
    () => () => {
      setPage("lanes");
      setQuery("");
    },
    []
  );
  const items = useLauncherItems(openLanes, onEndSession);

  useEffect(() => {
    input.current?.focus();
  }, [page]);

  const select = (item: LauncherItem) => {
    if (item.keepOpen) {
      item.run();
      return;
    }

    const next = [item.id, ...recent.filter((id) => id !== item.id)].slice(0, recentLimit);
    setRecent(next);
    writeRecent(next);
    commandRan.current = true;
    setOpen(false);
    item.run();
  };

  const backToRoot = () => {
    setPage("root");
    setQuery("");
  };

  const searching = query.trim().length > 0;
  const groups: LauncherGroup[] = page === "lanes" ? ["lanes"] : searching ? rankGroups(searchGroups, items, query) : rootGroups;
  const byId = new Map(items.map((item) => [item.id, item]));
  const recentItems = recent.map((id) => byId.get(id)).filter((item): item is LauncherItem => item !== undefined);
  const showsRecent = page === "root" && !searching && recentItems.length > 0;
  const inRecent = new Set(showsRecent ? recentItems.map((item) => item.id) : []);

  const renderItem = (item: LauncherItem, prefix = "") => {
    const Icon = item.icon;
    return (
      <Command.Item
        key={prefix + item.id}
        value={`${prefix}${itemValue(item)}`}
        keywords={item.exactKey ? [item.label, item.exactKey] : [item.label]}
        onSelect={() => select(item)}
        className={itemClass}
      >
        {item.leading ? <span className="flex size-4 shrink-0 items-center justify-center">{item.leading}</span> : Icon && <Icon aria-hidden="true" />}
        <span className="min-w-0 truncate">{item.label}</span>
        {item.hint && <small className="ml-auto max-w-[45%] shrink-0 truncate text-[11.5px] text-muted-foreground">{item.hint}</small>}
        {item.keys && <KeyCombo keys={item.keys} sequence={item.sequence} className={item.hint ? "ml-2" : "ml-auto"} />}
      </Command.Item>
    );
  };

  return (
    <Command
      key={page}
      label={t("command.title")}
      loop
      vimBindings={false}
      className="flex min-h-0 flex-col"
      filter={(value, search, keywords) => launcherScore(keywords?.[0] ?? "", value, search, keywords?.[1])}
    >
      <div className="flex flex-none items-center gap-2 px-3 py-2.5">
        {page !== "root" && (
          <Hint label={t("command.backToAll")}>
            <Button type="button" size="icon-xs" variant="ghost" aria-label={t("command.backToAll")} onClick={backToRoot}>
              <ArrowLeft aria-hidden="true" />
            </Button>
          </Hint>
        )}
        <SearchFieldFrame className="w-full border-transparent bg-transparent shadow-none">
          <Command.Input
            ref={input}
            value={query}
            onValueChange={setQuery}
            onKeyDown={(event) => {
              if (event.key === "Backspace" && query === "" && page !== "root") {
                backToRoot();
              }
            }}
            className={searchInputClass}
            placeholder={page === "lanes" ? t("command.lanesPlaceholder") : t("command.placeholder")}
          />
        </SearchFieldFrame>
      </div>
      <div role="status" className="min-h-0 overflow-y-auto">
        <Command.Empty>
          <EmptyState size="sm" title={t("command.empty", { query })} className="[overflow-wrap:anywhere]" />
        </Command.Empty>
      </div>
      <Command.List className="max-h-[440px] min-h-0 overflow-y-auto px-1.5 pb-1.5">
        {showsRecent && (
          <Command.Group heading={t("command.group.recent")} className={groupClass}>
            {recentItems.map((item) => renderItem(item, "recent:"))}
          </Command.Group>
        )}
        {groups.map((group) => {
          const groupItems = items.filter((item) => item.group === group && !inRecent.has(item.id));
          return groupItems.length === 0 ? null : (
            <Command.Group key={group} heading={t(groupTitles[group])} className={groupClass}>
              {groupItems.map((item) => renderItem(item))}
            </Command.Group>
          );
        })}
      </Command.List>
      <div className="flex flex-none items-center gap-3 px-3 py-2 text-[11px] text-muted-foreground">
        <span className="flex items-center gap-1">
          <Kbd>↑</Kbd>
          <Kbd>↓</Kbd>
          {t("command.footer.move")}
        </span>
        <span className="flex items-center gap-1">
          <Kbd>↵</Kbd>
          {t("command.footer.open")}
        </span>
        {page !== "root" && (
          <span className="flex items-center gap-1">
            <Kbd>⌫</Kbd>
            {t("command.footer.back")}
          </span>
        )}
        <span className="flex items-center gap-1">
          <Kbd>{t("shortcuts.escKey")}</Kbd>
          {query ? t("command.footer.clear") : t("shortcuts.close")}
        </span>
        <Button type="button" size="xs" variant="ghost" className="ml-auto text-[11px] text-muted-foreground" onClick={() => runMenuCommand("shortcuts")}>
          <Keyboard aria-hidden="true" />
          {t("command.allShortcuts")}
          <Kbd>?</Kbd>
        </Button>
      </div>
    </Command>
  );
}

export function CommandMenu() {
  const open = useStoreSelector(uiStore, (ui) => ui.commandMenuOpen);
  const [query, setQuery] = useState("");
  const [shown, setShown] = useState(open);
  const [ending, setEnding] = useState<AgentSession | null>(null);
  if (open !== shown) {
    setShown(open);
    if (open) {
      setQuery("");
    }
  }

  const endSession = async (run: AgentSession) => {
    setEnding(null);
    try {
      await stopAgent(run.id);
    } catch (error) {
      toast.error(error instanceof ApiError ? formatProblem(error) : t("agent.session.endFailed"));
    }
  };

  return (
    <>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent
          data-app-overlay=""
          showCloseButton={false}
          className="top-[16%] flex max-h-[calc(84vh-20px)] translate-y-0 flex-col gap-0 overflow-hidden p-0 sm:max-w-[640px]"
          onCloseAutoFocus={(event) => {
            if (commandRan.current) {
              commandRan.current = false;
              event.preventDefault();
            }
          }}
          onEscapeKeyDown={(event) => {
            if (query) {
              event.preventDefault();
              setQuery("");
            }
          }}
        >
          <DialogTitle className="sr-only">{t("command.title")}</DialogTitle>
          <DialogDescription className="sr-only">{t("command.description")}</DialogDescription>
          <LauncherBody query={query} onQueryChange={setQuery} onEndSession={setEnding} />
        </DialogContent>
      </Dialog>
      <ConfirmDialog
        open={ending !== null}
        title={t("agent.session.endConfirmTitle")}
        body={t("agent.session.endConfirmBody")}
        confirmLabel={t("agent.session.end")}
        tone="danger"
        onConfirm={() => ending && void endSession(ending)}
        onCancel={() => setEnding(null)}
      />
    </>
  );
}
