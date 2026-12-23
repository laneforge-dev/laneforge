import { render, screen } from "@testing-library/react";
import { useRef } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { singleLineFits, useSingleLine } from "./useSingleLine";

function Bar() {
  const row = useRef<HTMLDivElement>(null);
  const fixed = useRef<HTMLDivElement>(null);
  const flexible = useRef<HTMLDivElement>(null);
  const shrinking = useRef<HTMLSpanElement>(null);
  const oneLine = useSingleLine({ row, fixed, flexible, shrinking, shrinkingMin: 100 });
  return (
    <div ref={row} data-part="row" data-testid="bar" data-one-line={oneLine}>
      <div ref={fixed} data-part="fixed" />
      <div ref={flexible} data-part="flexible">
        <span ref={shrinking} data-part="search" />
        <button type="button" data-part="icon" />
        <button type="button" data-part="icon" />
      </div>
    </div>
  );
}

function widths(row: number) {
  const parts: Record<string, number> = { row, fixed: 300, search: 220, icon: 30 };
  vi.spyOn(HTMLElement.prototype, "getBoundingClientRect").mockImplementation(function (this: HTMLElement) {
    const width = parts[this.dataset.part ?? ""] ?? 0;
    return { left: 0, top: 0, width, height: 30, right: width, bottom: 30, x: 0, y: 0, toJSON: () => ({}) };
  });
}

describe("useSingleLine", () => {
  afterEach(() => vi.restoreAllMocks());

  it("fits_should_compare_the_fixed_part_and_the_minimum_of_the_flexible_part_with_the_space", () => {
    expect(singleLineFits(500, 300, 12, 188)).toBe(true);
    expect(singleLineFits(499, 300, 12, 188)).toBe(false);
  });

  it("stays_on_one_line_while_the_shrinking_field_can_reach_its_minimum", () => {
    widths(460);
    render(<Bar />);

    expect(screen.getByTestId("bar")).toHaveAttribute("data-one-line", "true");
  });

  it("wraps_when_the_shrinking_field_would_fall_below_its_minimum", () => {
    widths(459);
    render(<Bar />);

    expect(screen.getByTestId("bar")).toHaveAttribute("data-one-line", "false");
  });
});
