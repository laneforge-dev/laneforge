import { afterEach, describe, expect, it } from "vitest";
import { appearanceStore, defaultAppearance, readAppearance, resolveTheme, setAppearance } from "./appearanceStore";
import { cssColorToHex } from "./readTokenColor";

afterEach(() => {
  window.localStorage.clear();
  appearanceStore.set(defaultAppearance);
});

describe("appearance", () => {
  it("falls back to defaults for unknown stored values", () => {
    window.localStorage.setItem("laneforge.appearance", JSON.stringify({ mode: "sepia", palette: "nord", uiFont: 4 }));

    expect(readAppearance()).toEqual({ ...defaultAppearance, palette: "nord" });
  });

  it("applies and persists preferences on the root element", () => {
    setAppearance({ mode: "light", palette: "gruvbox", uiFont: "inter", codeFont: "meslo" });

    const root = document.documentElement;
    expect(root.dataset.theme).toBe("light");
    expect(root.dataset.resolvedTheme).toBe("light");
    expect(root.dataset.palette).toBe("gruvbox");
    expect(root.dataset.uiFont).toBe("inter");
    expect(root.dataset.codeFont).toBe("meslo");
    expect(readAppearance().palette).toBe("gruvbox");
  });

  it("removes attributes for default values", () => {
    setAppearance({ mode: "auto", palette: "laneforge", uiFont: "system" });

    const root = document.documentElement;
    expect(root.hasAttribute("data-theme")).toBe(false);
    expect(root.hasAttribute("data-palette")).toBe(false);
    expect(root.hasAttribute("data-ui-font")).toBe(false);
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
