import { beforeEach, describe, expect, it } from "vitest";
import { resetNavigation } from "./navigationService";
import { limitsPanelStore } from "../state/limitsPanel";
import { normaliseHash } from "./useRoute";

describe("normaliseHash", () => {
  beforeEach(() => {
    window.location.hash = "#/home";
    resetNavigation();
    limitsPanelStore.set(false);
  });

  it.each([
    ["#/foo", "#/home"],
    ["#/radar/r1", "#/repositories/r1"],
    ["#/agents", "#/repositories"],
    ["#/tasks/%E0%A4%A", "#/home"]
  ])("replaces_%s_with_%s", (hash, expected) => {
    window.location.hash = hash;

    normaliseHash();

    expect(window.location.hash).toBe(expected);
  });

  it.each(["#/usage", "#/usage/spend", "#/usage/savings", "#/usage/limits", "#/costs", "#/limits"])("redirects_%s_home_and_opens_the_limits_panel", (hash) => {
    window.location.hash = hash;

    normaliseHash();

    expect(window.location.hash).toBe("#/home");
    expect(limitsPanelStore.get()).toBe(true);
  });

  it("keeps_the_limits_panel_closed_for_other_redirects", () => {
    window.location.hash = "#/radar/r1";

    normaliseHash();

    expect(limitsPanelStore.get()).toBe(false);
  });

  it("keeps_canonical_hashes", () => {
    window.location.hash = "#/tasks/task-1";

    normaliseHash();

    expect(window.location.hash).toBe("#/tasks/task-1");
  });
});
