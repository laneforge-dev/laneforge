import { useEffect, useState, type ReactNode } from "react";
import { formatProblem, t } from "@/i18n";
import { ApiClient } from "../../api/apiClient";
import { ApiError } from "../../api/apiError";
import { connectEventStream } from "../../api/eventStream";
import { getHostConnection, onHostExited, onHostReady, quitApp, restartApp, type HostConnection } from "../../api/hostConnection";
import type { ServerSentEvent } from "../../api/types/serverEvents";
import { loadInitialData } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { hostStore, type HostRecovery } from "../../state/stores";
import { StartFailedScreen, StartingScreen } from "./StartingScreen";

interface HostGateProps {
  onServerEvent: (event: ServerSentEvent) => void;
  children: ReactNode;
}

export function startErrorMessage(error: unknown): string {
  return error instanceof ApiError ? formatProblem(error) : t("host.loadFailed");
}

export function HostGate({ onServerEvent, children }: HostGateProps) {
  const host = useStore(hostStore);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    let disconnect: (() => void) | null = null;
    const stopStream = () => {
      disconnect?.();
      disconnect = null;
    };
    const fail = (message: string, recovery: HostRecovery) => {
      if (active) {
        stopStream();
        hostStore.set({ kind: "failed", message, recovery });
      }
    };
    const failToStart = (error: unknown) => {
      console.error(error);
      fail(startErrorMessage(error), "retry");
    };
    const connect = (connection: HostConnection) => {
      if (disconnect || !active) {
        return;
      }

      const client = new ApiClient(connection);
      hostStore.set({ kind: "connected", client, streamConnected: null });
      disconnect = connectEventStream(client, {
        onEvent: onServerEvent,
        onConnectionChange: (connected) =>
          hostStore.set((current) =>
            current.kind === "connected" && current.client === client && (connected || current.streamConnected !== null)
              ? { ...current, streamConnected: connected }
              : current
          )
      });
      loadInitialData().catch(failToStart);
    };

    const ready = onHostReady(connect);
    const exited = onHostExited(() => fail(t("host.stopped"), "restart"));
    getHostConnection()
      .then((connection) => connection && connect(connection))
      .catch(failToStart);

    return () => {
      active = false;
      stopStream();
      void ready.then((unlisten) => unlisten());
      void exited.then((unlisten) => unlisten());
    };
  }, [attempt, onServerEvent]);

  if (host.kind === "connected") {
    return <>{children}</>;
  }

  if (host.kind === "starting") {
    return <StartingScreen />;
  }

  const retry = () => {
    if (host.recovery === "restart") {
      void restartApp();
      return;
    }

    hostStore.set({ kind: "starting" });
    setAttempt((current) => current + 1);
  };

  return <StartFailedScreen message={host.message} recovery={host.recovery} onRetry={retry} onQuit={() => void quitApp()} />;
}
