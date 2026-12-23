import { useEffect, useRef } from "react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import type { AgentMedia } from "../../../api/types/media";
import { MediaListItem } from "./MediaListItem";
import { Callout } from "../../../components/Callout";
import { EmptyState } from "../../../components/EmptyState";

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
        <Callout role="alert" tone="error">
          {error}
        </Callout>
      ) : loading && items.length === 0 ? (
        <p role="status" className="m-0 p-2 text-muted-foreground">
          {t("common.loading")}
        </p>
      ) : items.length === 0 ? (
        <EmptyState size="sm" title={t("agent.media.empty")} />
      ) : null}
      <ul aria-label={t("agent.media.list")} className="m-0 grid list-none gap-0.5 p-0">
        {items.map((item) => (
          <MediaListItem key={item.id} media={item} selected={item.id === selectedId} onSelect={() => onSelect(item.id)} />
        ))}
      </ul>
      {hasMore && (
        <div ref={sentinel} className="p-2 text-center">
          <Button
            variant="link"
            size="xs"
            disabled={loadingMore}
            onClick={onLoadMore}
            className="min-h-0 px-0 text-muted-foreground underline-offset-auto disabled:opacity-100"
          >
            {loadingMore ? t("agent.media.loadingMore") : t("agent.media.loadMore")}
          </Button>
        </div>
      )}
    </div>
  );
}
