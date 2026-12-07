import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { event, lane } from "../../test/fixtures";
import { EventStream } from "./EventStream";

describe("EventStream", () => {
  const context = {
    repositoryId: "repo-1",
    lane: lane(),
    overlapping: new Map([["src/session.ts", ["lf/rate"]]])
  };

  it("render_should_show_prompt_text_and_command_card_with_output_preview", async () => {
    render(
      <EventStream
        loading={false}
        context={context}
        events={[
          event(1, { kind: "Prompt", text: "Run the tests" }),
          event(2, { kind: "ToolUse", toolName: "Bash", toolUseId: "t1", toolInput: "{\"command\":\"pnpm test\"}" }),
          event(3, { kind: "ToolResult", toolUseId: "t1", text: "42 passed" }),
          event(4, { kind: "Text", text: "All green." })
        ]}
      />
    );

    expect(screen.getByText("Run the tests").closest("li")).toHaveAttribute("data-side", "user");
    expect(screen.getByText("All green.").closest("li")).toHaveAttribute("data-side", "agent");
    const toggle = screen.getByRole("button", { name: /Bash pnpm test/ });
    expect(toggle.closest("li")).toHaveAttribute("data-side", "agent");
    expect(toggle).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByLabelText("Command output")).toHaveTextContent("42 passed");

    await userEvent.click(toggle);

    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(screen.queryByText("42 passed")).not.toBeInTheDocument();
  });

  it("edit_card_should_show_inline_diff_and_link_to_lane_diff", async () => {
    render(
      <EventStream
        loading={false}
        context={context}
        events={[
          event(1, {
            kind: "ToolUse",
            toolName: "Edit",
            toolUseId: "t1",
            toolInput: JSON.stringify({ file_path: "/lanes/repo/login/src/session.ts", old_string: "a", new_string: "b" })
          }),
          event(2, { kind: "FileChange", toolUseId: "t1", filePath: "/lanes/repo/login/src/session.ts" }),
          event(3, {
            kind: "ToolResult",
            toolUseId: "t1",
            text: "Updated",
            toolResultData: JSON.stringify({ structuredPatch: [{ oldStart: 7, oldLines: 1, newStart: 7, newLines: 1, lines: ["-a", "+b"] }] })
          })
        ]}
      />
    );

    const diff = screen.getByRole("group", { name: "Diff of /lanes/repo/login/src/session.ts" });
    expect(diff).toHaveTextContent("7-a");
    expect(diff).toHaveTextContent("7+b");
    expect(screen.getByRole("button", { name: /Edit src\/session.ts/ })).toHaveAttribute("aria-expanded", "true");

    await userEvent.click(screen.getByRole("button", { name: "src/session.ts" }));

    expect(window.location.hash).toBe("#/diff/repo-1/branch%3Alf%2Flogin?path=src%2Fsession.ts");
  });

  it("file_chips_should_mark_overlaps_and_open_diff_when_clicked", async () => {
    render(
      <EventStream
        loading={false}
        context={context}
        events={[
          event(1, { kind: "FileChange", filePath: "/lanes/repo/login/src/session.ts" }),
          event(2, { kind: "FileChange", filePath: "/lanes/repo/login/src/other.ts" })
        ]}
      />
    );

    expect(screen.getByText("also in lf/rate")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: /src\/session.ts/ }));

    expect(window.location.hash).toBe("#/diff/repo-1/branch%3Alf%2Flogin?path=src%2Fsession.ts");
  });
});
