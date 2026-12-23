import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ToolCard } from "./ToolCard";
import type { ToolPayload } from "../../../../domain/timeline/tools/ToolPayload";

function payload(overrides: Partial<ToolPayload>): ToolPayload {
  return { name: "Read", input: null, result: null, resultData: null, isError: false, ...overrides };
}

function lines(count: number): string {
  return Array.from({ length: count }, (_, index) => `line ${index + 1}`).join("\n");
}

describe("ToolCard", () => {
  it("read_card_should_start_collapsed_and_open_with_keyboard", async () => {
    render(<ToolCard context={null} payload={payload({ input: JSON.stringify({ file_path: "/w/a.ts" }), result: "1\tx" })} />);
    const toggle = screen.getByRole("button", { name: /Read \/w\/a.ts/ });
    expect(toggle).toHaveAttribute("aria-expanded", "false");

    toggle.focus();
    await userEvent.keyboard("{Enter}");

    expect(toggle).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByRole("group", { name: "File content" })).toHaveTextContent("1x");
  });

  it("raw_payload_should_stay_available_behind_a_secondary_disclosure", async () => {
    render(
      <ToolCard
        context={null}
        payload={payload({ name: "Bash", input: JSON.stringify({ command: "ls" }), result: "a.ts", resultData: "{\"interrupted\":false}" })}
      />
    );
    expect(screen.queryByRole("button", { name: "Raw data" })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: /Bash ls/ }));
    const raw = screen.getByRole("button", { name: "Raw data" });
    expect(raw).toHaveAttribute("aria-expanded", "false");

    await userEvent.click(raw);

    expect(raw).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByRole("region", { name: "Input" })).toHaveTextContent("\"command\": \"ls\"");
    expect(screen.getByRole("region", { name: "Result" })).toHaveTextContent("a.ts");
    expect(screen.getByRole("region", { name: "Result data" })).toHaveTextContent("\"interrupted\": false");
  });

  it("long_output_should_show_a_preview_and_expand_on_request", async () => {
    render(<ToolCard context={null} payload={payload({ name: "Grep", input: JSON.stringify({ pattern: "x" }), result: lines(40) })} />);
    await userEvent.click(screen.getByRole("button", { name: /Grep x/ }));
    const output = screen.getByLabelText("Search results");
    expect(output).toHaveTextContent("line 30");
    expect(output).not.toHaveTextContent("line 31");

    await userEvent.click(screen.getByRole("button", { name: "Show all 40 lines" }));

    expect(output).toHaveTextContent("line 40");
  });

  it("oversized_output_should_point_to_the_raw_payload_instead_of_expanding", async () => {
    render(<ToolCard context={null} payload={payload({ name: "Grep", input: JSON.stringify({ pattern: "x" }), result: lines(2500) })} />);
    await userEvent.click(screen.getByRole("button", { name: /Grep x/ }));

    expect(screen.queryByRole("button", { name: /Show all/ })).not.toBeInTheDocument();
    expect(screen.getByText(/2,500 lines, more than 2,000/)).toBeInTheDocument();
  });

  it("failed_command_should_show_exit_code_and_open_its_output", async () => {
    render(
      <ToolCard
        context={null}
        payload={payload({
          name: "commandExecution",
          input: JSON.stringify({ command: "dotnet test" }),
          result: "1 failed",
          resultData: JSON.stringify({ exitCode: 1, durationMs: 2500 }),
          isError: true
        })}
      />
    );

    const toggle = screen.getByRole("button", { name: /Run dotnet test/ });
    expect(toggle).toHaveTextContent("exit 1");
    expect(toggle).toHaveTextContent("2.5 s");
    expect(toggle).toHaveTextContent("failed");
    await userEvent.click(toggle);
    expect(screen.getByLabelText("Command output")).toHaveTextContent("1 failed");
  });

  it("multi_file_edit_should_render_one_diff_per_file", async () => {
    render(
      <ToolCard
        context={null}
        payload={payload({
          name: "fileChange",
          input: JSON.stringify([
            { path: "/w/a.ts", kind: { type: "add" }, diff: "a\n" },
            { path: "/w/b.ts", kind: { type: "delete" }, diff: "b\n" }
          ])
        })}
      />
    );

    const toggle = screen.getByRole("button", { name: /Edit 2 files/ });
    expect(toggle).toHaveTextContent("+1 −1");
    await userEvent.click(toggle);
    expect(screen.getByRole("group", { name: "Diff of /w/a.ts" })).toHaveTextContent("+a");
    expect(screen.getByRole("group", { name: "Diff of /w/b.ts" })).toHaveTextContent("-b");
  });

  it("unknown_tool_without_input_should_render_its_result", async () => {
    render(<ToolCard context={null} payload={payload({ name: "result", result: "orphan output" })} />);
    await userEvent.click(screen.getByRole("button", { name: /result/ }));

    expect(screen.getByLabelText("Tool result")).toHaveTextContent("orphan output");
  });
});
