const shortHex = /^#?([0-9a-f])([0-9a-f])([0-9a-f])$/i;
const longHex = /^#?([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i;
const rgbFunction = /^rgb\(\s*(\d{1,3})\s*(?:,\s*|\s+)(\d{1,3})\s*(?:,\s*|\s+)(\d{1,3})\s*\)$/i;

const lightInk = "#ffffff";
const darkInk = "#000000";

export type RgbChannels = [number, number, number];

export interface HsvColor {
  hue: number;
  saturation: number;
  value: number;
}

export function rgbToHex(channels: readonly number[]): string {
  return `#${channels.map((channel) => Math.round(Math.min(255, Math.max(0, channel))).toString(16).padStart(2, "0")).join("")}`;
}

export function hexToRgb(color: string): RgbChannels {
  return [color.slice(1, 3), color.slice(3, 5), color.slice(5, 7)].map((channel) => Number.parseInt(channel, 16)) as RgbChannels;
}

export function parseRgbChannel(input: string): number | null {
  const value = input.trim();
  if (!/^\d{1,3}$/.test(value)) {
    return null;
  }

  const channel = Number(value);
  return channel <= 255 ? channel : null;
}

export function hexToHsv(color: string): HsvColor {
  const [red, green, blue] = hexToRgb(color).map((channel) => channel / 255);
  const max = Math.max(red, green, blue);
  const delta = max - Math.min(red, green, blue);
  const saturation = max === 0 ? 0 : delta / max;
  if (delta === 0) {
    return { hue: 0, saturation, value: max };
  }

  const sector = max === red ? ((green - blue) / delta) % 6 : max === green ? (blue - red) / delta + 2 : (red - green) / delta + 4;
  const hue = (sector * 60 + 360) % 360;
  return { hue, saturation, value: max };
}

export function hsvToHex({ hue, saturation, value }: HsvColor): string {
  const channel = (offset: number) => {
    const position = (offset + hue / 60) % 6;
    return value - value * saturation * Math.max(0, Math.min(position, 4 - position, 1));
  };
  return rgbToHex([channel(5), channel(3), channel(1)].map((part) => part * 255));
}

export function parseAccentColor(input: string): string | null {
  const value = input.trim();
  const short = shortHex.exec(value);
  if (short) {
    return `#${short[1]}${short[1]}${short[2]}${short[2]}${short[3]}${short[3]}`.toLowerCase();
  }

  const long = longHex.exec(value);
  if (long) {
    return `#${long[1]}${long[2]}${long[3]}`.toLowerCase();
  }

  const rgb = rgbFunction.exec(value);
  if (rgb) {
    const channels = rgb.slice(1, 4).map(Number);
    return channels.every((channel) => channel <= 255) ? rgbToHex(channels) : null;
  }

  return null;
}

function linearChannel(hex: string): number {
  const channel = Number.parseInt(hex, 16) / 255;
  return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
}

function relativeLuminance(color: string): number {
  const [red, green, blue] = [color.slice(1, 3), color.slice(3, 5), color.slice(5, 7)].map(linearChannel);
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}

export function accentForeground(color: string): string {
  const luminance = relativeLuminance(color);
  const contrastWithWhite = 1.05 / (luminance + 0.05);
  const contrastWithBlack = (luminance + 0.05) / 0.05;
  return contrastWithWhite >= contrastWithBlack ? lightInk : darkInk;
}

export function accentProperties(color: string): Record<string, string> {
  return {
    "--accent": color,
    "--accent-soft": `color-mix(in srgb, ${color} 20%, var(--surface))`,
    "--accent-ink": `color-mix(in srgb, ${color} 75%, var(--text))`,
    "--on-accent": accentForeground(color)
  };
}

export const accentPropertyNames = Object.keys(accentProperties("#000000"));
