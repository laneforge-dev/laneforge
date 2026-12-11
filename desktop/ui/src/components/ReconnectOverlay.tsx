import { useEffect, useState } from "react";
import { useStore } from "../state/createStore";
import { hostStore } from "../state/stores";
import { WindowOverlay } from "./WindowOverlay";

export const reconnectOverlayDelayMs = 1500;

export function useReconnecting(): boolean {
  const host = useStore(hostStore);
  const disconnected = host.kind === "connected" && !host.streamConnected;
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

export function ReconnectOverlay() {
  return <WindowOverlay title="Reconnecting to Laneforge…" body="Your agents keep running. This usually takes a few seconds." />;
}
