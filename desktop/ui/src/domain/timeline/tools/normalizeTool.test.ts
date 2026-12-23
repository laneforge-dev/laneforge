import { describe, expect, it } from "vitest";
import { normalizeTool } from "./normalizeTool";
import type { ToolPayload } from "./ToolPayload";

function payload(name: string, input: unknown, overrides: Partial<ToolPayload> = {}): ToolPayload {
  return {
    name,
    input: typeof input === "string" || input === null ? input : JSON.stringify(input),
    result: null,
    resultData: null,
    isError: false,
    ...overrides
  };
}

describe("normalizeTool", () => {
  it("claude_edit_should_use_structured_patch_with_line_numbers", () => {
    const tool = normalizeTool(
      payload("Edit", { file_path: "/w/a.ts", old_string: "a", new_string: "b" }, {
        resultData: JSON.stringify({ structuredPatch: [{ oldStart: 4, oldLines: 2, newStart: 4, newLines: 2, lines: [" x", "-a", "+b"] }] })
      })
    );

    expect(tool.label).toBe("Edit");
    expect(tool.target).toBe("/w/a.ts");
    expect(tool.detail).toMatchObject({
      kind: "edit",
      files: [
        {
          path: "/w/a.ts",
          change: "update",
          added: 1,
          removed: 1,
          lines: [
            { kind: "context", text: "x", oldNumber: 4, newNumber: 4 },
            { kind: "remove", text: "a", oldNumber: 5, newNumber: null },
            { kind: "add", text: "b", oldNumber: null, newNumber: 5 }
          ]
        }
      ]
    });
  });

  it("claude_multi_edit_should_compute_diff_without_result_data", () => {
    const tool = normalizeTool(
      payload("MultiEdit", {
        file_path: "/w/a.ts",
        edits: [
          { old_string: "one", new_string: "uno" },
          { old_string: "two\n", new_string: "" }
        ]
      })
    );

    expect(tool.detail.kind).toBe("edit");
    if (tool.detail.kind === "edit") {
      expect(tool.detail.files[0]).toMatchObject({ added: 1, removed: 2 });
      expect(tool.detail.files[0].lines.map((line) => line.kind)).toEqual(["remove", "add", "gap", "remove"]);
      expect(tool.detail.files[0].lines.every((line) => line.oldNumber === null && line.newNumber === null)).toBe(true);
    }
  });

  it("claude_write_should_show_new_file_as_added", () => {
    const tool = normalizeTool(payload("Write", { file_path: "/w/new.ts", content: "a\r\nb\n" }));

    expect(tool.detail).toMatchObject({ kind: "edit", files: [{ change: "add", added: 2, removed: 0 }] });
  });

  it("claude_bash_should_split_exit_code_from_failed_output", () => {
    const tool = normalizeTool(
      payload("Bash", { command: "pnpm test\n--run", description: "Run tests" }, { result: "Exit code 1\n1 failed", isError: true })
    );

    expect(tool.target).toBe("pnpm test");
    expect(tool.detail).toMatchObject({ kind: "command", exitCode: 1, output: "1 failed", description: "Run tests" });
  });

  it("claude_read_should_describe_line_range_from_result_data", () => {
    const tool = normalizeTool(
      payload("Read", { file_path: "/w/a.ts" }, { resultData: JSON.stringify({ file: { startLine: 10, numLines: 5, totalLines: 90 } }) })
    );

    expect(tool.detail).toMatchObject({ kind: "read", path: "/w/a.ts", range: "lines 10–14 of 90" });
  });

  it("claude_grep_should_count_matches_from_result_text_when_data_is_missing", () => {
    const tool = normalizeTool(payload("Grep", { pattern: "TODO", path: "src" }, { result: "Found 3 files\na.ts\nb.ts\nc.ts" }));

    expect(tool.detail).toMatchObject({ kind: "search", query: "TODO", scope: "src", matches: 3, unit: "files" });
  });

  it("claude_todo_write_should_list_items_and_progress", () => {
    const tool = normalizeTool(
      payload("TodoWrite", {
        todos: [
          { content: "Plan", status: "completed", activeForm: "Planning" },
          { content: "Build", status: "in_progress", activeForm: "Building" }
        ]
      })
    );

    expect(tool.target).toBe("1/2 done");
  });

  it("mcp_names_should_split_server_and_tool", () => {
    const tool = normalizeTool(payload("mcp__github__search_issues", { query: "bug", limit: 5 }, { result: "{\"total\":2}" }));

    expect(tool.label).toBe("github · search_issues");
    expect(tool.detail).toMatchObject({ kind: "mcp", server: "github", tool: "search_issues", fields: [["query", "bug"], ["limit", "5"]] });
    expect(tool.target).toBe("bug");
  });

  it("codex_command_should_read_exit_code_cwd_and_duration", () => {
    const tool = normalizeTool(
      payload("commandExecution", { command: "dotnet test", cwd: "/w" }, {
        result: "ok",
        resultData: JSON.stringify({ exitCode: 0, durationMs: 1200, commandActions: [{ type: "unknown", command: "dotnet test" }] })
      })
    );

    expect(tool.label).toBe("Run");
    expect(tool.detail).toMatchObject({ kind: "command", command: "dotnet test", cwd: "/w", exitCode: 0, durationMs: 1200 });
  });

  it("codex_command_should_become_read_or_search_when_action_says_so", () => {
    const read = normalizeTool(
      payload("commandExecution", { command: "cat a.ts" }, {
        resultData: JSON.stringify({ commandActions: [{ type: "read", command: "cat a.ts", name: "a.ts", path: "/w/a.ts" }] })
      })
    );
    const search = normalizeTool(
      payload("commandExecution", { command: "rg foo" }, {
        resultData: JSON.stringify({ commandActions: [{ type: "search", command: "rg foo", query: "foo", path: null }] })
      })
    );

    expect(read).toMatchObject({ label: "Read", target: "/w/a.ts" });
    expect(search).toMatchObject({ label: "Search", target: "foo" });
  });

  it("codex_file_change_should_cover_add_update_delete_and_move", () => {
    const tool = normalizeTool(
      payload("fileChange", [
        { path: "/w/new.ts", kind: { type: "add" }, diff: "a\nb\n" },
        { path: "/w/old.ts", kind: { type: "update", move_path: "/w/moved.ts" }, diff: "@@ -3,2 +3,2 @@\n x\n-a\n+b\n" },
        { path: "/w/gone.ts", kind: { type: "delete" }, diff: "z\n" }
      ])
    );

    expect(tool.target).toBe("3 files");
    expect(tool.detail).toMatchObject({
      kind: "edit",
      files: [
        { path: "/w/new.ts", change: "add", added: 2, removed: 0 },
        { path: "/w/old.ts", change: "move", movePath: "/w/moved.ts", added: 1, removed: 1 },
        { path: "/w/gone.ts", change: "delete", added: 0, removed: 1 }
      ]
    });
  });

  it("codex_apply_patch_should_parse_patch_text", () => {
    const patch = "*** Begin Patch\n*** Update File: src/a.ts\n@@ fn\n-a\n+b\n ctx\n*** Add File: src/b.ts\n+new\n*** End Patch";
    const tool = normalizeTool(payload("apply_patch", { patch }, { result: "apply_patch verification failed", isError: true }));

    expect(tool.isError).toBe(true);
    expect(tool.detail).toMatchObject({
      kind: "edit",
      files: [
        { path: "src/a.ts", change: "update", added: 1, removed: 1 },
        { path: "src/b.ts", change: "add", added: 1 }
      ]
    });
  });

  it("codex_web_search_should_read_query_from_text_or_action", () => {
    expect(normalizeTool(payload("webSearch", "rust traits")).target).toBe("rust traits");
    expect(normalizeTool(payload("webSearch", { query: "x", action: { type: "openPage", url: "https://a.dev" } })).detail).toMatchObject({
      kind: "web",
      operation: "open",
      target: "https://a.dev"
    });
  });

  it("codex_update_plan_should_become_todo", () => {
    const tool = normalizeTool(payload("update_plan", { plan: [{ step: "Inspect", status: "completed" }, { step: "Fix", status: "pending" }] }));

    expect(tool).toMatchObject({ label: "Task list", target: "1/2 done" });
  });

  it("claude_ask_user_question_should_summarize_the_question_instead_of_json", () => {
    const tool = normalizeTool(
      payload(
        "AskUserQuestion",
        {
          questions: [
            { header: "Coupon", question: "Keep the old coupon field?", multiSelect: false, options: [{ label: "Keep it" }] },
            { question: "Move it to the summary?", options: [] }
          ]
        },
        { result: "User answered: Keep it" }
      )
    );

    expect(tool.target).toBe("Keep the old coupon field?");
    expect(tool.detail).toEqual({
      kind: "generic",
      fields: [["Coupon", "Keep the old coupon field?"], ["question", "Move it to the summary?"]],
      text: null,
      output: "User answered: Keep it"
    });
  });

  it("unknown_tools_should_fall_back_to_key_values", () => {
    const tool = normalizeTool(payload("CustomTool", { mode: "fast", nested: { a: 1 } }, { result: "done" }));

    expect(tool.detail).toEqual({ kind: "generic", fields: [["mode", "fast"], ["nested", "{\"a\":1}"]], text: null, output: "done" });
  });

  it("malformed_known_payloads_should_fall_back_to_raw_text", () => {
    const tool = normalizeTool(payload("Edit", "{not json", { result: "failed", isError: true }));

    expect(tool.detail).toEqual({ kind: "generic", fields: null, text: "{not json", output: "failed" });
    expect(tool.target).toBe("{not json");
  });

  it("incomplete_known_payloads_should_fall_back_to_key_values", () => {
    const tool = normalizeTool(payload("Edit", { old_string: "a" }));

    expect(tool.detail).toMatchObject({ kind: "generic", fields: [["old_string", "a"]] });
  });

  it("claude_bash_should_have_no_exit_code_before_its_result_arrives", () => {
    const running = normalizeTool(payload("Bash", { command: "pnpm test" }, { result: null }));
    const done = normalizeTool(payload("Bash", { command: "pnpm test" }, { result: "ok" }));

    expect(running.detail).toMatchObject({ kind: "command", exitCode: null });
    expect(done.detail).toMatchObject({ kind: "command", exitCode: 0 });
  });
});
