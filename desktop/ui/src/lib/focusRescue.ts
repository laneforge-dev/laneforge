import { useCallback, useRef, type RefCallback } from "react";
import { focusQuietly, lastInputWasPointer } from "./inputModality";

type FocusResolver = () => HTMLElement | null | undefined;

interface FocusRecord {
  element: HTMLElement;
  hash: string;
  resolvers: FocusResolver[];
}

const fallbackAttribute = "data-focus-fallback";
const historyLimit = 8;
const takeOverLimitMs = 3000;
const resolvers = new WeakMap<Element, FocusResolver>();
const focusableSelector = [
  "button:not([disabled])",
  "a[href]",
  "input:not([disabled]):not([type='hidden'])",
  "select:not([disabled])",
  "textarea:not([disabled])",
  "[tabindex]:not([tabindex='-1'])",
  "[contenteditable]:not([contenteditable='false'])"
].join(", ");

let history: FocusRecord[] = [];
let abandoned: { record: FocusRecord; at: number; adopted: HTMLElement | null } | null = null;
let pageFallback: () => void = () => undefined;
let rescueScheduled = false;
let observer: MutationObserver | null = null;

function isPresent(element: Element | null | undefined): element is HTMLElement {
  if (!(element instanceof HTMLElement) || !element.isConnected || element.closest("[inert], [hidden]") !== null) {
    return false;
  }
  return typeof element.checkVisibility === "function" ? element.checkVisibility() : true;
}

function canTakeFocus(element: Element | null | undefined): element is HTMLElement {
  return isPresent(element) && !("disabled" in element && element.disabled === true);
}

export function firstFocusable(container: ParentNode | null | undefined): HTMLElement | null {
  if (!container) {
    return null;
  }
  for (const candidate of container.querySelectorAll<HTMLElement>(focusableSelector)) {
    if (canTakeFocus(candidate)) {
      return candidate;
    }
  }
  return null;
}

export function focusWithModality(element: HTMLElement): void {
  if (abandoned && focusIsLost()) {
    abandoned.adopted = element;
  }
  if (lastInputWasPointer()) {
    focusQuietly(element);
  } else {
    element.focus({ focusVisible: true } as FocusOptions);
  }
}

export function focusFirstAvailable(...candidates: FocusResolver[]): boolean {
  for (const resolve of candidates) {
    const target = resolve();
    if (canTakeFocus(target)) {
      focusWithModality(target);
      return true;
    }
  }
  return false;
}

export function registerFocusFallback(element: HTMLElement, resolve: FocusResolver): () => void {
  resolvers.set(element, resolve);
  element.setAttribute(fallbackAttribute, "");
  return () => {
    if (resolvers.get(element) === resolve) {
      resolvers.delete(element);
      element.removeAttribute(fallbackAttribute);
    }
  };
}

export function useFocusFallback<T extends HTMLElement>(resolve: (host: T) => HTMLElement | null | undefined): RefCallback<T> {
  const latest = useRef(resolve);
  latest.current = resolve;
  return useCallback((element: T | null) => (element ? registerFocusFallback(element, () => latest.current(element)) : undefined), []);
}

export function setPageFocusFallback(fallback: () => void): () => void {
  pageFallback = fallback;
  return () => {
    if (pageFallback === fallback) {
      pageFallback = () => undefined;
    }
  };
}

function fallbacksOf(element: HTMLElement): FocusResolver[] {
  const found: FocusResolver[] = [];
  for (let host = element.closest(`[${fallbackAttribute}]`); host; host = host.parentElement?.closest(`[${fallbackAttribute}]`) ?? null) {
    const resolve = resolvers.get(host);
    if (resolve) {
      found.push(resolve);
    }
  }
  return found;
}

function remember(element: HTMLElement): void {
  history = [...history.filter((record) => record.element !== element), { element, hash: window.location.hash, resolvers: fallbacksOf(element) }].slice(-historyLimit);
}

function focusIsLost(): boolean {
  const active = document.activeElement;
  return active === null || active === document.body;
}

function restoreTarget(lost: FocusRecord): HTMLElement | null {
  for (const resolve of lost.resolvers) {
    const target = resolve();
    if (canTakeFocus(target)) {
      return target;
    }
  }
  for (let index = history.length - 2; index >= 0; index -= 1) {
    const record = history[index];
    if (record.hash === lost.hash && canTakeFocus(record.element)) {
      return record.element;
    }
  }
  return null;
}

function rescueFocus(): void {
  rescueScheduled = false;
  const lost = history.at(-1);
  if (!lost || !focusIsLost() || isPresent(lost.element)) {
    return;
  }

  abandoned = { record: lost, at: performance.now(), adopted: null };
  const target = lost.hash === window.location.hash ? restoreTarget(lost) : null;
  if (target) {
    focusWithModality(target);
  } else {
    pageFallback();
  }
}

export function takeOverLostTextFocus(successor: HTMLElement): void {
  const rescued = abandoned && performance.now() - abandoned.at < takeOverLimitMs ? abandoned : null;
  const lost = rescued?.record ?? history.at(-1);
  if (!(lost?.element instanceof HTMLTextAreaElement) || isPresent(lost.element) || lost.hash !== window.location.hash) {
    return;
  }

  if (focusIsLost() || (rescued?.adopted && rescued.adopted === document.activeElement)) {
    abandoned = null;
    successor.focus();
  }
}

function scheduleRescue(): void {
  if (rescueScheduled || history.length === 0 || !focusIsLost()) {
    return;
  }
  rescueScheduled = true;
  afterOtherFocusManagers(rescueFocus);
}

function afterOtherFocusManagers(run: () => void): void {
  setTimeout(() => {
    if (typeof requestAnimationFrame === "undefined") {
      setTimeout(run);
      return;
    }
    requestAnimationFrame(() => setTimeout(run));
  });
}

function onFocusIn(event: FocusEvent): void {
  if (event.target instanceof HTMLElement && event.target !== document.body) {
    remember(event.target);
  }
}

export function startFocusRescue(): () => void {
  if (observer || typeof document === "undefined") {
    return () => undefined;
  }

  observer = new MutationObserver(scheduleRescue);
  observer.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ["inert", "hidden"] });
  document.addEventListener("focusin", onFocusIn, true);
  document.addEventListener("focusout", scheduleRescue, true);
  return () => {
    observer?.disconnect();
    observer = null;
    history = [];
    abandoned = null;
    document.removeEventListener("focusin", onFocusIn, true);
    document.removeEventListener("focusout", scheduleRescue, true);
  };
}
