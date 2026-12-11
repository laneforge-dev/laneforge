import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { canGoBack, canGoForward, goBack, goForward, navigate, navigationStore, resetNavigation, startNavigation } from "./navigationService";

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

  it("navigate_should_ignore_the_route_that_is_already_open", () => {
    navigate({ name: "repositories", repositoryId: null });

    expect(navigationStore.get().entries).toEqual(["#/repositories"]);
  });
});
