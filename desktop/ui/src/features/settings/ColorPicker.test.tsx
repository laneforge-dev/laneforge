import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { ColorPicker } from "./ColorPicker";

const presets = [
  { value: "#111111", label: "Default" },
  { value: "#5b8def", label: "#5b8def" },
  { value: "#d64545", label: "#d64545" }
];

function Harness({ initial = "#ff0000", onChange }: { initial?: string; onChange?: (color: string) => void }) {
  const [value, setValue] = useState(initial);
  return (
    <>
      <ColorPicker
        value={value}
        presets={presets}
        onChange={(color) => {
          setValue(color);
          onChange?.(color);
        }}
      />
      <output data-testid="value">{value}</output>
    </>
  );
}

function shown(): string {
  return screen.getByTestId("value").textContent ?? "";
}

function placeElement(element: HTMLElement, width: number, height: number) {
  vi.spyOn(element, "getBoundingClientRect").mockReturnValue({ left: 0, top: 0, width, height, right: width, bottom: height, x: 0, y: 0, toJSON: () => ({}) });
}

describe("ColorPicker", () => {
  it("area_should_pick_saturation_and_brightness_by_dragging", () => {
    render(<Harness />);
    const area = screen.getByRole("slider", { name: "Saturation and brightness" });
    placeElement(area, 200, 100);

    fireEvent.pointerDown(area, { button: 0, pointerId: 1, clientX: 200, clientY: 50 });
    expect(shown()).toBe("#800000");

    fireEvent.pointerMove(area, { pointerId: 1, clientX: 0, clientY: 0 });
    expect(shown()).toBe("#ffffff");
    expect(area).toHaveFocus();

    fireEvent.pointerUp(area, { pointerId: 1 });
    fireEvent.pointerMove(area, { pointerId: 1, clientX: 200, clientY: 0 });
    expect(shown()).toBe("#ffffff");
  });

  it("hue_should_keep_saturation_and_brightness_when_dragged", () => {
    render(<Harness />);
    const hue = screen.getByRole("slider", { name: "Hue" });
    placeElement(hue, 359, 12);

    fireEvent.pointerDown(hue, { button: 0, pointerId: 1, clientX: 240, clientY: 6 });

    expect(shown()).toBe("#0000ff");
    expect(hue).toHaveAttribute("aria-valuenow", "240");
  });

  it("hue_should_survive_dragging_through_black", () => {
    render(<Harness initial="#0000ff" />);
    const area = screen.getByRole("slider", { name: "Saturation and brightness" });
    placeElement(area, 100, 100);

    fireEvent.pointerDown(area, { button: 0, pointerId: 1, clientX: 100, clientY: 100 });
    expect(shown()).toBe("#000000");
    fireEvent.pointerMove(area, { pointerId: 1, clientX: 100, clientY: 0 });

    expect(shown()).toBe("#0000ff");
  });

  it("keyboard_should_step_the_area_and_hue", async () => {
    render(<Harness initial="#808080" />);
    const area = screen.getByRole("slider", { name: "Saturation and brightness" });
    const hue = screen.getByRole("slider", { name: "Hue" });

    area.focus();
    await userEvent.keyboard("{Shift>}{ArrowRight}{/Shift}{ArrowUp}");
    expect(area).toHaveAttribute("aria-valuetext", "Saturation 10%, brightness 51%");
    expect(shown()).toBe("#827575");

    hue.focus();
    await userEvent.keyboard("{End}{ArrowLeft}");
    expect(hue).toHaveAttribute("aria-valuenow", "358");
    await userEvent.keyboard("{Home}{Shift>}{ArrowRight}{/Shift}");
    expect(hue).toHaveAttribute("aria-valuenow", "10");
  });

  it("hex_input_should_apply_complete_values_and_accept_a_missing_hash", async () => {
    const onChange = vi.fn();
    render(<Harness onChange={onChange} />);
    const field = screen.getByRole("textbox", { name: "Hex value" });

    await userEvent.clear(field);
    await userEvent.type(field, "22aa66");

    expect(shown()).toBe("#22aa66");
    expect(onChange).not.toHaveBeenCalledWith("#2222aa");
    await userEvent.keyboard("{Enter}");
    expect(field).toHaveValue("#22aa66");
  });

  it("hex_input_should_expand_short_hex_on_enter", async () => {
    render(<Harness />);
    const field = screen.getByRole("textbox", { name: "Hex value" });

    await userEvent.clear(field);
    await userEvent.type(field, "#abc{Enter}");

    expect(shown()).toBe("#aabbcc");
    expect(field).toHaveValue("#aabbcc");
  });

  it("hex_input_should_show_an_error_and_keep_the_color_when_invalid", async () => {
    render(<Harness />);
    const field = screen.getByRole("textbox", { name: "Hex value" });

    await userEvent.clear(field);
    await userEvent.type(field, "#abcd{Enter}");

    expect(screen.getByRole("alert")).toHaveTextContent("Enter a hex color like #5b8def or #abc.");
    expect(field).toHaveAttribute("aria-invalid", "true");
    expect(shown()).toBe("#ff0000");

    await userEvent.type(field, "ef");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("rgb_inputs_should_apply_live_and_reject_out_of_range_values", async () => {
    render(<Harness />);
    await userEvent.click(screen.getByRole("radio", { name: "RGB" }));
    const green = screen.getByRole("textbox", { name: "Green" });
    expect(screen.getByRole("textbox", { name: "Red" })).toHaveValue("255");

    await userEvent.clear(green);
    await userEvent.type(green, "128");
    expect(shown()).toBe("#ff8000");

    await userEvent.clear(green);
    await userEvent.type(green, "300");
    await userEvent.tab();

    expect(screen.getByRole("alert")).toHaveTextContent("Enter whole numbers from 0 to 255.");
    expect(shown()).toBe("#ff1e00");

    await userEvent.click(screen.getByRole("radio", { name: "Hex" }));
    expect(screen.getByRole("textbox", { name: "Hex value" })).toHaveValue("#ff1e00");
  });

  it("presets_should_apply_and_mark_the_selected_color", async () => {
    render(<Harness initial="#5b8def" />);
    expect(screen.getByRole("radio", { name: "#5b8def" })).toHaveAttribute("aria-checked", "true");

    await userEvent.click(screen.getByRole("radio", { name: "#d64545" }));

    expect(shown()).toBe("#d64545");
    expect(screen.getByRole("radio", { name: "#d64545" })).toHaveAttribute("aria-checked", "true");
    expect(screen.getByRole("radio", { name: "#5b8def" })).toHaveAttribute("aria-checked", "false");
    expect(screen.getByRole("textbox", { name: "Hex value" })).toHaveValue("#d64545");
  });

  it("outside_value_changes_should_update_the_fields", () => {
    const { rerender } = render(<ColorPicker value="#ff0000" presets={presets} onChange={() => {}} />);

    rerender(<ColorPicker value="#00ff00" presets={presets} onChange={() => {}} />);

    expect(screen.getByRole("textbox", { name: "Hex value" })).toHaveValue("#00ff00");
    expect(screen.getByRole("slider", { name: "Hue" })).toHaveAttribute("aria-valuenow", "120");
  });
});
