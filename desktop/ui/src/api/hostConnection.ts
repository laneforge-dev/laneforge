import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";

export interface HostConnection {
  port: number;
  token: string;
}

export function isTauri(): boolean {
  return typeof window !== "undefined" && "__TAURI_INTERNALS__" in window;
}

export async function getHostConnection(): Promise<HostConnection | null> {
  if (!isTauri()) {
    const port = Number(import.meta.env.VITE_HOST_PORT);
    const token = import.meta.env.VITE_HOST_TOKEN as string | undefined;
    return port > 0 && token ? { port, token } : null;
  }

  return invoke<HostConnection | null>("host_connection");
}

export async function restartApp(): Promise<void> {
  if (isTauri()) {
    await invoke("restart_app");
  } else {
    window.location.reload();
  }
}

export async function quitApp(): Promise<void> {
  if (isTauri()) {
    await invoke("quit_app");
  }
}

export function onHostReady(handler: (connection: HostConnection) => void): Promise<() => void> {
  return isTauri() ? listen<HostConnection>("host-ready", (event) => handler(event.payload)) : Promise.resolve(() => {});
}

export function onHostExited(handler: (code: number | null) => void): Promise<() => void> {
  return isTauri() ? listen<number | null>("host-exited", (event) => handler(event.payload)) : Promise.resolve(() => {});
}
