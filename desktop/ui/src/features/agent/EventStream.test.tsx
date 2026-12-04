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

  it("render_should_show_prompt_text_and_collapsed_tool_call", async () => {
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
    expect(screen.getByRole("button", { name: /Bash/ }).closest("li")).toHaveAttribute("data-side", "agent");
    const toggle = screen.getByRole("button", { name: /Bash/ });
    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(screen.queryByText("42 passed")).not.toBeInTheDocument();

    await userEvent.click(toggle);

    expect(screen.getByText("42 passed")).toBeInTheDocument();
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
