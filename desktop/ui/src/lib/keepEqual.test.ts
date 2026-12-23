import { describe, expect, it } from "vitest";
import { keepEqual, keepEqualItems, keepEqualSelector } from "./keepEqual";

describe("keepEqual", () => {
  it("keeps_the_previous_value_when_the_next_one_is_equal", () => {
    const previous = { files: [{ path: "a.ts" }], states: new Set(["open"]) };

    expect(keepEqual(previous, { files: [{ path: "a.ts" }], states: new Set(["open"]) })).toBe(previous);
  });

  it.each([
    [{ files: ["a.ts"] }, { files: ["b.ts"] }],
    [{ files: ["a.ts"] }, { files: ["a.ts", "b.ts"] }],
    [{ name: undefined }, { title: undefined }],
    [new Set(["a"]), new Set(["b"])],
    [new Map([["a", 1]]), new Map([["a", 1]])]
  ])("takes_the_next_value_when_%o_becomes_%o", (previous, next) => {
    expect(keepEqual<unknown>(previous, next)).toBe(next);
  });

  it("keeps_equal_items_by_key_when_the_order_changes", () => {
    const first = { id: "a", count: 1 };
    const second = { id: "b", count: 1 };

    const items = keepEqualItems([first, second], [{ id: "b", count: 1 }, { id: "a", count: 2 }], (item) => item.id);

    expect(items[0]).toBe(second);
    expect(items[1]).toEqual({ id: "a", count: 2 });
  });

  it("keeps_the_selected_value_while_it_stays_equal", () => {
    const select = keepEqualSelector((state: { names: string[] }) => ({ count: state.names.length }));
    const first = select({ names: ["a"] });

    expect(select({ names: ["b"] })).toBe(first);
    expect(select({ names: ["a", "b"] })).toEqual({ count: 2 });
  });
});
