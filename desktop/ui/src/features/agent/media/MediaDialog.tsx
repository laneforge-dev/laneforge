import { useRef, type KeyboardEvent } from "react";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { t } from "@/i18n";
import type { AgentMediaSource } from "../../../api/types/media";
import type { LaneContext } from "../../../domain/timeline/laneFiles";
import { MediaFilters } from "./MediaFilters";
import { MediaList } from "./MediaList";
import { MediaPreview } from "./MediaPreview";
import { runMediaShortcut } from "./mediaShortcuts";
import { useMediaBrowser } from "./useMediaBrowser";

interface MediaDialogProps {
  sessionId: string;
  around: string | null;
  sources: AgentMediaSource[];
  title: string;
  laneContext?: LaneContext | null;
  onClose: () => void;
  onJump: (sequence: number) => void;
}

const stepKeys: Record<string, number> = { ArrowLeft: -1, ArrowUp: -1, ArrowRight: 1, ArrowDown: 1 };

export function MediaDialog({ sessionId, around, sources, title, laneContext = null, onClose, onJump }: MediaDialogProps) {
  const browser = useMediaBrowser(sessionId, around, sources);
  const content = useRef<HTMLDivElement>(null);

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (runMediaShortcut(event, browser.selected)) {
      event.preventDefault();
      return;
    }

    const delta = stepKeys[event.key];
    const target = event.target as HTMLElement;
    const vertical = event.key === "ArrowUp" || event.key === "ArrowDown";
    const typing = target.closest("textarea, [role='menu']") || (target.closest("input") && !(vertical && target.getAttribute("type") === "search"));
    if (!delta || event.altKey || event.ctrlKey || event.metaKey || typing) {
      return;
    }

    event.preventDefault();
    browser.step(delta);
  };

  const leaveSearchOnEscape = (event: globalThis.KeyboardEvent) => {
    if (!(event.target instanceof HTMLInputElement) || event.target.type !== "search") {
      return;
    }

    event.preventDefault();
    if (browser.search) {
      browser.setSearch("");
    } else {
      content.current?.focus();
    }
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent
        ref={content}
        onKeyDown={onKeyDown}
        onEscapeKeyDown={leaveSearchOnEscape}
        onOpenAutoFocus={(event) => {
          event.preventDefault();
          content.current?.focus();
        }}
        className="h-[min(86vh,820px)] grid-cols-[minmax(220px,300px)_1fr] grid-rows-[auto_1fr] overflow-hidden sm:max-w-[min(94vw,1200px)] max-[780px]:grid-cols-1"
      >
        <div className="col-span-full">
          <DialogTitle className="text-[15px]">{title}</DialogTitle>
          <DialogDescription className="sr-only">{t("agent.media.dialogDescription")}</DialogDescription>
        </div>
        <div className="grid min-h-0 grid-rows-[auto_1fr] gap-3">
          <MediaFilters
            search={browser.search}
            kind={browser.filter.kind}
            sources={browser.filter.sources}
            onSearch={browser.setSearch}
            onKind={browser.setKind}
            onToggleSource={browser.toggleSource}
            onClear={browser.clearFilters}
          />
          <MediaList
            items={browser.items}
            selectedId={browser.selected?.id ?? null}
            loading={browser.loading}
            loadingMore={browser.loadingMore}
            hasMore={browser.hasMore}
            error={browser.error}
            onSelect={browser.select}
            onLoadMore={browser.loadMore}
          />
        </div>
        <MediaPreview
          media={browser.selected}
          laneContext={laneContext}
          position={browser.selectedIndex + 1}
          total={browser.total}
          canStepBack={browser.canStepBack}
          canStepForward={browser.canStepForward}
          onStep={browser.step}
          onJump={onJump}
        />
      </DialogContent>
    </Dialog>
  );
}
