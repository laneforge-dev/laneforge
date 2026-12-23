import { expect, type Page } from "@playwright/test";

export interface FocusAudit {
  onBody: boolean;
  name: string;
  indicator: "outline" | "shadow" | "border" | "none";
  contrast: number;
  clippedBy: string | null;
}

export function auditFocus(page: Page): Promise<FocusAudit> {
  return page.evaluate(() => {
    const canvas = document.createElement("canvas");
    canvas.width = 1;
    canvas.height = 1;
    const context = canvas.getContext("2d", { willReadFrequently: true })!;
    type Rgba = [number, number, number, number];
    type Box = { left: number; top: number; right: number; bottom: number };

    const rgba = (color: string): Rgba => {
      if (!color || color === "transparent") {
        return [0, 0, 0, 0];
      }
      context.clearRect(0, 0, 1, 1);
      context.fillStyle = "rgba(0,0,0,0)";
      context.fillStyle = color;
      context.fillRect(0, 0, 1, 1);
      const [r, g, b, a] = context.getImageData(0, 0, 1, 1).data;
      return [r, g, b, a / 255];
    };
    const over = (top: Rgba, bottom: Rgba): Rgba => [top[0] * top[3] + bottom[0] * (1 - top[3]), top[1] * top[3] + bottom[1] * (1 - top[3]), top[2] * top[3] + bottom[2] * (1 - top[3]), 1];
    const luminance = ([r, g, b]: Rgba) => {
      const channel = (value: number) => {
        const v = value / 255;
        return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4;
      };
      return 0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);
    };
    const contrast = (a: Rgba, b: Rgba) => {
      const [high, low] = [luminance(a), luminance(b)].sort((x, y) => y - x);
      return (high + 0.05) / (low + 0.05);
    };
    const background = (element: Element | null): Rgba => {
      const layers: Rgba[] = [];
      for (let node = element; node; node = node.parentElement) {
        const color = rgba(getComputedStyle(node).backgroundColor);
        if (color[3] > 0) {
          layers.push(color);
        }
        if (color[3] >= 1) {
          break;
        }
      }
      let result: Rgba = rgba(getComputedStyle(document.body).backgroundColor);
      result = result[3] > 0 ? [result[0], result[1], result[2], 1] : [255, 255, 255, 1];
      for (let index = layers.length - 1; index >= 0; index -= 1) {
        result = over(layers[index], result);
      }
      return result;
    };
    const shadowRing = (value: string): { color: string; spread: number; inset: boolean } | null => {
      if (!value || value === "none") {
        return null;
      }
      for (const part of value.split(/,(?![^(]*\))/)) {
        const color = part.match(/(rgba?|oklab|oklch|color|lab|lch|hsla?)\([^)]*\)|#[0-9a-f]{3,8}/i)?.[0] ?? "";
        const lengths = part.replace(color, "").match(/-?[\d.]+px/g)?.map(parseFloat) ?? [];
        const spread = lengths[3] ?? 0;
        const inset = /inset/.test(part);
        if (rgba(color)[3] > 0.3 && spread >= 1 && lengths[0] === 0 && lengths[1] === 0) {
          return { color, spread, inset };
        }
      }
      return null;
    };

    const element = document.activeElement as HTMLElement | null;
    if (!element || element === document.body) {
      return { onBody: true, name: "body", indicator: "none", contrast: 0, clippedBy: null };
    }
    const name = (element.getAttribute("aria-label") ?? element.textContent ?? element.tagName).trim().slice(0, 60) || element.tagName;
    const textEntry = element.matches("input, textarea, select, [contenteditable]:not([contenteditable=false]), [role=combobox]");

    let host: HTMLElement = element;
    let indicator: FocusAudit["indicator"] = "none";
    let ringColor = "";
    let extent = 0;
    for (let node: HTMLElement | null = element, depth = 0; node && depth < 5 && indicator === "none"; node = node.parentElement, depth += 1) {
      const style = getComputedStyle(node);
      const width = parseFloat(style.outlineWidth);
      if (style.outlineStyle !== "none" && width >= 1 && rgba(style.outlineColor)[3] > 0.3) {
        indicator = "outline";
        host = node;
        ringColor = style.outlineColor;
        const offset = parseFloat(style.outlineOffset) || 0;
        extent = Math.max(0, width + offset);
        break;
      }
      const ring = shadowRing(style.boxShadow);
      if (ring) {
        indicator = "shadow";
        host = node;
        ringColor = ring.color;
        extent = ring.inset ? 0 : ring.spread;
        break;
      }
      if (textEntry && parseFloat(style.borderTopWidth) >= 1 && rgba(style.borderTopColor)[3] > 0.3) {
        indicator = "border";
        host = node;
        ringColor = style.borderTopColor;
        extent = 0;
        break;
      }
    }

    const ringBackground = background(extent > 0 ? host.parentElement : host);
    const ring = indicator === "none" ? 0 : contrast(over(rgba(ringColor), ringBackground), ringBackground);

    const rect = host.getBoundingClientRect();
    const box: Box = { left: rect.left - extent, top: rect.top - extent, right: rect.right + extent, bottom: rect.bottom + extent };
    let clippedBy: string | null = null;
    let skipStatic = false;
    for (let node: HTMLElement | null = host; node && node !== document.documentElement && !clippedBy; node = node.parentElement) {
      const style = getComputedStyle(node);
      if (node !== host) {
        const positioned = style.position !== "static";
        if (!(skipStatic && !positioned)) {
          const clipX = style.overflowX !== "visible";
          const clipY = style.overflowY !== "visible";
          if (clipX || clipY) {
            const outer = node.getBoundingClientRect();
            const clip: Box = {
              left: outer.left + parseFloat(style.borderLeftWidth),
              top: outer.top + parseFloat(style.borderTopWidth),
              right: outer.right - parseFloat(style.borderRightWidth),
              bottom: outer.bottom - parseFloat(style.borderBottomWidth)
            };
            const visible = rect.right > clip.left && rect.left < clip.right && rect.bottom > clip.top && rect.top < clip.bottom;
            const cutX = clipX && (box.left < clip.left - 0.5 || box.right > clip.right + 0.5);
            const cutY = clipY && (box.top < clip.top - 0.5 || box.bottom > clip.bottom + 0.5);
            if (visible && (cutX || cutY)) {
              clippedBy = `${node.tagName.toLowerCase()}.${String(node.className).split(/\s+/).slice(0, 4).join(".")}`;
            }
          }
          if (positioned) {
            skipStatic = false;
          }
        }
      }
      if (style.position === "fixed") {
        break;
      }
      if (style.position === "absolute") {
        skipStatic = true;
      }
    }

    return { onBody: false, name, indicator, contrast: Math.round(ring * 100) / 100, clippedBy };
  });
}

export async function expectVisibleFocus(page: Page, where: string): Promise<FocusAudit> {
  const audit = await auditFocus(page);
  expect(audit.onBody, `${where}: focus fell back to the body`).toBe(false);
  expect(audit.indicator, `${where}: "${audit.name}" shows no focus indicator`).not.toBe("none");
  expect(audit.contrast, `${where}: "${audit.name}" focus indicator contrast`).toBeGreaterThanOrEqual(3);
  expect(audit.clippedBy, `${where}: "${audit.name}" focus indicator is clipped`).toBeNull();
  return audit;
}

export async function expectFocusNotOnBody(page: Page, where: string): Promise<void> {
  await expect.poll(async () => (await auditFocus(page)).onBody, { message: `${where}: focus fell back to the body` }).toBe(false);
}
