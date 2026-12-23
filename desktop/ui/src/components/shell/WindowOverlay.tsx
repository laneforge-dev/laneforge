import { LoaderCircle } from "lucide-react";
import { useEffect, useId, useRef } from "react";

interface WindowOverlayProps {
  title: string;
  body: string;
  others?: string[];
}

export function WindowOverlay({ title, body, others = [] }: WindowOverlayProps) {
  const dialog = useRef<HTMLDivElement>(null);
  const id = useId();

  useEffect(() => {
    dialog.current?.focus();
  }, []);

  return (
    <div data-window-overlay="" className="loading-overlay fixed inset-0 z-[100] grid place-items-center bg-black/60 p-6">
      <div
        ref={dialog}
        role="alertdialog"
        aria-modal="true"
        aria-busy="true"
        aria-labelledby={`${id}-title`}
        aria-describedby={`${id}-body`}
        tabIndex={-1}
        className="grid max-w-[360px] justify-items-center gap-2 rounded-lg bg-surface px-6 py-5 text-center shadow-overlay outline-none"
      >
        <LoaderCircle className="size-5 animate-spin text-muted-foreground motion-reduce:animate-none" aria-hidden="true" />
        <h2 id={`${id}-title`} className="max-w-full truncate text-sm font-semibold">
          {title}
        </h2>
        <p id={`${id}-body`} className="text-xs text-muted-foreground">
          {body}
        </p>
        {others.length > 0 && (
          <ul className="grid max-w-full gap-0.5 pt-1 text-xs text-muted-foreground">
            {others.map((other, index) => (
              <li key={`${other}-${index}`} className="truncate">
                {other}
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}
