import { describe, expect, it } from "vitest";
import { event, session } from "../../test/fixtures";
import { task } from "../../domain/tasks/taskFixtures";
import { eventsSinceClear, sessionBarTitle } from "./sessionBarTitle";

describe("sessionBarTitle", () => {
  const run = session({ laneId: "lane-1", title: "Create a file notes.md. Then stop. Do nothing" });

  it("shows_the_linked_task_titles_instead_of_the_first_prompt", () => {
    const tasks = [task({ id: "b", number: 2, key: "AL-2", title: "Write docs", laneIds: ["lane-1"] }), task({ id: "a", number: 1, key: "AL-1", title: "Add multiply helper", laneIds: ["lane-1"] })];

    expect(sessionBarTitle(run, tasks, [])).toBe("AL-1 Add multiply helper · AL-2 Write docs");
  });

  it("marks_a_title_cut_from_a_longer_prompt_with_an_ellipsis", () => {
    const events = [event(1, { kind: "Prompt", text: "Create a file notes.md. Then stop. Do nothing else." })];

    expect(sessionBarTitle(run, [], events)).toBe("Create a file notes.md. Then stop. Do nothing…");
    expect(sessionBarTitle(run, [], [])).toBe("Create a file notes.md. Then stop. Do nothing");
  });

  it("starts_over_after_the_session_was_cleared", () => {
    const before = [event(1, { kind: "Prompt", text: "Create a file notes.md." }), event(2, { kind: "Cleared" })];

    expect(sessionBarTitle(run, [], before)).toBe("New session");
    expect(sessionBarTitle(run, [], [...before, event(3, { kind: "Prompt", text: "Rename the helper\nand its tests" })])).toBe("Rename the helper");
    expect(eventsSinceClear([...before, event(3, { kind: "Text", text: "ok" })]).map((entry) => entry.sequence)).toEqual([3]);
  });
});
