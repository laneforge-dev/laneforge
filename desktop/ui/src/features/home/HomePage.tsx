import { FolderPlus, Import } from "lucide-react";
import { cn } from "@/lib/utils";
import { focusFirstAvailable, useFocusFallback } from "@/lib/focusRescue";
import { motionDuration, motionEase, motionEaseExit, prefersReducedMotion, useFlipList } from "@/lib/motion";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent } from "@/components/ui/collapsible";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";
import type { AnswerPendingInputRequest, PendingInput } from "../../api/types/pendingInputs";
import { BusyLabel } from "../../components/BusyLabel";
import { EmptyState } from "../../components/EmptyState";
import { NewLaneButton } from "../../components/lanes/NewLaneButton";
import { HeaderAction } from "../../components/HeaderAction";
import { RepoGroupToggle } from "../../components/lanes/RepoGroupToggle";
import { Topbar } from "../../components/shell/Topbar";
import { useCollapsedGroups } from "../../components/lanes/useCollapsedGroups";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { openNewLane } from "../../domain/lanes/newLane";
import { repositoryLanesStore, shownLane, type RepositoryLanesState } from "../../domain/lanes/repositoryLanesStore";
import { pendingDraft } from "../../domain/pendingInputs/pendingDrafts";
import { resolvePendingInput } from "../../domain/pendingInputs/pendingInputs";
import { needsYou, type AttentionItem } from "../../domain/pendingInputs/attentionItems";
import { attentionStore, useAttentionCount } from "../../domain/pendingInputs/attentionStore";
import { addRepositoryFromPicker } from "../../domain/repositories/addRepository";
import { openImportSessions } from "../../domain/repositories/importSessions";
import { keepEqualSelector } from "../../lib/keepEqual";
import { keyLabel } from "../../lib/keys";
import { useSettled } from "../../lib/useSettled";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { useScrollMemory } from "../../router/useScrollMemory";
import { useStore, useStoreSelector } from "../../state/createStore";
import { agentsLoadedStore, repositoriesStore } from "../../state/stores";
import { LaneFilterBar } from "./LaneFilterBar";
import { HomeLanePanel } from "./HomeLanePanel";
import { homeView } from "./homeView";
import { noLaneStateFilter } from "./laneFilter";
import { problemText } from "./problemText";
import { movedKey, nextWaitingKey, requestedInputs } from "./homeLanes";
import { LaneRow } from "./LaneRow";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { useHomeFilter } from "./useHomeFilter";
import { useHomeKeys } from "./useHomeKeys";
import { orderedLaneKeys, useOrderHeldUnderPointer } from "./useOrderHeldUnderPointer";

const clockTick = 30_000;

function useNow(): number {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), clockTick);
    return () => window.clearInterval(timer);
  }, []);
  return now;
}

function rowButton(key: string): HTMLButtonElement | null {
  const row = [...document.querySelectorAll<HTMLElement>("[data-lane-row]")].find((element) => element.dataset.laneRow === key);
  return row?.querySelector<HTMLButtonElement>("button") ?? null;
}

function useRowFocus(): (key: string) => void {
  const target = useRef<string | null>(null);
  const [, setRequest] = useState(0);

  useEffect(() => {
    const key = target.current;
    if (!key) {
      return;
    }

    const button = rowButton(key);
    if (button) {
      target.current = null;
      button.focus({ preventScroll: true });
      button.scrollIntoView({ block: "nearest" });
    }
  });

  return useCallback((key: string) => {
    target.current = key;
    setRequest((count) => count + 1);
  }, []);
}

function attentionLaneRoute(item: AttentionItem) {
  return item.kind === "overlap" ? laneRoute(item.overlap.repositoryId, item.overlap.lanes[0].id) : laneRoute(item.lane.repositoryId, item.lane.id);
}

function chosenInputs(key: string | null): PendingInput[] {
  return key === null ? [] : requestedInputs(attentionStore.get().byLane.get(key) ?? []);
}

const panelWidth = "clamp(300px,34vw,440px)";

export function HomePage() {
  const hasRepositories = useStoreSelector(repositoriesStore, (repositories) => repositories.length > 0);
  const waiting = useAttentionCount().lanes;
  const now = useNow();
  const [filter, setFilter] = useHomeFilter();
  const [query, setQuery] = useState("");
  const [chosenKey, setChosenKey] = useState<string | null>(null);
  const [panelOpen, setPanelOpen] = useState(false);
  const [leavingKey, setLeavingKey] = useState<string | null>(null);
  const filterInput = useRef<HTMLInputElement>(null);
  const listRef = useRef<HTMLDivElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const { collapsed, toggle } = useCollapsedGroups("laneforge.home.collapsedRepos");
  const focusRow = useRowFocus();

  const { heldKeys, hold, release } = useOrderHeldUnderPointer();
  const selectView = useMemo(
    () => keepEqualSelector((state: RepositoryLanesState) => homeView(state.groups, filter, query, heldKeys)),
    [filter, query, heldKeys]
  );
  const { laneCount, loading: lanesLoading, counts, groups } = useStoreSelector(repositoryLanesStore, selectView);
  useFlipList(listRef, `${[...filter].join(",")}\u0000${query.trim()}`, { staggerOnEnter: true });
  useScrollMemory(listRef);
  const visibleKeys = useMemo(() => groups.flatMap((group) => group.laneKeys), [groups]);
  const ordered = useMemo(() => groups.filter((group) => !collapsed.has(group.key)).flatMap((group) => group.laneKeys), [groups, collapsed]);
  const navigable = ordered.length > 0 ? ordered : visibleKeys;
  const chosen = chosenKey !== null && visibleKeys.includes(chosenKey) ? chosenKey : null;
  const selectedKey = chosen;
  const panelShown = panelOpen && selectedKey !== null;
  const panelKey = panelShown ? selectedKey : leavingKey;
  useEffect(() => {
    if (panelShown) {
      setLeavingKey(selectedKey);
      return;
    }
    const timer = window.setTimeout(() => setLeavingKey(null), motionDuration.fast);
    return () => window.clearTimeout(timer);
  }, [panelShown, selectedKey]);
  const agentsLoaded = useStore(agentsLoadedStore);
  const incomplete = !agentsLoaded || lanesLoading;
  const loading = laneCount === 0 && incomplete;
  const loadingMore = laneCount > 0 && incomplete;

  const select = useCallback((key: string) => {
    setChosenKey(key);
    setPanelOpen(true);
  }, []);
  const highlight = useCallback((key: string) => setChosenKey(key), []);
  const open = useCallback((lane: LaneEntry) => navigate(laneRoute(lane.repositoryId, lane.id)), []);
  const panelFallback = useFocusFallback<HTMLDivElement>(() => (panelKey ? rowButton(panelKey) : null));

  const closePanel = () => {
    const returnKey = chosen ?? panelKey;
    const active = document.activeElement;
    const focusWasInside = active instanceof HTMLElement && (listRef.current?.contains(active) || panelRef.current?.contains(active));
    setPanelOpen(false);
    setChosenKey(null);
    if (focusWasInside && returnKey) {
      focusFirstAvailable(() => rowButton(returnKey));
    }
  };

  const showAll = () => {
    setFilter(noLaneStateFilter);
    setQuery("");
  };

  const reveal = (key: string) => {
    const lane = shownLane(key);
    if (!lane) {
      return false;
    }

    if (!visibleKeys.includes(key)) {
      showAll();
    }
    if (collapsed.has(lane.repositoryId)) {
      toggle(lane.repositoryId);
    }
    setChosenKey(key);
    focusRow(key);
    return true;
  };

  const showAttention = (item: AttentionItem) => {
    if (reveal(item.laneKey)) {
      setPanelOpen(true);
    } else {
      navigate(attentionLaneRoute(item));
    }
  };

  const showAttentionRef = useRef(showAttention);
  showAttentionRef.current = showAttention;
  const onAttention = useCallback((item: AttentionItem) => showAttentionRef.current(item), []);
  const closePanelRef = useRef(closePanel);
  closePanelRef.current = closePanel;
  const onClosePanel = useCallback(() => closePanelRef.current(), []);

  const answerSettled = useSettled(useStoreSelector(attentionStore, () => JSON.stringify([chosen, ...chosenInputs(chosen).map((input) => input.id)])));
  const answer = (decision: AnswerPendingInputRequest["decision"]): boolean => {
    const input = chosenInputs(chosen).find((candidate) => candidate.kind === "Approval");
    if (!input || (decision === "AllowForSession" && !input.canAllowForSession)) {
      return false;
    }

    if (!answerSettled) {
      return true;
    }

    const message = decision === "Deny" ? pendingDraft(input.id).trim() : "";
    resolvePendingInput(input.id, message ? { decision, message } : { decision })
      .catch((error: unknown) => toast.error(problemText(error, "home.answerFailed")));
    return true;
  };

  useHomeKeys({
    jump: (index) => {
      const key = navigable[index];
      if (key) {
        reveal(key);
      }
    },
    move: (step) => {
      const key = movedKey(navigable, selectedKey, step);
      if (key) {
        reveal(key);
      }
    },
    open: () => {
      const lane = selectedKey === null ? undefined : shownLane(selectedKey);
      if (lane) {
        open(lane);
      }
    },
    closePanel: () => {
      if (!panelOpen && chosen === null) {
        return false;
      }
      closePanel();
      return true;
    },
    focusFilter: () => filterInput.current?.focus(),
    nextWaiting: () => {
      const waitingKeys = new Set(attentionStore.get().items.filter(needsYou).map((item) => item.laneKey));
      const key = nextWaitingKey(orderedLaneKeys(heldKeys), waitingKeys, selectedKey);
      if (key) {
        reveal(key);
      }
    },
    answer
  });

  const newLane = (
    <NewLaneButton onClick={() => openNewLane(null)} />
  );

  const subtitle = !hasRepositories || incomplete ? undefined : t("home.subtitle.lanes", { count: laneCount, waiting });

  const list = () => {
    if (groups.length === 0) {
      return (
        <EmptyState
          title={query.trim() ? t("home.noMatch.title", { query: query.trim() }) : t("home.noMatch.view")}
          body={t("home.noMatch.body")}
          action={<Button onClick={showAll}>{t("home.noMatch.showAll")}</Button>}
        />
      );
    }

    return (
      <>
        {groups.map((group) => (
          <Collapsible key={group.key} open={!collapsed.has(group.key)} onOpenChange={() => toggle(group.key)}>
            <div data-flip-key={`group/${group.key}`} className="mt-2 flex h-8 items-center px-4">
              <RepoGroupToggle name={group.name} meta={agentsLoaded ? t("home.group.lanes", { count: group.laneKeys.length }) : undefined} className="min-h-7 text-[12px]">
                {agentsLoaded && group.needsYou > 0 && <span className="ml-1 text-xs text-text">{t("home.group.needsYou", { count: group.needsYou })}</span>}
              </RepoGroupToggle>
            </div>
            <CollapsibleContent asChild>
              <ul aria-label={t("home.group.label", { name: group.name })} className="m-0 list-none p-0">
                {group.laneKeys.map((key) => {
                  const index = ordered.indexOf(key);
                  return (
                    <LaneRow
                      key={key}
                      rowKey={key}
                      shortcut={index >= 0 && index < 9 ? keyLabel({ key: `${index + 1}`, mod: true }) : null}
                      selected={key === selectedKey}
                      now={now}
                      onSelect={select}
                      onHighlight={highlight}
                      onOpen={open}
                      onAttention={onAttention}
                    />
                  );
                })}
              </ul>
            </CollapsibleContent>
          </Collapsible>
        ))}
      </>
    );
  };

  if (!hasRepositories) {
    return (
      <section className="flex h-full min-w-0 flex-col">
        <Topbar title={t("home.title")} subtitle={subtitle}>
          <HeaderAction label={t("home.noRepositories.import")} icon={<Import aria-hidden="true" />} keys={commandKeys("import-sessions")?.keys} onClick={() => openImportSessions()} />
          <HeaderAction primary label={t("home.noRepositories.add")} icon={<FolderPlus aria-hidden="true" />} keys={commandKeys("add-repository")?.keys} onClick={() => void addRepositoryFromPicker()} />
        </Topbar>
        <div className="flex min-h-0 flex-1">
          <EmptyState title={t("home.noRepositories.title")} body={t("home.noRepositories.body")} />
        </div>
      </section>
    );
  }

  const body = () => {
    if (loading) {
      return (
        <div role="status" aria-busy="true" aria-label={t("home.loading")} className="grid gap-2 px-6 py-4">
          <Skeleton className="h-9" />
          <Skeleton className="h-9" />
          <Skeleton className="h-9" />
        </div>
      );
    }

    if (laneCount === 0) {
      return (
        <div className="flex min-h-0 flex-1">
          <EmptyState title={t("home.empty.title")} body={t("home.empty.body")} />
        </div>
      );
    }

    return (
      <div
        className="grid min-h-0 flex-1"
        style={{
          gridTemplateColumns: `minmax(0,1fr) ${panelShown ? panelWidth : "0px"}`,
          transition: prefersReducedMotion() ? undefined : panelShown ? `grid-template-columns ${motionDuration.base}ms ${motionEase}` : `grid-template-columns ${motionDuration.fast}ms ${motionEaseExit}`
        }}
      >
        <div className="@container flex min-h-0 min-w-0 flex-col">
          <LaneFilterBar
            filter={filter}
            counts={incomplete ? null : counts}
            query={query}
            inputRef={filterInput}
            onFilterChange={setFilter}
            onQueryChange={setQuery}
          />
          <div ref={listRef} className="min-h-0 flex-1 overflow-y-auto" onPointerEnter={hold} onPointerLeave={release}>
            {list()}
          </div>
        </div>
        <div ref={panelRef} className="flex min-h-0 min-w-0 justify-end overflow-hidden" aria-hidden={panelShown ? undefined : true} inert={!panelShown}>
          {panelKey && (
            <div ref={panelFallback} className={cn("grid min-h-0 w-[clamp(300px,34vw,440px)] flex-none py-2 pr-2 transition-opacity duration-base", panelShown ? "opacity-100 starting:opacity-0" : "opacity-0")}>
              <HomeLanePanel rowKey={panelKey} onClose={onClosePanel} />
            </div>
          )}
        </div>
      </div>
    );
  };

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title={t("home.title")} subtitle={subtitle}>
        {loadingMore && <BusyLabel label={t("home.loadingMore")} className="text-xs max-[720px]:hidden" />}
        {newLane}
      </Topbar>
      {body()}
    </section>
  );
}
