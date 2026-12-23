import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { appearanceStore, defaultAppearance, setAppearance } from "../../domain/appearance/appearanceStore";
import { AppearanceSettings, ThemeSettings } from "./AppearanceSettings";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

afterEach(() => {
  setAppearance(defaultAppearance);
  window.localStorage.clear();
  toast.success.mockClear();
});

describe("AppearanceSettings", () => {
  it("mode_should_switch_between_light_dark_and_system", async () => {
    render(<ThemeSettings />);

    await userEvent.click(screen.getByRole("radio", { name: "Dark" }));
    expect(appearanceStore.get().mode).toBe("dark");
    expect(document.documentElement).toHaveAttribute("data-theme", "dark");
    expect(screen.getByRole("button", { name: "About Appearance" })).toBeInTheDocument();

    await userEvent.click(screen.getByRole("radio", { name: "System" }));
    expect(appearanceStore.get().mode).toBe("auto");
    expect(document.documentElement).not.toHaveAttribute("data-theme");
    expect(JSON.parse(window.localStorage.getItem("laneforge.appearance") ?? "{}")).toMatchObject({ mode: "auto" });
  });

  it("accent_row_should_explain_the_setting_and_show_the_current_color", () => {
    setAppearance({ accent: "#5b8def" });
    render(<AppearanceSettings />);

    expect(screen.getByRole("button", { name: "About Accent color" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Accent color: #5b8def" })).toHaveTextContent("#5b8def");
    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
  });

  it("accent_should_apply_a_typed_hex_color_live", async () => {
    render(<AppearanceSettings />);
    await userEvent.click(screen.getByRole("button", { name: /^Accent color:/ }));
    const field = screen.getByRole("textbox", { name: "Hex value" });

    await userEvent.clear(field);
    await userEvent.type(field, "5b8def");

    expect(appearanceStore.get().accent).toBe("#5b8def");
    expect(document.documentElement.style.getPropertyValue("--accent")).toBe("#5b8def");
    expect(screen.getByRole("button", { name: "Accent color: #5b8def" })).toBeInTheDocument();
  });

  it("accent_should_apply_rgb_channels", async () => {
    render(<AppearanceSettings />);
    await userEvent.click(screen.getByRole("button", { name: /^Accent color:/ }));
    await userEvent.click(screen.getByRole("radio", { name: "RGB" }));

    for (const [name, value] of [["Red", "34"], ["Green", "170"], ["Blue", "102"]]) {
      const field = screen.getByRole("textbox", { name });
      await userEvent.clear(field);
      await userEvent.type(field, value);
    }

    expect(appearanceStore.get().accent).toBe("#22aa66");
  });

  it("accent_should_show_an_error_for_an_invalid_color", async () => {
    render(<AppearanceSettings />);
    await userEvent.click(screen.getByRole("button", { name: /^Accent color:/ }));
    const field = screen.getByRole("textbox", { name: "Hex value" });

    await userEvent.clear(field);
    await userEvent.type(field, "#abcd{Enter}");

    expect(screen.getByRole("alert")).toHaveTextContent("Enter a hex color like #5b8def or #abc.");
    expect(appearanceStore.get().accent).toBeNull();
    expect(toast.success).not.toHaveBeenCalled();
  });

  it("accent_should_apply_a_preset", async () => {
    render(<AppearanceSettings />);
    await userEvent.click(screen.getByRole("button", { name: /^Accent color:/ }));

    await userEvent.click(screen.getByRole("radio", { name: "#3fa37a" }));

    expect(appearanceStore.get().accent).toBe("#3fa37a");
    expect(screen.getByRole("radio", { name: "#3fa37a" })).toHaveAttribute("aria-checked", "true");
  });

  it("accent_default_preset_should_clear_the_custom_color", async () => {
    setAppearance({ accent: "#aabbcc" });
    render(<AppearanceSettings />);
    await userEvent.click(screen.getByRole("button", { name: /^Accent color:/ }));

    await userEvent.click(screen.getByRole("radio", { name: "Default" }));

    expect(appearanceStore.get().accent).toBeNull();
  });

  it("escape_should_close_the_picker_and_return_focus_to_the_chip", async () => {
    render(<AppearanceSettings />);
    const chip = screen.getByRole("button", { name: /^Accent color:/ });
    await userEvent.click(chip);
    expect(screen.getByRole("dialog", { name: "Pick accent color" })).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(chip).toHaveFocus();
  });

  it("reset_should_restore_the_default_accent", async () => {
    setAppearance({ accent: "#aabbcc" });
    render(<AppearanceSettings />);

    await userEvent.click(screen.getByRole("button", { name: "Reset to default" }));

    expect(appearanceStore.get().accent).toBeNull();
    expect(document.documentElement.style.getPropertyValue("--accent")).toBe("");
    expect(screen.getByRole("button", { name: "Reset to default" })).toBeDisabled();
  });
});
