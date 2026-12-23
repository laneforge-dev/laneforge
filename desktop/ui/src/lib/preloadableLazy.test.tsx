import { act, render, screen } from "@testing-library/react";
import { Suspense } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { preloadableLazy, whenIdle } from "./preloadableLazy";

function Greeting({ name }: { name: string }) {
  return <p>Hello {name}</p>;
}

function renderInSuspense(element: React.ReactNode) {
  return render(<Suspense fallback={<p>Loading</p>}>{element}</Suspense>);
}

describe("preloadableLazy", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.useRealTimers();
  });

  it("preloaded_component_should_render_without_suspending", async () => {
    const Page = preloadableLazy(() => Promise.resolve(Greeting));
    await Page.preload();

    renderInSuspense(<Page name="Ada" />);

    expect(screen.getByText("Hello Ada")).toBeInTheDocument();
    expect(screen.queryByText("Loading")).not.toBeInTheDocument();
  });

  it("component_that_was_not_preloaded_should_show_the_fallback_until_it_loads", async () => {
    const load = vi.fn(() => Promise.resolve(Greeting));
    const Page = preloadableLazy(load);

    renderInSuspense(<Page name="Ada" />);

    expect(screen.getByText("Loading")).toBeInTheDocument();
    expect(await screen.findByText("Hello Ada")).toBeInTheDocument();
    expect(load).toHaveBeenCalledTimes(1);
  });

  it("preload_should_load_the_module_once", async () => {
    const load = vi.fn(() => Promise.resolve(Greeting));
    const Page = preloadableLazy(load);

    await Promise.all([Page.preload(), Page.preload()]);
    renderInSuspense(<Page name="Ada" />);

    expect(load).toHaveBeenCalledTimes(1);
  });

  it("failed_preload_should_be_retried_on_the_next_preload", async () => {
    const load = vi.fn<() => Promise<typeof Greeting>>().mockRejectedValueOnce(new Error("offline")).mockResolvedValueOnce(Greeting);
    const Page = preloadableLazy(load);

    await expect(Page.preload()).rejects.toThrow("offline");
    await expect(Page.preload()).resolves.toBe(Greeting);
    expect(load).toHaveBeenCalledTimes(2);
  });
});

describe("whenIdle", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.useRealTimers();
  });

  it("should_run_the_callback_when_the_browser_is_idle", () => {
    const callbacks: (() => void)[] = [];
    vi.stubGlobal("requestIdleCallback", (callback: () => void) => callbacks.push(callback));
    vi.stubGlobal("cancelIdleCallback", vi.fn());
    const callback = vi.fn();

    whenIdle(callback);
    expect(callback).not.toHaveBeenCalled();

    act(() => callbacks.forEach((idle) => idle()));
    expect(callback).toHaveBeenCalledTimes(1);
  });

  it("without_idle_callbacks_should_fall_back_to_a_timer", () => {
    vi.useFakeTimers();
    vi.stubGlobal("requestIdleCallback", undefined);
    const callback = vi.fn();

    whenIdle(callback, 200);
    vi.advanceTimersByTime(199);
    expect(callback).not.toHaveBeenCalled();
    vi.advanceTimersByTime(1);
    expect(callback).toHaveBeenCalledTimes(1);
  });

  it("cancel_should_stop_the_pending_callback", () => {
    vi.useFakeTimers();
    vi.stubGlobal("requestIdleCallback", undefined);
    const callback = vi.fn();

    const cancel = whenIdle(callback, 200);
    cancel();
    vi.advanceTimersByTime(500);
    expect(callback).not.toHaveBeenCalled();
  });
});
