import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { canGoBack, canGoForward, goBack, goForward, navigate, navigationStore, resetNavigation, restoreLastRoute, startNavigation } from "./navigationService";

describe("navigationService", () => {
  let stop: () => void = () => {};

  beforeEach(() => {
    window.location.hash = "#/repositories";
    resetNavigation();
    stop = startNavigation();
  });

  afterEach(() => stop());

  it("back_and_forward_should_move_through_visited_routes", () => {
    navigate({ name: "settings" });
    navigate({ name: "session", id: "a1" });

    goBack();
    expect(window.location.hash).toBe("#/settings");
    goBack();
    expect(window.location.hash).toBe("#/repositories");
    expect(canGoBack()).toBe(false);

    goForward();
    expect(window.location.hash).toBe("#/settings");
    expect(canGoForward()).toBe(true);
  });

  it("navigate_should_drop_forward_entries_after_going_back", () => {
    navigate({ name: "settings" });
    goBack();
    navigate({ name: "session", id: "a2" });

    expect(navigationStore.get().entries).toEqual(["#/repositories", "#/sessions/a2"]);
    expect(canGoForward()).toBe(false);
  });

  it("os_back_should_move_through_the_stack_instead_of_pushing", () => {
    navigate({ name: "settings" });
    navigate({ name: "tasks" });

    window.location.hash = "#/settings";
    window.dispatchEvent(new HashChangeEvent("hashchange"));

    expect(navigationStore.get()).toEqual({ entries: ["#/repositories", "#/settings", "#/tasks"], index: 1 });
    goBack();
    expect(window.location.hash).toBe("#/repositories");
  });

  it("navigate_should_ignore_the_route_that_is_already_open", () => {
    navigate({ name: "repositories", repositoryId: null });

    expect(navigationStore.get().entries).toEqual(["#/repositories"]);
  });

  it("restores_the_last_page_after_a_restart", () => {
    const stop = startNavigation();
    navigate({ name: "lane", repositoryId: "r1", laneId: "l1", view: "chat", path: null });
    stop();
    window.location.hash = "";
    resetNavigation();

    restoreLastRoute();

    expect(window.location.hash).toBe("#/repositories/r1/lanes/l1");
    expect(navigationStore.get()).toEqual({ entries: ["#/repositories/r1/lanes/l1"], index: 0 });
  });

  it("keeps_an_explicit_link_over_the_last_page", () => {
    const stop = startNavigation();
    navigate({ name: "settings" });
    stop();
    window.location.hash = "#/tasks";

    restoreLastRoute();

    expect(window.location.hash).toBe("#/tasks");
  });
});
