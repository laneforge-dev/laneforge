import { useLayoutEffect, useRef, useState, type RefObject } from "react";
import type { KeyCombo } from "../../lib/keys";
import { inTopmostLayer, overlayOpen, overlaySelector } from "../../lib/overlays";
import { focusPaneSearch, paneSearchSelector, usePane, type PaneReveal } from "../shell/paneContext";

export const searchShortcut: KeyCombo = { key: "F", mod: true };

const ownFindSelector = ".monaco-editor, [data-slot=markdown-editor]";

const popoverSelector = "[data-slot=popover-content]";

interface SearchShortcutOptions {
  primary?: boolean;
}

interface SearchTarget {
  field: () => HTMLInputElement | null;
  expand: () => (reveal: PaneReveal) => void;
  primary: boolean;
  order: number;
  showHint: (shown: boolean) => void;
}

const targets = new Set<SearchTarget>();
let registrations = 0;

export function isSearchShortcut(event: Pick<KeyboardEvent, "key" | "metaKey" | "ctrlKey" | "shiftKey" | "altKey">): boolean {
  return event.metaKey !== event.ctrlKey && !event.shiftKey && !event.altKey && event.key.toLowerCase() === "f";
}

function reachable(field: HTMLInputElement | null): field is HTMLInputElement {
  if (!field?.isConnected || field.disabled || field.closest("[hidden]")) {
    return false;
  }

  if (!field.closest(overlaySelector) && overlayOpen()) {
    return false;
  }

  const popover = field.closest(popoverSelector);
  if (popover) {
    return popover.getAttribute("data-state") !== "closed";
  }

  return inTopmostLayer(field);
}

function sharedDepth(field: Element, active: Element | null): number {
  if (!active) {
    return 0;
  }

  let depth = 0;
  for (let node = field.parentElement; node; node = node.parentElement) {
    depth += 1;
  }
  for (let node = field.parentElement; node; node = node.parentElement, depth -= 1) {
    if (node.contains(active)) {
      return depth;
    }
  }

  return 0;
}

function preferred(a: { target: SearchTarget; depth: number }, b: { target: SearchTarget; depth: number }): number {
  return b.depth - a.depth || Number(b.target.primary) - Number(a.target.primary) || b.target.order - a.target.order;
}

function activeSearchField(active: Element | null = document.activeElement): HTMLInputElement | null {
  const candidates = [...targets]
    .map((target) => ({ target, field: target.field() }))
    .filter((candidate): candidate is { target: SearchTarget; field: HTMLInputElement } => reachable(candidate.field))
    .map((candidate) => ({ ...candidate, depth: sharedDepth(candidate.field, active) }));
  candidates.sort(preferred);
  return candidates[0]?.field ?? null;
}

function focusField(field: HTMLInputElement) {
  field.focus();
  field.select();
}

function updateHints(): void {
  const active = activeSearchField();
  if (!active) {
    return;
  }

  for (const target of targets) {
    target.showHint(target.field() === active);
  }
}

function onKeyDown(event: KeyboardEvent) {
  if (event.defaultPrevented || event.isComposing || !isSearchShortcut(event)) {
    return;
  }

  const origin = event.target instanceof Element ? event.target : null;
  if (origin?.closest(ownFindSelector)) {
    return;
  }

  const field = activeSearchField();
  if (!field) {
    return;
  }

  event.preventDefault();
  const target = [...targets].find((candidate) => candidate.field() === field);
  if (field.closest("[inert]") && target) {
    target.expand()(field.matches(paneSearchSelector) ? focusPaneSearch : () => focusField(field));
    return;
  }

  focusField(field);
}

function register(target: SearchTarget): () => void {
  if (targets.size === 0) {
    window.addEventListener("keydown", onKeyDown);
    document.addEventListener("focusin", updateHints);
  }
  targets.add(target);
  updateHints();
  return () => {
    targets.delete(target);
    if (targets.size === 0) {
      window.removeEventListener("keydown", onKeyDown);
      document.removeEventListener("focusin", updateHints);
      return;
    }
    updateHints();
  };
}

export function useSearchShortcut(inputRef: RefObject<HTMLInputElement | null>, { primary = false }: SearchShortcutOptions = {}): boolean {
  const [hintShown, setHintShown] = useState(false);
  const { expand } = usePane();
  const expandRef = useRef(expand);

  useLayoutEffect(() => {
    expandRef.current = expand;
  }, [expand]);

  useLayoutEffect(() => {
    registrations += 1;
    return register({ field: () => inputRef.current, expand: () => expandRef.current, primary, order: registrations, showHint: setHintShown });
  }, [inputRef, primary]);

  return hintShown;
}
