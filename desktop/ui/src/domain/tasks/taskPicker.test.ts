import { describe, expect, it } from "vitest";
import { followPrefill, pickableTasks, taskBranchKey, taskLaneName } from "./taskPicker";
import { task } from "./taskFixtures";

const tasks = [
  task({ id: "linked", number: 1, key: "API-1", title: "Linked work", laneIds: ["lane-1"], updatedAt: "2026-12-18T12:00:00Z" }),
  task({ id: "older", number: 2, key: "API-2", title: "Older open task", status: "todo", updatedAt: "2026-12-18T08:00:00Z" }),
  task({ id: "newer", number: 3, key: "API-3", title: "Newer open task", status: "in-progress", updatedAt: "2026-12-18T10:00:00Z" }),
  task({ id: "done", number: 4, key: "API-4", title: "Finished login", status: "done" }),
  task({ id: "cancelled", number: 5, key: "API-5", title: "Dropped login", status: "cancelled" }),
  task({ id: "other", repositoryId: "repo-2", number: 1, key: "WEB-1", title: "Other repository" })
];

describe("pickableTasks", () => {
  it("lists_open_tasks_of_the_repository_with_laneless_tasks_first", () => {
    expect(pickableTasks(tasks, "repo-1", "").map((candidate) => candidate.id)).toEqual(["newer", "older", "linked"]);
  });

  it("finds_done_and_cancelled_tasks_only_through_search", () => {
    expect(pickableTasks(tasks, "repo-1", "login").map((candidate) => candidate.id)).toEqual(["cancelled", "done"]);
  });

  it("matches_the_task_key", () => {
    expect(pickableTasks(tasks, "repo-1", "api-2").map((candidate) => candidate.id)).toEqual(["older"]);
  });

  it("puts_open_matches_before_closed_ones", () => {
    expect(pickableTasks(tasks, "repo-1", "o").map((candidate) => candidate.id)).toEqual(["newer", "older", "linked", "cancelled", "done"]);
  });
});

describe("taskLaneName", () => {
  it("uses_the_task_title_as_the_lane_name", () => {
    expect(taskLaneName(task({ key: "API-12", title: "Fix OAuth token refresh!" }))).toBe("Fix OAuth token refresh!");
  });

  it("cuts_long_titles_to_80_characters", () => {
    const name = taskLaneName(task({ key: "API-1", title: "word ".repeat(40) }));
    expect(name.length).toBeLessThanOrEqual(80);
    expect(name.startsWith("word word")).toBe(true);
  });

  it("falls_back_to_the_key_when_the_title_is_not_a_valid_name", () => {
    expect(taskLaneName(task({ key: null, number: 9, title: "main" }))).toBe("task-9");
    expect(taskLaneName(task({ key: "API-3", number: 3, title: "  " }))).toBe("API-3");
  });
});

describe("taskBranchKey", () => {
  it("uses_the_key_or_the_task_number", () => {
    expect(taskBranchKey(task({ key: "API-12", number: 12 }))).toBe("API-12");
    expect(taskBranchKey(task({ key: null, number: 7 }))).toBe("task-7");
  });
});

describe("followPrefill", () => {
  it("fills_an_empty_name", () => {
    expect(followPrefill("", "old", "next")).toBe("next");
  });

  it("replaces_a_name_that_still_equals_the_previous_prefill", () => {
    expect(followPrefill("old", "old", "next")).toBe("next");
  });

  it("keeps_a_typed_name", () => {
    expect(followPrefill("typed", "old", "next")).toBe("typed");
    expect(followPrefill("typed", null, "next")).toBe("typed");
  });
});
