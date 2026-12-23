import { useCallback } from "react";
import { createStore, useStoreSelector } from "../../state/createStore";

type DraftScope = "session" | "lane" | "input";
export type DraftKey = `${DraftScope}:${string}`;
type Drafts = Readonly<Record<string, string>>;

const storagePrefix = "laneforge.draft.";

export const draftsStore = createStore<Drafts>(storedDrafts());

export function sessionDraftKey(sessionId: string): DraftKey {
  return `session:${sessionId}`;
}

export function laneDraftKey(laneId: string): DraftKey {
  return `lane:${laneId}`;
}

export function inputDraftKey(inputId: string): DraftKey {
  return `input:${inputId}`;
}

export function readDraft(key: DraftKey): string {
  return draftsStore.get()[key] ?? "";
}

export function writeDraft(key: DraftKey, text: string): void {
  if (readDraft(key) === text) {
    return;
  }

  draftsStore.set((current) => {
    if (text !== "") {
      return { ...current, [key]: text };
    }

    const next = { ...current };
    delete next[key];
    return next;
  });
  persistDraft(key, text);
}

export function removeDraft(key: DraftKey): void {
  writeDraft(key, "");
}

export function moveDraft(from: DraftKey, to: DraftKey): void {
  const moved = readDraft(from);
  removeDraft(from);
  writeDraft(to, `${moved}${readDraft(to)}`);
}

export function draftIds(scope: DraftScope): string[] {
  const prefix = `${scope}:`;
  return Object.keys(draftsStore.get()).filter((key) => key.startsWith(prefix)).map((key) => key.slice(prefix.length));
}

export function keepOnlyDrafts(scope: DraftScope, ids: Iterable<string>): void {
  const kept = new Set(ids);
  for (const id of draftIds(scope)) {
    if (!kept.has(id)) {
      removeDraft(`${scope}:${id}`);
    }
  }
}

export function useDraft(key: DraftKey): [string, (text: string) => void] {
  const text = useStoreSelector(draftsStore, (drafts) => drafts[key] ?? "");
  const setText = useCallback((next: string) => writeDraft(key, next), [key]);
  return [text, setText];
}

function storedDrafts(): Drafts {
  try {
    return Object.fromEntries(
      Object.keys(window.localStorage)
        .filter((name) => name.startsWith(storagePrefix))
        .map((name) => [name.slice(storagePrefix.length), window.localStorage.getItem(name) ?? ""])
    );
  } catch {
    return {};
  }
}

function persistDraft(key: DraftKey, text: string): void {
  try {
    if (text === "") {
      window.localStorage.removeItem(storagePrefix + key);
    } else {
      window.localStorage.setItem(storagePrefix + key, text);
    }
  } catch {
    return;
  }
}
