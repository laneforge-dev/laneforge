import { useEffect, type ReactNode } from "react";
import { ApiClient } from "../api/apiClient";
import { connectEventStream } from "../api/eventStream";
import { getHostConnection, onHostExited, onHostReady, type HostConnection } from "../api/hostConnection";
import { loadPlugins } from "../features/plugins/pluginsStore";
import { loadInitialData } from "../state/actions";
import { useStore } from "../state/createStore";
import { handleServerEvent } from "../state/serverEventBridge";
import { hostStore } from "../state/stores";
import { WindowOverlay } from "./WindowOverlay";

interface HostGateProps {
  children: ReactNode;
}

export function HostGate({ children }: HostGateProps) {
  const host = useStore(hostStore);

  useEffect(() => {
    let disconnect: (() => void) | null = null;
    const connect = (connection: HostConnection) => {
      if (disconnect) {
        return;
      }

      const client = new ApiClient(connection);
      hostStore.set({ kind: "connected", client, streamConnected: false });
      disconnect = connectEventStream(client, {
        onEvent: handleServerEvent,
        onConnectionChange: (streamConnected) =>
          hostStore.set((current) => (current.kind === "connected" ? { ...current, streamConnected } : current))
      });
      loadInitialData().catch((error: unknown) => hostStore.set({ kind: "failed", message: String(error) }));
      void loadPlugins();
    };

    const ready = onHostReady(connect);
    const exited = onHostExited((code) =>
      hostStore.set({ kind: "failed", message: `The Laneforge host stopped (exit code ${code ?? "unknown"}). Restart the app.` })
    );
    getHostConnection().then((connection) => connection && connect(connection));

    return () => {
      disconnect?.();
      void ready.then((unlisten) => unlisten());
      void exited.then((unlisten) => unlisten());
    };
  }, []);

  if (host.kind === "connected") {
    return <>{children}</>;
  }

  if (host.kind === "starting") {
    return <WindowOverlay title="Starting Laneforge…" body="Starting the local host. This usually takes a few seconds." />;
  }

  return (
    <main className="flex h-full flex-col items-center justify-center gap-2">
      <h2>Laneforge</h2>
      <p className="text-warn" role="alert">
        {host.message}
      </p>
    </main>
  );
}
