import { describe, expect, it } from "vitest";
import { csvRows } from "./csvRows";
import { exceedsPreviewLimit, mediaPreviewKind } from "./mediaPreviewKind";

function kindOf(name: string, mediaType: string) {
  return mediaPreviewKind({ kind: "File", name, mediaType });
}

describe("mediaPreviewKind", () => {
  it.each([
    ["notes.md", "text/markdown", "markdown"],
    ["notes.md", "text/plain", "markdown"],
    ["data.csv", "text/csv", "csv"],
    ["data.json", "application/json", "json"],
    ["package.lock", "application/vnd.api+json", "json"],
    ["run.log", "text/plain", "text"],
    ["config.yaml", "application/yaml", "text"],
    ["page.html", "text/html", "text"],
    ["App.tsx", "application/octet-stream", "text"],
    ["main.py", "application/octet-stream", "text"],
    ["types.ts", "video/mp2t", "text"],
    ["report.pdf", "application/pdf", "pdf"],
    ["report.pdf", "application/octet-stream", "pdf"],
    ["voice.mp3", "audio/mpeg", "audio"],
    ["clip.mov", "video/quicktime", "video"],
    ["slides.pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation", "none"],
    ["bundle.zip", "application/zip", "none"],
    ["blob", "application/octet-stream", "none"]
  ])("%s_as_%s_should_preview_as_%s", (name, mediaType, expected) => {
    expect(kindOf(name, mediaType)).toBe(expected);
  });

  it("images_should_stay_images", () => {
    expect(mediaPreviewKind({ kind: "Image", name: "shot.png", mediaType: "image/png" })).toBe("image");
  });

  it("limits_should_depend_on_the_kind", () => {
    expect(exceedsPreviewLimit("text", 2 * 1024 * 1024)).toBe(false);
    expect(exceedsPreviewLimit("text", 2 * 1024 * 1024 + 1)).toBe(true);
    expect(exceedsPreviewLimit("pdf", 20 * 1024 * 1024)).toBe(false);
    expect(exceedsPreviewLimit("video", 101 * 1024 * 1024)).toBe(true);
    expect(exceedsPreviewLimit("text", null)).toBe(false);
  });
});

describe("csvRows", () => {
  it("should_split_quoted_cells_and_escaped_quotes", () => {
    expect(csvRows('a,b\n"x, y","say ""hi"""\r\n', "data.csv", 10)).toEqual({ rows: [["a", "b"], ["x, y", 'say "hi"']], truncated: false });
  });

  it("should_detect_semicolons_and_tabs", () => {
    expect(csvRows("a;b\n1;2", "data.csv", 10).rows).toEqual([["a", "b"], ["1", "2"]]);
    expect(csvRows("a\tb", "data.tsv", 10).rows).toEqual([["a", "b"]]);
  });

  it("should_stop_at_the_row_limit", () => {
    expect(csvRows("1\n2\n3\n", "data.csv", 2)).toEqual({ rows: [["1"], ["2"]], truncated: true });
  });
});
