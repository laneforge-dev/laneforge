import { LoaderCircle } from "lucide-react";
import { useEffect, useId, useRef } from "react";

interface WindowOverlayProps {
  title: string;
  body: string;
}

export function WindowOverlay({ title, body }: WindowOverlayProps) {
  const dialog = useRef<HTMLDivElement>(null);
  const id = useId();

  useEffect(() => {
    dialog.current?.focus();
  }, []);

  return (
    <div className="loading-overlay fixed inset-0 z-[100] grid place-items-center bg-black/60 p-6 backdrop-blur-[3px]">
      <div
        ref={dialog}
        role="alertdialog"
        aria-modal="true"
        aria-busy="true"
        aria-labelledby={`${id}-title`}
        aria-describedby={`${id}-body`}
        tabIndex={-1}
        className="grid max-w-[360px] justify-items-center gap-2 rounded-[var(--r-md)] border border-line bg-surface px-6 py-5 text-center shadow-lg outline-none"
      >
        <LoaderCircle className="size-5 animate-spin text-muted-foreground motion-reduce:animate-none" aria-hidden="true" />
        <h2 id={`${id}-title`} className="max-w-full truncate text-sm font-semibold">
          {title}
        </h2>
        <p id={`${id}-body`} className="text-xs text-muted-foreground">
          {body}
        </p>
      </div>
    </div>
  );
}
