import type { RefObject } from "react";
import { useEnterOnChange, type EnterMotion } from "./playEnter";
import { prefersReducedMotion } from "./reducedMotion";
import { motionDuration, type MotionDuration } from "./tokens";

export type TransitionDirection = "forward" | "back" | "none";
export type TransitionRegion = "outer" | "inner";

export interface ViewTransitionPlan {
  direction: TransitionDirection;
  region: TransitionRegion;
  sharedElement: string | null;
}

export const transitionRegionAttribute = "data-page-transition";
export const sharedElementAttribute = "data-shared-element";
export const transitionDirectionAttribute = "data-nav-direction";

const regionSelector = `[${transitionRegionAttribute}]`;
const captureDeadlineMs = motionDuration.fast;

let active: ViewTransition | null = null;

function canStartViewTransition(): boolean {
  return (
    typeof document !== "undefined" &&
    typeof document.startViewTransition === "function" &&
    document.visibilityState !== "hidden" &&
    !prefersReducedMotion()
  );
}

function transitionRegions(region: TransitionRegion): HTMLElement[] {
  const all = Array.from(document.querySelectorAll<HTMLElement>(regionSelector));
  return region === "outer"
    ? all.filter((element) => !element.parentElement?.closest(regionSelector))
    : all.filter((element) => !element.querySelector(regionSelector));
}

function regionName(element: HTMLElement): string {
  return `lf-${element.getAttribute(transitionRegionAttribute) || "page"}`;
}

export function sharedElementName(key: string): string {
  return `lf-shared-${key.replace(/[^a-zA-Z0-9_-]/g, "_")}`;
}

function sharedElement(key: string): HTMLElement | null {
  for (const element of document.querySelectorAll<HTMLElement>(`[${sharedElementAttribute}]`)) {
    if (element.getAttribute(sharedElementAttribute) === key && element.getClientRects().length > 0) {
      return element;
    }
  }
  return null;
}

class TransitionNames {
  private readonly named = new Map<HTMLElement, string>();

  name(element: HTMLElement | null, name: string): void {
    if (!element || [...this.named.values()].includes(name)) {
      return;
    }
    element.style.viewTransitionName = name;
    this.named.set(element, name);
  }

  nameAll(plan: ViewTransitionPlan): void {
    for (const element of transitionRegions(plan.region)) {
      this.name(element, regionName(element));
    }
    if (plan.sharedElement) {
      this.name(sharedElement(plan.sharedElement), sharedElementName(plan.sharedElement));
    }
  }

  clear(): void {
    for (const element of this.named.keys()) {
      element.style.viewTransitionName = "";
    }
    this.named.clear();
  }
}

export function isViewTransitionRunning(): boolean {
  return active !== null;
}

function withoutViewTransition(): boolean {
  return !isViewTransitionRunning();
}

export function useEnterWithoutViewTransition(target: RefObject<Element | null>, value: unknown, motion: EnterMotion, duration: MotionDuration = "base"): void {
  useEnterOnChange(target, value, motion, duration, withoutViewTransition);
}

export function runViewTransition(update: () => void, plan: ViewTransitionPlan): void {
  if (active) {
    active.skipTransition();
    update();
    return;
  }
  if (!canStartViewTransition()) {
    update();
    return;
  }

  const root = document.documentElement;
  const names = new TransitionNames();
  names.nameAll(plan);
  root.setAttribute(transitionDirectionAttribute, plan.direction);
  let updated = false;
  const applyUpdate = () => {
    if (updated) {
      return;
    }
    updated = true;
    window.clearTimeout(deadline);
    names.clear();
    update();
    names.nameAll(plan);
  };
  const transition = document.startViewTransition(applyUpdate);
  active = transition;
  const deadline = window.setTimeout(() => {
    if (!updated) {
      transition.skipTransition();
      applyUpdate();
      names.clear();
    }
  }, captureDeadlineMs);

  const finish = () => {
    window.clearTimeout(deadline);
    names.clear();
    if (active === transition) {
      active = null;
      root.removeAttribute(transitionDirectionAttribute);
    }
  };
  transition.finished.then(finish, finish);
  transition.ready.catch(() => undefined);
}
