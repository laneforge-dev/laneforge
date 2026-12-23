import { useEffect, useId, useRef, useState } from "react";
import { t } from "@/i18n";
import { useStore } from "../../state/createStore";
import { hostStore } from "../../state/stores";
import { formatElapsed, ProgressStripe, StatusCard } from "./ConnectionParts";

export const reconnectOverlayDelayMs = 1500;

export function useReconnecting(): boolean {
  const host = useStore(hostStore);
  const disconnected = host.kind === "connected" && host.streamConnected === false;
  const [shown, setShown] = useState(false);

  useEffect(() => {
    if (!disconnected) {
      setShown(false);
      return;
    }

    const timer = window.setTimeout(() => setShown(true), reconnectOverlayDelayMs);
    return () => window.clearTimeout(timer);
  }, [disconnected]);

  return disconnected && shown;
}

function useElapsed(since: number): number {
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);

  return now - since;
}

export function ReconnectOverlay() {
  const dialog = useRef<HTMLDivElement>(null);
  const id = useId();
  const [since] = useState(() => Date.now() - reconnectOverlayDelayMs);
  const elapsed = useElapsed(since);

  useEffect(() => {
    dialog.current?.focus();
  }, []);

  return (
    <div data-window-overlay="" className="loading-overlay fixed inset-0 z-[100] bg-bg/60 backdrop-blur-[2px]">
      <StatusCard>
        <div
          ref={dialog}
          role="alertdialog"
          aria-modal="true"
          aria-busy="true"
          aria-labelledby={`${id}-title`}
          aria-describedby={`${id}-body`}
          tabIndex={-1}
          className="grid gap-3 outline-none"
        >
          <div className="flex items-center gap-2 text-[13px]">
            <span className="relative grid size-2 place-items-center" aria-hidden="true">
              <span className="absolute size-2 animate-status-pulse rounded-full bg-text/40 motion-reduce:animate-none" />
              <span className="size-1.5 rounded-full bg-text" />
            </span>
            <h2 id={`${id}-title`} className="text-[13px] font-semibold">
              {t("host.reconnectingTitle")}
            </h2>
            <span className="ml-auto text-[12px] text-muted-foreground tabular-nums">{formatElapsed(elapsed)}</span>
          </div>
          <p id={`${id}-body`} className="text-[12.5px] text-muted-foreground">
            {t("host.reconnectingBody")}
          </p>
          <ProgressStripe className="rounded-full" />
        </div>
      </StatusCard>
    </div>
  );
}
