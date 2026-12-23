import { readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import { describe, expect, it } from "vitest";
import { backendMessageFiles, backendMessages } from "./resources";

const backendSource = path.resolve(import.meta.dirname, "../../../../backend/src");

function codeFiles(directory: string): string[] {
  return readdirSync(directory, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(directory, entry.name);
    if (entry.isDirectory()) {
      return entry.name === "bin" || entry.name === "obj" ? [] : codeFiles(full);
    }
    return /(ErrorCodes|TextCodes)\.cs$/.test(entry.name) ? [full] : [];
  });
}

function codeValues(file: string): string[] {
  return [...readFileSync(file, "utf8").matchAll(/public const string \w+ = "([^"]+)";/g)].map((match) => match[1]);
}

const files = codeFiles(backendSource);
const codes = [...new Set(files.flatMap(codeValues))];

describe("backend codes", () => {
  it("finds_every_code_class", () => {
    expect(files.length).toBeGreaterThanOrEqual(8);
    expect(codes.length).toBeGreaterThan(100);
  });

  it("has_an_entry_for_every_error_and_text_code", () => {
    expect(codes.filter((code) => !(code in backendMessages))).toEqual([]);
  });

  it("has_no_entry_without_a_code", () => {
    expect(Object.keys(backendMessages).filter((key) => !codes.includes(key))).toEqual([]);
  });

  it("keeps_every_code_in_exactly_one_file", () => {
    const keys = Object.values(backendMessageFiles).flatMap((file) => Object.keys(file));
    expect(keys.length).toBe(new Set(keys).size);
  });

  it("has_no_blank_texts", () => {
    expect(Object.entries(backendMessages).filter(([, text]) => text.trim() === "")).toEqual([]);
  });

  it("has_no_markdown_backticks_because_texts_render_as_plain_text", () => {
    expect(Object.entries(backendMessages).filter(([, text]) => text.includes("`")).map(([code]) => code)).toEqual([]);
  });
});
