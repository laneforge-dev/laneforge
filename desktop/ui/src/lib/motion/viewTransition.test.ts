import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { motionDuration } from "./tokens";
import { isViewTransitionRunning, runViewTransition, sharedElementName, type ViewTransitionPlan } from "./viewTransition";

interface FakeTransition {
  finish: () => void;
  skipTransition: ReturnType<typeof vi.fn>;
}

const plan: ViewTransitionPlan = { direction: "forward", region: "inner", sharedElement: "lane:repo/lane" };
let transitions: FakeTransition[] = [];
let namesDuringCapture: string[] = [];
let namesAfterUpdate: string[] = [];

function namedElements(): string[] {
  return Array.from(document.querySelectorAll<HTMLElement>("*"))
    .map((element) => element.style.viewTransitionName)
    .filter(Boolean);
}

function reducedMotion(matches: boolean) {
  vi.stubGlobal("matchMedia", (query: string) => ({ matches: matches && query.includes("prefers-reduced-motion"), media: query, addEventListener() {}, removeEventListener() {} }));
}

function startViewTransition(update: () => void) {
  namesDuringCapture = namedElements();
  let finish = () => undefined as void;
  const finished = new Promise<void>((resolve) => {
    finish = resolve;
  });
  const transition = { finish, skipTransition: vi.fn(), finished, ready: Promise.resolve(), updateCallbackDone: Promise.resolve() };
  transitions.push(transition);
  queueMicrotask(() => {
    update();
    namesAfterUpdate = namedElements();
  });
  return transition;
}

function page(content: string) {
  document.body.innerHTML = `<div data-page-transition="page">${content}</div>`;
}

beforeEach(() => {
  transitions = [];
  namesDuringCapture = [];
  namesAfterUpdate = [];
  reducedMotion(false);
  Object.defineProperty(document, "startViewTransition", { configurable: true, value: startViewTransition });
  vi.spyOn(HTMLElement.prototype, "getClientRects").mockReturnValue([{}] as unknown as DOMRectList);
});

afterEach(async () => {
  transitions.forEach((transition) => transition.finish());
  await Promise.resolve();
  await Promise.resolve();
  Reflect.deleteProperty(document, "startViewTransition");
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  document.body.innerHTML = "";
});

describe("runViewTransition", () => {
  it("names_the_page_and_the_shared_element_on_both_sides_and_clears_them_after", async () => {
    page(`<span data-shared-element="lane:repo/lane">row</span>`);

    runViewTransition(() => page(`<h2 data-shared-element="lane:repo/lane">title</h2>`), plan);
    expect(document.documentElement).toHaveAttribute("data-nav-direction", "forward");
    expect(namesDuringCapture).toEqual(["lf-page", sharedElementName("lane:repo/lane")]);

    await Promise.resolve();
    expect(namesAfterUpdate).toEqual(["lf-page", sharedElementName("lane:repo/lane")]);
    expect(document.querySelector("h2")?.style.viewTransitionName).toBe(sharedElementName("lane:repo/lane"));

    transitions[0].finish();
    await Promise.resolve();
    await Promise.resolve();
    expect(namedElements()).toEqual([]);
    expect(document.documentElement).not.toHaveAttribute("data-nav-direction");
    expect(isViewTransitionRunning()).toBe(false);
  });

  it("names_only_the_innermost_regions_inside_a_section", () => {
    document.body.innerHTML = `<div data-page-transition="page"><div data-page-transition="header"></div><div data-page-transition="page"></div></div>`;

    runViewTransition(() => undefined, { ...plan, sharedElement: null });

    expect(namesDuringCapture).toEqual(["lf-header", "lf-page"]);
  });

  it("skips_a_running_transition_and_applies_the_next_update_at_once", () => {
    page("");
    const second = vi.fn();
    runViewTransition(() => undefined, plan);

    runViewTransition(second, plan);

    expect(transitions).toHaveLength(1);
    expect(transitions[0].skipTransition).toHaveBeenCalled();
    expect(second).toHaveBeenCalledTimes(1);
  });

  it("never_holds_navigation_when_the_browser_does_not_capture_in_time", () => {
    vi.useFakeTimers();
    const update = vi.fn();
    let release = () => undefined as void;
    const finished = new Promise<void>((resolve) => {
      release = resolve;
    });
    const stalled = { skipTransition: vi.fn(() => release()), finished, ready: Promise.resolve() };
    Object.defineProperty(document, "startViewTransition", { configurable: true, value: () => stalled });
    page("");

    runViewTransition(update, plan);
    expect(update).not.toHaveBeenCalled();
    vi.advanceTimersByTime(motionDuration.fast);

    expect(stalled.skipTransition).toHaveBeenCalled();
    expect(update).toHaveBeenCalledTimes(1);
    vi.useRealTimers();
  });

  it("updates_instantly_when_the_user_prefers_reduced_motion", () => {
    reducedMotion(true);
    const update = vi.fn();

    runViewTransition(update, plan);

    expect(update).toHaveBeenCalledTimes(1);
    expect(transitions).toHaveLength(0);
  });

  it("updates_instantly_without_view_transition_support", () => {
    Reflect.deleteProperty(document, "startViewTransition");
    const update = vi.fn();

    runViewTransition(update, plan);

    expect(update).toHaveBeenCalledTimes(1);
  });
});
