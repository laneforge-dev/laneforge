import { afterEach, describe, expect, it, vi } from "vitest";
import { accentForeground, parseAccentColor } from "./accentColor";
import { appearanceStore, defaultAppearance, readAppearance, resolveTheme, setAppearance, themeSwitchingAttribute, toggleTheme } from "./appearanceStore";
import { cssColorToHex } from "./readTokenColor";

afterEach(() => {
  window.localStorage.clear();
  setAppearance(defaultAppearance);
  window.localStorage.clear();
  appearanceStore.set(defaultAppearance);
});

describe("appearance", () => {
  it("falls back to defaults for unknown stored values", () => {
    window.localStorage.setItem("laneforge.appearance", JSON.stringify({ mode: "sepia", accent: "orange" }));

    expect(readAppearance()).toEqual(defaultAppearance);
  });

  it("drops palette and font fields from older stored data", () => {
    window.localStorage.setItem(
      "laneforge.appearance",
      JSON.stringify({ mode: "dark", palette: "nord", uiFont: "inter", codeFont: "meslo" })
    );

    expect(readAppearance()).toEqual({ mode: "dark", accent: null });
  });

  it("applies and persists the mode on the root element", () => {
    setAppearance({ mode: "light" });

    const root = document.documentElement;
    expect(root.dataset.theme).toBe("light");
    expect(root.dataset.resolvedTheme).toBe("light");
    expect(readAppearance().mode).toBe("light");
  });

  it("switches the theme without transitions for one frame", () => {
    const frames: FrameRequestCallback[] = [];
    const raf = vi.spyOn(window, "requestAnimationFrame").mockImplementation((callback) => {
      frames.push(callback);
      return frames.length;
    });
    setAppearance({ mode: "light" });
    frames.splice(0).forEach((callback) => callback(0));

    setAppearance({ mode: "dark" });

    const root = document.documentElement;
    expect(root.hasAttribute(themeSwitchingAttribute)).toBe(true);
    frames.shift()?.(0);
    expect(root.hasAttribute(themeSwitchingAttribute)).toBe(true);
    frames.shift()?.(0);
    expect(root.hasAttribute(themeSwitchingAttribute)).toBe(false);
    raf.mockRestore();
  });

  it("toggles to an explicit mode and keeps auto as the default", () => {
    expect(defaultAppearance.mode).toBe("auto");
    setAppearance({ mode: "light" });

    toggleTheme();

    expect(readAppearance().mode).toBe("dark");
  });

  it("overrides the accent tokens and persists the accent", () => {
    setAppearance({ accent: "#5b8def" });

    const style = document.documentElement.style;
    expect(style.getPropertyValue("--accent")).toBe("#5b8def");
    expect(style.getPropertyValue("--on-accent")).toBe("#000000");
    expect(style.getPropertyValue("--accent-soft")).toContain("#5b8def");
    expect(readAppearance().accent).toBe("#5b8def");
  });

  it("removes the accent override for the default", () => {
    setAppearance({ accent: "#5b8def" });
    setAppearance({ accent: null });

    const style = document.documentElement.style;
    expect(style.getPropertyValue("--accent")).toBe("");
    expect(style.getPropertyValue("--on-accent")).toBe("");
    expect(document.documentElement.hasAttribute("data-theme")).toBe(false);
  });

  it("resolves explicit modes directly", () => {
    expect(resolveTheme("dark")).toBe("dark");
    expect(resolveTheme("light")).toBe("light");
  });

  it("converts computed colors to hex", () => {
    expect(cssColorToHex("rgb(244, 241, 233)")).toBe("#f4f1e9");
    expect(cssColorToHex("rgba(0, 0, 0, 0.5)")).toBe("#00000080");
    expect(cssColorToHex("color(srgb 1 1 1)")).toBeNull();
  });
});

describe("accent color", () => {
  it.each([
    ["#5b8def", "#5b8def"],
    ["#5B8DEF", "#5b8def"],
    ["5b8def", "#5b8def"],
    ["#abc", "#aabbcc"],
    [" rgb(91, 141, 239) ", "#5b8def"],
    ["rgb(91 141 239)", "#5b8def"]
  ])("parses %s", (input, expected) => {
    expect(parseAccentColor(input)).toBe(expected);
  });

  it.each(["", "blue", "#abcd", "#ggg", "rgb(256, 0, 0)", "rgb(1, 2)", "rgba(1, 2, 3, 0.5)"])("rejects %s", (input) => {
    expect(parseAccentColor(input)).toBeNull();
  });

  it("picks the more readable foreground", () => {
    expect(accentForeground("#1d3f8a")).toBe("#ffffff");
    expect(accentForeground("#f2e94e")).toBe("#000000");
  });
});
