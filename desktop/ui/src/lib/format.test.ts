import { describe, expect, it } from "vitest";
import { formatCost } from "./format";

describe("formatCost", () => {
  it("formatCost_should_keep_sub-cent_costs_visible", () => {
    expect(formatCost(0.0016)).toBe("$0.002");
  });

  it("formatCost_should_round_to_cents_otherwise", () => {
    expect(formatCost(0)).toBe("$0.00");
    expect(formatCost(0.025)).toBe("$0.03");
    expect(formatCost(1.234)).toBe("$1.23");
    expect(formatCost(null)).toBe("—");
  });
});
