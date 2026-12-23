import type { MessageKey } from "@/i18n";
import type { OverlapFile } from "../../../domain/radar/overlapReport";

interface FileReason {
  key: MessageKey;
  start?: number;
  end?: number;
}

function lineNumber(value: string | undefined): number | undefined {
  const number = value === undefined ? Number.NaN : Number(value);
  return Number.isInteger(number) && number > 0 ? number : undefined;
}

export function fileReason(file: OverlapFile): FileReason {
  const start = lineNumber(file.summary.values.start);
  const end = lineNumber(file.summary.values.end) ?? start;
  switch (file.summary.code) {
    case "Overlap.SameLines":
      if (start !== undefined && end !== undefined) {
        return start === end ? { key: "overlap.reason.sameLine", start } : { key: "overlap.reason.sameLines", start, end };
      }
      return { key: "overlap.reason.sameLinesUnknown" };
    case "Overlap.SameInsertion":
      return start !== undefined ? { key: "overlap.reason.sameInsertion", start } : { key: "overlap.reason.sameLinesUnknown" };
    case "Overlap.Added":
      return { key: "overlap.reason.added" };
    case "Overlap.Deleted":
      return { key: "overlap.reason.deleted" };
    case "Overlap.Binary":
      return { key: "overlap.reason.binary" };
    case "Overlap.SeparateEdits":
      return { key: "overlap.reason.separate" };
    default:
      return { key: file.kind === "conflict" ? "overlap.reason.sameLinesUnknown" : "overlap.reason.separate" };
  }
}
