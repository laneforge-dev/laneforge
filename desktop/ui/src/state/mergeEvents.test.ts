import { describe, expect, it } from "vitest";
import { event } from "../test/fixtures";
import { mergeEvents } from "./mergeEvents";

function sequences(items: { sequence: number }[]): number[] {
  return items.map((item) => item.sequence);
}

describe("mergeEvents", () => {
  it("appends_newer_events_without_reordering", () => {
    expect(sequences(mergeEvents([event(1), event(2)], [event(3), event(4)]))).toEqual([1, 2, 3, 4]);
  });

  it("keeps_the_existing_list_when_nothing_arrives", () => {
    const existing = [event(1)];
    expect(mergeEvents(existing, [])).toBe(existing);
  });

  it("replaces_an_event_with_the_same_sequence", () => {
    const merged = mergeEvents([event(1, { text: "old" }), event(2)], [event(2, { text: "new" })]);
    expect(merged.map((item) => item.text)).toEqual(["old", "new"]);
  });

  it("sorts_older_events_in_front", () => {
    expect(sequences(mergeEvents([event(5), event(6)], [event(3), event(4)]))).toEqual([3, 4, 5, 6]);
  });
});
