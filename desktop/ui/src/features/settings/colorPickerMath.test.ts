import { describe, expect, it } from "vitest";
import { hueAt, saturationValueAt, stepHue, stepSaturationValue } from "./colorPickerMath";

const bounds = { left: 10, top: 20, width: 200, height: 100 };
const color = { hue: 120, saturation: 0.5, value: 0.5 };

describe("colorPickerMath", () => {
  it("area_point_should_map_to_saturation_and_value", () => {
    expect(saturationValueAt(color, bounds, 60, 45)).toEqual({ hue: 120, saturation: 0.25, value: 0.75 });
    expect(saturationValueAt(color, bounds, -50, 500)).toEqual({ hue: 120, saturation: 0, value: 0 });
    expect(saturationValueAt(color, bounds, 900, -5)).toEqual({ hue: 120, saturation: 1, value: 1 });
  });

  it("hue_point_should_map_across_the_track_and_clamp", () => {
    expect(hueAt(color, bounds, 10).hue).toBe(0);
    expect(hueAt(color, bounds, 110).hue).toBe(180);
    expect(hueAt(color, bounds, 999)).toEqual({ ...color, hue: 359 });
  });

  it("area_keys_should_step_saturation_and_value", () => {
    expect(stepSaturationValue(color, "ArrowRight", false)).toEqual({ hue: 120, saturation: 0.51, value: 0.5 });
    expect(stepSaturationValue(color, "ArrowLeft", true)).toEqual({ hue: 120, saturation: 0.4, value: 0.5 });
    expect(stepSaturationValue(color, "ArrowUp", true)).toEqual({ hue: 120, saturation: 0.5, value: 0.6 });
    expect(stepSaturationValue(color, "ArrowDown", false)).toEqual({ hue: 120, saturation: 0.5, value: 0.49 });
    expect(stepSaturationValue({ hue: 0, saturation: 0.95, value: 0.02 }, "ArrowRight", true)?.saturation).toBe(1);
    expect(stepSaturationValue({ hue: 0, saturation: 0.95, value: 0.02 }, "ArrowDown", true)?.value).toBe(0);
    expect(stepSaturationValue(color, "Enter", false)).toBeNull();
  });

  it("hue_keys_should_step_and_jump_to_the_ends", () => {
    expect(stepHue(color, "ArrowRight", false)?.hue).toBe(121);
    expect(stepHue(color, "ArrowDown", true)?.hue).toBe(110);
    expect(stepHue(color, "Home", false)?.hue).toBe(0);
    expect(stepHue(color, "End", false)?.hue).toBe(359);
    expect(stepHue({ ...color, hue: 355 }, "ArrowUp", true)?.hue).toBe(359);
    expect(stepHue(color, "a", false)).toBeNull();
  });
});
