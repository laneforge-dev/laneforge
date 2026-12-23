import { useSyncExternalStore } from "react";

export const defaultLocale = "en-US";

type Listener = () => void;

let current = defaultLocale;
const listeners = new Set<Listener>();

function applyToDocument(locale: string): void {
  if (typeof document !== "undefined") {
    document.documentElement.lang = locale;
  }
}

export function getLocale(): string {
  return current;
}

export function setLocale(locale: string): void {
  if (locale === current) {
    return;
  }

  current = locale;
  applyToDocument(locale);
  listeners.forEach((listener) => listener());
}

export function subscribeLocale(listener: Listener): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

export function useLocale(): string {
  return useSyncExternalStore(subscribeLocale, getLocale, getLocale);
}

export function startLocale(): void {
  applyToDocument(current);
}
