import { useCallback, useEffect, useRef, useState } from "react";
import type { AgentMediaKind, AgentMediaSource } from "../../../api/types/media";
import { requireClient } from "../../../state/stores";
import type { MediaFilter } from "./MediaFilter";
import type { MediaPageState } from "./MediaPageState";
import { mediaMatches } from "./mediaMatches";
import { subscribeMediaUpdates } from "./mediaUpdates";

const mediaPageSize = 50;
const searchDelay = 250;

const emptyPage: MediaPageState = { items: [], total: 0, nextCursor: null };

export function useMediaBrowser(sessionId: string, initialAround: string | null, initialSources: AgentMediaSource[]) {
  const [filter, setFilter] = useState<MediaFilter>({ kind: null, sources: initialSources, search: "" });
  const [search, setSearchNow] = useState("");
  const [around, setAround] = useState(initialAround);
  const [page, setPage] = useState<MediaPageState>(emptyPage);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [selectedId, setSelectedId] = useState<string | null>(initialAround);
  const request = useRef(0);
  const pendingStep = useRef(false);
  const sourcesKey = filter.sources.join(",");

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilter((current) => (current.search === search ? current : { ...current, search }));
      if (search !== filter.search) {
        setAround(null);
      }
    }, searchDelay);
    return () => window.clearTimeout(timer);
  }, [search]);

  useEffect(() => {
    const id = ++request.current;
    setLoading(true);
    setError(null);
    pendingStep.current = false;
    let query;
    try {
      query = requireClient().getAgentMedia(sessionId, {
        kind: filter.kind ?? undefined,
        sources: filter.sources,
        search: filter.search.trim() || undefined,
        around: around ?? undefined,
        limit: mediaPageSize
      });
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : "Media could not be loaded.");
      setLoading(false);
      return;
    }

    query.then(
      (result) => {
        if (id !== request.current) {
          return;
        }

        setPage({ items: result.items, total: result.total, nextCursor: result.nextCursor });
        setSelectedId((current) => (current && result.items.some((item) => item.id === current) ? current : (result.items[0]?.id ?? null)));
        setLoading(false);
      },
      (failure: unknown) => {
        if (id !== request.current) {
          return;
        }

        setPage(emptyPage);
        setError(failure instanceof Error ? failure.message : "Media could not be loaded.");
        setLoading(false);
      }
    );
  }, [sessionId, filter.kind, sourcesKey, filter.search, around]);

  const loadMore = useCallback(() => {
    if (loading || loadingMore || !page.nextCursor) {
      return;
    }

    const id = request.current;
    const known = new Set(page.items.map((item) => item.id));
    setLoadingMore(true);
    requireClient()
      .getAgentMedia(sessionId, {
        kind: filter.kind ?? undefined,
        sources: filter.sources,
        search: filter.search.trim() || undefined,
        before: page.nextCursor,
        limit: mediaPageSize
      })
      .then(
        (result) => {
          if (id !== request.current) {
            return;
          }

          const added = result.items.filter((item) => !known.has(item.id));
          setPage((current) => ({ items: [...current.items, ...added.filter((item) => !current.items.some((existing) => existing.id === item.id))], total: result.total, nextCursor: result.nextCursor }));
          if (pendingStep.current) {
            pendingStep.current = false;
            if (added.length > 0) {
              setSelectedId(added[0].id);
            }
          }
        },
        () => {
          pendingStep.current = false;
        }
      )
      .finally(() => {
        if (id === request.current) {
          setLoadingMore(false);
        }
      });
  }, [loading, loadingMore, page.nextCursor, page.items, sessionId, filter]);

  useEffect(
    () =>
      subscribeMediaUpdates((media) => {
        if (media.sessionId !== sessionId || !mediaMatches(media, filter)) {
          return;
        }

        setPage((current) => {
          const index = current.items.findIndex((item) => item.id === media.id);
          if (index >= 0) {
            const items = [...current.items];
            items[index] = media;
            return { ...current, items };
          }

          return { ...current, items: [media, ...current.items], total: current.total + 1 };
        });
        setSelectedId((current) => current ?? media.id);
      }),
    [sessionId, filter]
  );

  const selectedIndex = page.items.findIndex((item) => item.id === selectedId);

  const step = useCallback(
    (delta: number) => {
      const target = selectedIndex + delta;
      if (target < 0) {
        return;
      }

      if (target < page.items.length) {
        setSelectedId(page.items[target].id);
        return;
      }

      if (page.nextCursor) {
        pendingStep.current = true;
        loadMore();
      }
    },
    [selectedIndex, page.items, page.nextCursor, loadMore]
  );

  const changeFilter = (update: Partial<MediaFilter>) => {
    setAround(null);
    setFilter((current) => ({ ...current, ...update }));
  };

  return {
    filter,
    search,
    setSearch: setSearchNow,
    setKind: (kind: AgentMediaKind | null) => changeFilter({ kind }),
    toggleSource: (source: AgentMediaSource) =>
      changeFilter({
        sources: filter.sources.includes(source) ? filter.sources.filter((entry) => entry !== source) : [...filter.sources, source]
      }),
    clearFilters: () => changeFilter({ kind: null, sources: [] }),
    items: page.items,
    total: page.total,
    hasMore: page.nextCursor !== null,
    loading,
    loadingMore,
    error,
    loadMore,
    selectedIndex,
    selected: selectedIndex >= 0 ? page.items[selectedIndex] : null,
    select: setSelectedId,
    canStepBack: selectedIndex > 0,
    canStepForward: selectedIndex >= 0 && (selectedIndex < page.items.length - 1 || page.nextCursor !== null),
    step
  };
}
