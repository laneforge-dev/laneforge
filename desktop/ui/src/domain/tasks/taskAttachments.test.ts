import { describe, expect, it } from "vitest";
import { listAttachments, removeAttachmentReferences } from "./taskAttachments";

describe("task attachment references", () => {
  it("removes every reference to the attachment and keeps the others", () => {
    const text = "Intro\n\n![shot](attachment:a1)\n\nSee [log](attachment:b2) and [again](attachment:a1).";

    const result = removeAttachmentReferences(text, "a1");

    expect(listAttachments(result).map((attachment) => attachment.id)).toEqual(["b2"]);
    expect(result).toContain("Intro");
    expect(result).not.toContain("attachment:a1");
  });

  it("leaves text without the attachment unchanged", () => {
    const text = "Only [log](attachment:b2)";

    expect(removeAttachmentReferences(text, "a1")).toBe(text);
  });
});
