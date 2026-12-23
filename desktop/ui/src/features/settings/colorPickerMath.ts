import type { HsvColor } from "../../domain/appearance/accentColor";

export interface Bounds {
  left: number;
  top: number;
  width: number;
  height: number;
}

const smallStep = 0.01;
const largeStep = 0.1;
const smallHueStep = 1;
const largeHueStep = 10;
const maximumHue = 359;

function clampUnit(value: number): number {
  return Math.min(1, Math.max(0, value));
}

function fraction(position: number, start: number, size: number): number {
  return size > 0 ? clampUnit((position - start) / size) : 0;
}

export function saturationValueAt(color: HsvColor, bounds: Bounds, x: number, y: number): HsvColor {
  return { hue: color.hue, saturation: fraction(x, bounds.left, bounds.width), value: 1 - fraction(y, bounds.top, bounds.height) };
}

export function hueAt(color: HsvColor, bounds: Bounds, x: number): HsvColor {
  return { ...color, hue: Math.round(fraction(x, bounds.left, bounds.width) * maximumHue) };
}

export function stepSaturationValue(color: HsvColor, key: string, large: boolean): HsvColor | null {
  const step = large ? largeStep : smallStep;
  const moves: Record<string, Partial<HsvColor>> = {
    ArrowLeft: { saturation: color.saturation - step },
    ArrowRight: { saturation: color.saturation + step },
    ArrowUp: { value: color.value + step },
    ArrowDown: { value: color.value - step }
  };
  const move = moves[key];
  if (!move) {
    return null;
  }

  const next = { ...color, ...move };
  return { hue: color.hue, saturation: clampUnit(Number(next.saturation.toFixed(2))), value: clampUnit(Number(next.value.toFixed(2))) };
}

export function stepHue(color: HsvColor, key: string, large: boolean): HsvColor | null {
  const step = large ? largeHueStep : smallHueStep;
  const targets: Record<string, number> = {
    ArrowLeft: color.hue - step,
    ArrowDown: color.hue - step,
    ArrowRight: color.hue + step,
    ArrowUp: color.hue + step,
    Home: 0,
    End: maximumHue
  };
  const target = targets[key];
  if (target === undefined) {
    return null;
  }

  return { ...color, hue: Math.min(maximumHue, Math.max(0, Math.round(target))) };
}
