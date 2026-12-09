import { useEffect, type ReactNode } from "react";
import { ApiClient } from "../api/apiClient";
import { connectEventStream } from "../api/eventStream";
import { getHostConnection, onHostExited, onHostReady, type HostConnection } from "../api/hostConnection";
import { loadPlugins } from "../features/plugins/pluginsStore";
import { loadInitialData } from "../state/actions";
import { useStore } from "../state/createStore";
import { handleServerEvent } from "../state/serverEventBridge";
import { hostStore } from "../state/stores";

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

  return (
    <main className="flex h-full flex-col items-center justify-center gap-2">
      <span className="mb-1 grid size-[34px] place-items-center rounded-[10px] bg-text font-extrabold text-bg">L</span>
      <h2>Laneforge</h2>
      {host.kind === "starting" ? (
        <p className="text-muted-foreground">Starting the local host…</p>
      ) : (
        <p className="text-warn" role="alert">
          {host.message}
        </p>
      )}
    </main>
  );
}
