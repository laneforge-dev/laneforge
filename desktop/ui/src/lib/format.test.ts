import { describe, expect, it } from "vitest";
import { formatCost, shortAge, shortPath } from "./format";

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
  it("formatCost_should_mark_estimates", () => {
    expect(formatCost(1.5, true)).toBe("≈$1.50");
    expect(formatCost(1234.5)).toBe("$1,234.50");
  });
});

describe("shortAge", () => {
  it("shortAge_should_use_minutes_hours_and_days", () => {
    const now = Date.parse("2026-11-25T12:00:00Z");

    expect(shortAge("2026-11-25T11:59:40Z", now)).toBe("now");
    expect(shortAge("2026-11-25T11:55:00Z", now)).toBe("5m");
    expect(shortAge("2026-11-25T09:00:00Z", now)).toBe("3h");
    expect(shortAge("2026-11-23T12:00:00Z", now)).toBe("2d");
  });
});

describe("shortPath", () => {
  it("shortPath_should_keep_the_last_folders", () => {
    expect(shortPath("/private/tmp/sandbox/seed-repos/web-app")).toBe("…/seed-repos/web-app");
    expect(shortPath("C:\\code\\seed\\web-app")).toBe("…\\seed\\web-app");
    expect(shortPath("/code/web-app")).toBe("/code/web-app");
  });
});
