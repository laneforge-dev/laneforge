import { describe, expect, it } from "vitest";
import type { OverlapFile, OverlapKind } from "../../../domain/radar/overlapReport";
import { fileReason } from "./fileReason";

function file(code: string, values: Record<string, string> = {}, kind: OverlapKind = "conflict"): OverlapFile {
  return { path: "a.ts", kind, lanes: [], summary: { code, text: "", values } };
}

describe("fileReason", () => {
  it.each([
    [file("Overlap.SameLines", { start: "3", end: "9" }), { key: "overlap.reason.sameLines", start: 3, end: 9 }],
    [file("Overlap.SameLines", { start: "4", end: "4" }), { key: "overlap.reason.sameLine", start: 4 }],
    [file("Overlap.SameLines"), { key: "overlap.reason.sameLinesUnknown" }],
    [file("Overlap.SameInsertion", { start: "7" }), { key: "overlap.reason.sameInsertion", start: 7 }],
    [file("Overlap.Added"), { key: "overlap.reason.added" }],
    [file("Overlap.Deleted"), { key: "overlap.reason.deleted" }],
    [file("Overlap.Binary"), { key: "overlap.reason.binary" }],
    [file("Overlap.SeparateEdits", {}, "shared"), { key: "overlap.reason.separate" }],
    [file("Other", {}, "shared"), { key: "overlap.reason.separate" }],
    [file("Other"), { key: "overlap.reason.sameLinesUnknown" }]
  ])("explains_%#", (input, expected) => {
    expect(fileReason(input)).toEqual(expected);
  });
});
