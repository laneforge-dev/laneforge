import { useSyncExternalStore } from "react";
import { parseRoute, type Route } from "./route";

export { navigate, replaceRoute } from "./navigationService";

function subscribe(listener: () => void): () => void {
  window.addEventListener("hashchange", listener);
  return () => window.removeEventListener("hashchange", listener);
}

function snapshot(): string {
  return window.location.hash;
}

export function useRoute(): Route {
  return parseRoute(useSyncExternalStore(subscribe, snapshot, snapshot));
}
