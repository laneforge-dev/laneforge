import { useEffect, useRef } from "react";
import type { AgentMedia } from "../../../api/types/media";
import { MediaListItem } from "./MediaListItem";

interface MediaListProps {
  items: AgentMedia[];
  selectedId: string | null;
  loading: boolean;
  loadingMore: boolean;
  hasMore: boolean;
  error: string | null;
  onSelect: (id: string) => void;
  onLoadMore: () => void;
}

export function MediaList({ items, selectedId, loading, loadingMore, hasMore, error, onSelect, onLoadMore }: MediaListProps) {
  const sentinel = useRef<HTMLDivElement>(null);
  const loadMore = useRef(onLoadMore);
  loadMore.current = onLoadMore;

  useEffect(() => {
    const element = sentinel.current;
    if (!element || !hasMore || typeof IntersectionObserver === "undefined") {
      return;
    }

    const observer = new IntersectionObserver((entries) => {
      if (entries.some((entry) => entry.isIntersecting)) {
        loadMore.current();
      }
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, [hasMore, items.length]);

  return (
    <div className="min-h-0 overflow-y-auto pr-1">
      {error ? (
        <p role="alert" className="m-0 p-2 text-warn">
          {error}
        </p>
      ) : loading && items.length === 0 ? (
        <p role="status" className="m-0 p-2 text-muted-foreground">
          Loading…
        </p>
      ) : items.length === 0 ? (
        <p className="m-0 p-2 text-muted-foreground">No matching media.</p>
      ) : null}
      <ul aria-label="Media" className="m-0 grid list-none gap-0.5 p-0">
        {items.map((item) => (
          <MediaListItem key={item.id} media={item} selected={item.id === selectedId} onSelect={() => onSelect(item.id)} />
        ))}
      </ul>
      {hasMore && (
        <div ref={sentinel} className="p-2 text-center">
          <button
            type="button"
            disabled={loadingMore}
            onClick={onLoadMore}
            className="cursor-pointer bg-transparent text-xs text-muted-foreground underline disabled:cursor-default"
          >
            {loadingMore ? "Loading more…" : "Load more"}
          </button>
        </div>
      )}
    </div>
  );
}
