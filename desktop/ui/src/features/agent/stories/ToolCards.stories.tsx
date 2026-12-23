import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { ToolCard } from "../timeline/tools/ToolCard";
import type { ToolPayload } from "../../../domain/timeline/tools/ToolPayload";

function payload(name: string, input: object | null, result: string | null, overrides: Partial<ToolPayload> = {}): ToolPayload {
  return { name, input: input === null ? null : JSON.stringify(input), result, resultData: null, isError: false, ...overrides };
}

const lane = "/Users/dev/lanes/oauth-refresh";

const payloads = {
  command: payload("Bash", { command: "pnpm vitest run src/auth", description: "Run auth tests" }, " ✓ src/auth/tokenRefresh.test.ts (6 tests) 41ms\n ✓ src/auth/errors.test.ts (3 tests) 12ms\n\n Test Files  2 passed (2)\n      Tests  9 passed (9)"),
  commandFailed: payload("commandExecution", { command: "dotnet test backend/Laneforge.slnx" }, "Failed!  - Failed: 1, Passed: 412, Skipped: 0\n  LaneGitTests.Push_rejects_diverged_branch", {
    resultData: JSON.stringify({ exitCode: 1, durationMs: 18_400 }),
    isError: true
  }),
  commandRunning: payload("Bash", { command: "pnpm build" }, null),
  edit: payload("Edit", { file_path: `${lane}/src/auth/tokenRefresh.ts`, old_string: "export function refreshAt(expiresAt: string) {\n  return Date.parse(expiresAt) - 60_000;\n}", new_string: "export function refreshAt(expiresAt: string) {\n  const utc = toUtc(expiresAt);\n  return utc.getTime() - 60_000;\n}" }, "The file has been updated."),
  editMany: payload("fileChange", [
    { path: `${lane}/src/http/retry.ts`, kind: { type: "add" }, diff: "export const maxRetries = 1;\nexport const retryDelayMs = 250;\n" },
    { path: `${lane}/src/http/legacyRetry.ts`, kind: { type: "delete" }, diff: "export const retries = 3;\n" }
  ], "Applied 2 file changes."),
  read: payload("Read", { file_path: `${lane}/src/auth/errors.ts`, offset: 1, limit: 12 }, "1\texport class TokenExpiredError extends Error {}\n2\texport class ProviderTimeoutError extends Error {}\n3\t\n4\texport function isRetryable(error: unknown) {\n5\t  return error instanceof ProviderTimeoutError;\n6\t}", {
    resultData: JSON.stringify({ file: { startLine: 1, numLines: 12, totalLines: 64 } })
  }),
  search: payload("Grep", { pattern: "refreshToken\\(", path: "src", output_mode: "content" }, "src/auth/tokenRefresh.ts:18:  await refreshToken(session);\nsrc/http/client.ts:88:    return refreshToken(this.session);\nsrc/auth/session.ts:41:  refreshToken(current);", {
    resultData: JSON.stringify({ mode: "content", numLines: 3 })
  }),
  glob: payload("Glob", { pattern: "src/**/*.test.ts" }, "src/auth/tokenRefresh.test.ts\nsrc/auth/errors.test.ts\nsrc/http/client.test.ts", { resultData: JSON.stringify({ numFiles: 3, truncated: true }) }),
  webFetch: payload("WebFetch", { url: "https://datatracker.ietf.org/doc/html/rfc6749#section-6", prompt: "How should a client refresh an access token?" }, "The client sends grant_type=refresh_token with the refresh token to the token endpoint.", {
    resultData: JSON.stringify({ code: 200 })
  }),
  webSearch: payload("WebSearch", { query: "OAuth expires_in vs expires_at timezone" }, "1. RFC 6749 · expires_in is seconds from issue\n2. Provider docs · expires_at is a Unix timestamp"),
  mcp: payload("mcp__github__create_issue", { title: "Token refresh ignores UTC offset", repo: "acme/api-gateway", labels: "bug" }, "Created issue #318"),
  task: payload("Task", { subagent_type: "Explore", description: "Find every caller of refreshToken", prompt: "List every call site of refreshToken in src and how each handles errors." }, "Three callers: tokenRefresh.ts awaits it, client.ts retries once, session.ts ignores the error."),
  todo: payload("TodoWrite", {
    todos: [
      { content: "Reproduce the refresh timeout", status: "completed" },
      { content: "Normalize expiry to UTC", status: "completed" },
      { content: "Retry once on provider timeout", status: "in_progress" },
      { content: "Update the changelog", status: "pending" }
    ]
  }, null),
  question: payload("AskUserQuestion", {
    questions: [{ header: "Cookie", question: "Keep the old session cookie name or rename it to lf_session?", multiSelect: false, options: [{ label: "Keep" }, { label: "Rename" }] }]
  }, "User answered: Keep"),
  generic: payload("SlashCommand", { command: "/compact", reason: "context window at 82%" }, "Conversation compacted."),
  orphanResult: payload("result", null, "Background task finished after 12 s.")
} satisfies Record<string, ToolPayload>;

type Kind = keyof typeof payloads;

function Card({ kind }: { kind: Kind }) {
  return (
    <div className="w-[860px]">
      <ToolCard payload={payloads[kind]} context={null} />
    </div>
  );
}

const meta = {
  title: "App/Lane/Chat/Tool cards",
  component: ToolCard,
  args: { payload: payloads.command, context: null },
  parameters: {
    docs: {
      description: {
        component:
          "One card per tool call in the chat timeline. The header names the tool and its target with facts such as exit code, line range or match count. Edits and commands with output open by default, the rest open on click. Every card keeps the raw payload behind a second disclosure."
      }
    }
  }
} satisfies Meta<typeof ToolCard>;

export default meta;
type Story = StoryObj<typeof meta>;

function opened(kind: Kind, name: RegExp, check: (body: ReturnType<typeof within>) => Promise<void>): Story {
  return {
    render: () => <Card kind={kind} />,
    play: async ({ canvasElement }) => {
      const canvas = within(canvasElement);
      const toggle = canvas.getByRole("button", { name });
      if (toggle.getAttribute("aria-expanded") === "false") {
        await userEvent.click(toggle);
      }
      await expect(toggle).toHaveAttribute("aria-expanded", "true");
      await check(canvas);
    }
  };
}

export const Gallery: Story = {
  render: () => (
    <div className="grid w-[860px] gap-3">
      {(Object.keys(payloads) as Kind[]).map((kind) => (
        <ToolCard key={kind} payload={payloads[kind]} context={null} />
      ))}
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("button", { name: /Run dotnet test/ })).toHaveTextContent("exit 1");
    await expect(canvas.getByRole("button", { name: /Edit 2 files/ })).toBeVisible();
  }
};

export const GalleryLight: Story = { ...Gallery, globals: { theme: "light" } };

export const Command = opened("command", /Bash pnpm vitest run src\/auth/, async (canvas) => {
  await expect(canvas.getByLabelText("Command output")).toHaveTextContent("9 passed");
});

export const CommandLight: Story = { ...Command, globals: { theme: "light" } };

export const CommandFailed = opened("commandFailed", /Run dotnet test/, async (canvas) => {
  await expect(canvas.getByRole("button", { name: /Run dotnet test/ })).toHaveTextContent("18.4 s");
  await expect(canvas.getByLabelText("Command output")).toHaveTextContent("Push_rejects_diverged_branch");
});

export const CommandFailedLight: Story = { ...CommandFailed, globals: { theme: "light" } };

export const CommandRunning: Story = {
  render: () => <Card kind="commandRunning" />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("button", { name: /Bash pnpm build/ })).not.toHaveTextContent("exit");
  }
};

export const CommandRunningLight: Story = { ...CommandRunning, globals: { theme: "light" } };

export const Edit = opened("edit", /Edit .*tokenRefresh\.ts/, async (canvas) => {
  await expect(canvas.getByRole("group", { name: /^Diff of / })).toHaveTextContent("toUtc(expiresAt)");
});

export const EditLight: Story = { ...Edit, globals: { theme: "light" } };

export const EditManyFiles = opened("editMany", /Edit 2 files/, async (canvas) => {
  await expect(canvas.getAllByRole("group", { name: /^Diff of / })).toHaveLength(2);
});

export const EditManyFilesLight: Story = { ...EditManyFiles, globals: { theme: "light" } };

export const Read = opened("read", /Read .*errors\.ts/, async (canvas) => {
  await expect(canvas.getByRole("group", { name: "File content" })).toHaveTextContent("ProviderTimeoutError");
});

export const ReadLight: Story = { ...Read, globals: { theme: "light" } };

export const Search = opened("search", /Grep refreshToken/, async (canvas) => {
  await expect(canvas.getByLabelText("Search results")).toHaveTextContent("src/http/client.ts:88");
});

export const SearchLight: Story = { ...Search, globals: { theme: "light" } };

export const FileSearch = opened("glob", /Glob src/, async (canvas) => {
  await expect(canvas.getByRole("button", { name: /Glob src/ })).toHaveTextContent("3 files+");
});

export const WebFetch = opened("webFetch", /WebFetch .*rfc6749/, async (canvas) => {
  await expect(canvas.getByRole("button", { name: /WebFetch/ })).toBeVisible();
});

export const WebFetchLight: Story = { ...WebFetch, globals: { theme: "light" } };

export const WebSearch = opened("webSearch", /WebSearch OAuth/, async () => undefined);

export const Mcp = opened("mcp", /github · create_issue/, async (canvas) => {
  await expect(canvasRoot(canvas)).toHaveTextContent("Created issue #318");
});

export const McpLight: Story = { ...Mcp, globals: { theme: "light" } };

export const Task = opened("task", /Task Find every caller/, async (canvas) => {
  await expect(canvasRoot(canvas)).toHaveTextContent("Three callers");
});

export const TaskLight: Story = { ...Task, globals: { theme: "light" } };

export const Todo = opened("todo", /TodoWrite 2\/4 done/, async (canvas) => {
  await expect(canvasRoot(canvas)).toHaveTextContent("Retry once on provider timeout");
});

export const TodoLight: Story = { ...Todo, globals: { theme: "light" } };

export const Question = opened("question", /AskUserQuestion Keep the old session cookie/, async (canvas) => {
  await expect(canvasRoot(canvas)).toHaveTextContent("User answered: Keep");
});

export const QuestionLight: Story = { ...Question, globals: { theme: "light" } };

export const Generic = opened("generic", /SlashCommand \/compact/, async (canvas) => {
  await expect(canvasRoot(canvas)).toHaveTextContent("Conversation compacted.");
});

export const GenericLight: Story = { ...Generic, globals: { theme: "light" } };

export const OrphanResult = opened("orphanResult", /result/, async (canvas) => {
  await expect(canvas.getByLabelText("Tool result")).toHaveTextContent("Background task finished");
});

export const RawPayload: Story = {
  render: () => <Card kind="command" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: /^Bash / }));
    await userEvent.click(canvas.getByRole("button", { name: "Raw data" }));
    await expect(canvas.getByRole("region", { name: "Input" })).toHaveTextContent("\"command\": \"pnpm vitest run src/auth\"");
  }
};

export const RawPayloadLight: Story = { ...RawPayload, globals: { theme: "light" } };

function canvasRoot(canvas: ReturnType<typeof within>): HTMLElement {
  return canvas.getAllByRole("button")[0].closest("[data-slot=disclosure]") as HTMLElement;
}
