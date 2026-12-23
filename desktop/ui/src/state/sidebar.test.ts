import { renderHook, act } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { uiStore } from "./stores";
import {
  expandPane,
  hideNarrowPane,
  overlapNavHiddenStore,
  paneHiddenStore,
  resetSidebars,
  setNarrowWindow,
  setOverlapNavHidden,
  togglePane,
  toggleSidebar,
  usePaneHidden,
  useRailCollapsed
} from "./sidebar";

afterEach(() => {
  resetSidebars({ narrow: false });
  uiStore.set((current) => ({ ...current, sidebarHidden: false }));
  window.localStorage.clear();
});

describe("sidebar", () => {
  it("narrow_window_should_collapse_rail_and_pane_and_restore_them_when_wider", () => {
    const rail = renderHook(() => useRailCollapsed());
    const pane = renderHook(() => usePaneHidden());
    expect(rail.result.current).toBe(false);
    expect(pane.result.current).toBe(false);

    act(() => setNarrowWindow(true));
    expect(rail.result.current).toBe(true);
    expect(pane.result.current).toBe(true);

    act(() => setNarrowWindow(false));
    expect(rail.result.current).toBe(false);
    expect(pane.result.current).toBe(false);
  });

  it("toggling_while_narrow_should_open_temporarily_without_changing_the_saved_choice", () => {
    const rail = renderHook(() => useRailCollapsed());
    const pane = renderHook(() => usePaneHidden());
    act(() => setNarrowWindow(true));

    act(() => {
      toggleSidebar();
      togglePane();
    });
    expect(rail.result.current).toBe(false);
    expect(pane.result.current).toBe(false);
    expect(uiStore.get().sidebarHidden).toBe(false);
    expect(paneHiddenStore.get()).toBe(false);

    act(() => setNarrowWindow(false));
    act(() => setNarrowWindow(true));
    expect(rail.result.current).toBe(true);
    expect(pane.result.current).toBe(true);
  });

  it("manual_collapse_should_stay_when_the_window_gets_wider", () => {
    const rail = renderHook(() => useRailCollapsed());
    const pane = renderHook(() => usePaneHidden());
    act(() => {
      toggleSidebar();
      togglePane();
    });
    expect(window.localStorage.getItem("laneforge.sidebarCollapsed")).toBe("true");
    expect(window.localStorage.getItem("laneforge.paneCollapsed")).toBe("true");

    act(() => setNarrowWindow(true));
    act(() => setNarrowWindow(false));
    expect(rail.result.current).toBe(true);
    expect(pane.result.current).toBe(true);
  });

  it("overlap_nav_should_keep_its_own_saved_choice_apart_from_the_page_sidebar", () => {
    act(() => setOverlapNavHidden(true));
    expect(overlapNavHiddenStore.get()).toBe(true);
    expect(paneHiddenStore.get()).toBe(false);
    expect(window.localStorage.getItem("laneforge.overlapNavCollapsed")).toBe("true");
    expect(window.localStorage.getItem("laneforge.paneCollapsed")).toBeNull();

    act(() => togglePane());
    expect(overlapNavHiddenStore.get()).toBe(true);
    expect(paneHiddenStore.get()).toBe(true);

    act(() => setOverlapNavHidden(false));
    expect(overlapNavHiddenStore.get()).toBe(false);
    expect(paneHiddenStore.get()).toBe(true);
    expect(window.localStorage.getItem("laneforge.overlapNavCollapsed")).toBe("false");
  });

  it("expand_pane_should_open_the_collapsed_pane_and_remember_it", () => {
    const pane = renderHook(() => usePaneHidden());
    act(() => togglePane());
    expect(pane.result.current).toBe(true);

    act(() => expandPane());
    expect(pane.result.current).toBe(false);
    expect(window.localStorage.getItem("laneforge.paneCollapsed")).toBe("false");
  });

  it("expand_pane_while_narrow_should_open_the_overlay_without_changing_the_saved_choice", () => {
    const pane = renderHook(() => usePaneHidden());
    act(() => setNarrowWindow(true));

    act(() => expandPane());
    expect(pane.result.current).toBe(false);
    expect(window.localStorage.getItem("laneforge.paneCollapsed")).toBeNull();
  });

  it("hide_narrow_pane_should_close_the_overlay_and_keep_the_saved_choice", () => {
    const pane = renderHook(() => usePaneHidden());
    act(() => setNarrowWindow(true));
    act(() => expandPane());

    act(() => hideNarrowPane());
    expect(pane.result.current).toBe(true);
    act(() => hideNarrowPane());
    expect(pane.result.current).toBe(true);

    act(() => setNarrowWindow(false));
    expect(pane.result.current).toBe(false);
    expect(window.localStorage.getItem("laneforge.paneCollapsed")).toBeNull();
  });
});
