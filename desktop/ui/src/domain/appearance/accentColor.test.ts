import { describe, expect, it } from "vitest";
import { hexToHsv, hexToRgb, hsvToHex, parseAccentColor, parseRgbChannel, rgbToHex } from "./accentColor";

describe("accentColor", () => {
  it("parse_should_accept_hex_with_or_without_hash_and_rgb", () => {
    expect(parseAccentColor("5B8DEF")).toBe("#5b8def");
    expect(parseAccentColor("#abc")).toBe("#aabbcc");
    expect(parseAccentColor("rgb(91 141 239)")).toBe("#5b8def");
    expect(parseAccentColor("rgb(256, 0, 0)")).toBeNull();
    expect(parseAccentColor("#abcd")).toBeNull();
  });

  it("rgb_channels_should_round_trip_through_hex", () => {
    expect(hexToRgb("#5b8def")).toEqual([91, 141, 239]);
    expect(rgbToHex([91, 141, 239])).toBe("#5b8def");
    expect(rgbToHex([300, -4, 12.6])).toBe("#ff000d");
  });

  it("rgb_channel_should_accept_only_whole_numbers_up_to_255", () => {
    expect(parseRgbChannel(" 0 ")).toBe(0);
    expect(parseRgbChannel("255")).toBe(255);
    expect(parseRgbChannel("256")).toBeNull();
    expect(parseRgbChannel("-1")).toBeNull();
    expect(parseRgbChannel("1.5")).toBeNull();
    expect(parseRgbChannel("")).toBeNull();
  });

  it("hsv_should_convert_primary_and_gray_colors", () => {
    expect(hexToHsv("#ff0000")).toEqual({ hue: 0, saturation: 1, value: 1 });
    expect(hexToHsv("#00ff00")).toEqual({ hue: 120, saturation: 1, value: 1 });
    expect(hexToHsv("#0000ff")).toEqual({ hue: 240, saturation: 1, value: 1 });
    expect(hexToHsv("#808080")).toMatchObject({ hue: 0, saturation: 0 });
    expect(hsvToHex({ hue: 0, saturation: 0, value: 0 })).toBe("#000000");
    expect(hsvToHex({ hue: 200, saturation: 0, value: 1 })).toBe("#ffffff");
    expect(hsvToHex({ hue: 60, saturation: 1, value: 1 })).toBe("#ffff00");
  });

  it.each(["#5b8def", "#2a9db0", "#d64545", "#123456", "#fedcba", "#000000", "#ffffff"])("hsv_should_round_trip_%s", (color) => {
    expect(hsvToHex(hexToHsv(color))).toBe(color);
  });
});
