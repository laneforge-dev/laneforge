import { describe, expect, it } from "vitest";
import { horizontalOverflowOf } from "./useHorizontalOverflow";

describe("horizontalOverflowOf", () => {
  it("reports_nothing_when_the_content_fits", () => {
    expect(horizontalOverflowOf({ scrollLeft: 0, scrollWidth: 800, clientWidth: 800 })).toEqual({ before: false, after: false });
  });

  it("reports_hidden_content_after_the_visible_part", () => {
    expect(horizontalOverflowOf({ scrollLeft: 0, scrollWidth: 1200, clientWidth: 800 })).toEqual({ before: false, after: true });
  });

  it("reports_both_sides_in_the_middle_and_only_before_at_the_end", () => {
    expect(horizontalOverflowOf({ scrollLeft: 200, scrollWidth: 1200, clientWidth: 800 })).toEqual({ before: true, after: true });
    expect(horizontalOverflowOf({ scrollLeft: 400, scrollWidth: 1200, clientWidth: 800 })).toEqual({ before: true, after: false });
  });
});
