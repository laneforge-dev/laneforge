import { describe, expect, it } from "vitest";
import type { PendingInputResolution } from "../../api/types/pendingInputs";
import { resolutionText } from "./resolutionText";

function resolution(overrides: Partial<PendingInputResolution>): PendingInputResolution {
  return {
    kind: "Approval",
    action: "RunCommand",
    toolName: "Bash",
    subject: "git status",
    decision: "Allow",
    message: null,
    planMode: null,
    answers: null,
    ...overrides
  };
}

describe("resolutionText", () => {
  it.each([
    [resolution({}), "Allowed git status"],
    [resolution({ decision: "AllowForSession" }), "Allowed for this session: git status"],
    [resolution({ decision: "Deny", message: "too risky" }), "Denied git status: too risky"],
    [resolution({ subject: null }), "Allowed Bash"],
    [resolution({ subject: null, toolName: null, decision: "Deny" }), "Denied the request"],
    [resolution({ kind: "Question", answers: { "Which checks?": "Build, Tests" } }), "Answered: Which checks? → Build, Tests"],
    [resolution({ kind: "Question", decision: "Deny", subject: "Which checks?" }), "Declined to answer: Which checks?"],
    [resolution({ kind: "Plan", planMode: "default" }), "Approved the plan (Ask before edits)"],
    [resolution({ kind: "Plan", decision: "Deny", message: "split it" }), "Kept planning: split it"]
  ])("resolutionText_should_describe_case_%#", (input, text) => {
    expect(resolutionText(input)).toBe(text);
  });

  it("resolutionText_should_show_file_paths_relative_to_the_lane", () => {
    const write = resolution({ action: "WriteFile", toolName: "Write", subject: "/private/tmp/w/checkout-redesign/NOTES.md" });

    expect(resolutionText(write, "/tmp/w/checkout-redesign")).toBe("Allowed NOTES.md");
    expect(resolutionText(write)).toBe("Allowed /private/tmp/w/checkout-redesign/NOTES.md");
    expect(resolutionText(resolution({}), "/tmp/w/checkout-redesign")).toBe("Allowed git status");
  });
});
