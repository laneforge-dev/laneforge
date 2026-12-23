import { describe, expect, it } from "vitest";
import { activeTaskFilterCount, clearTaskFilters, emptyTaskFilter, type TaskFilter } from "./taskFilter";

const busy: TaskFilter = { repositoryId: "repo-1", labels: ["auth", "ui"], priorities: ["high"], search: "token", onlyNeedsYou: true };

describe("activeTaskFilterCount", () => {
  it("counts_every_chosen_value_but_not_the_search", () => {
    expect(activeTaskFilterCount(busy, true)).toBe(5);
    expect(activeTaskFilterCount({ ...emptyTaskFilter, search: "token" }, true)).toBe(0);
  });

  it("ignores_a_fixed_repository", () => {
    expect(activeTaskFilterCount(busy, false)).toBe(4);
  });
});

describe("clearTaskFilters", () => {
  it("resets_every_filter_and_keeps_the_search", () => {
    expect(clearTaskFilters(busy, true)).toEqual({ ...emptyTaskFilter, search: "token" });
  });

  it("keeps_a_fixed_repository", () => {
    expect(clearTaskFilters(busy, false)).toEqual({ ...emptyTaskFilter, repositoryId: "repo-1", search: "token" });
  });
});
