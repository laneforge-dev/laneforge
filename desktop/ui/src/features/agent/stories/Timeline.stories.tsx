import type { Meta, StoryObj } from "@storybook/react-vite";
import type { ReactNode } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { AgentEvent, AgentSession } from "../../../api/types/agents";
import { EventStream } from "../EventStream";
import { EarlierRuns } from "../EarlierRuns";
import { WorkingIndicator } from "../WorkingIndicator";
import { VerificationCard } from "../VerificationCard";
import { RunDivider } from "../RunDivider";
import {
  ago,
  chat,
  earlierEvents,
  earlierRun,
  oauthEvents,
  oauthSession,
  runningEvents,
  runningSession,
  SeededAgent,
  toolCall,
  type AgentScenario
} from "./agentStoryData";

function Stream({ events, footer, earlier, scenario }: { events: AgentEvent[]; footer?: ReactNode; earlier?: ReactNode; scenario?: AgentScenario }) {
  return (
    <SeededAgent scenario={scenario}>
      <div className="flex h-[720px] flex-col">
        <EventStream events={events} context={null} loading={false} footer={footer} earlier={earlier} />
      </div>
    </SeededAgent>
  );
}

const meta = {
  title: "App/Lane/Chat/Timeline",
  component: EventStream,
  args: { events: [], context: null, loading: false },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Chat timeline of one agent run: your prompts on the right, agent text, thinking and tool cards on the left, file chips, errors, status lines and a summary after each turn. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof EventStream>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Conversation: Story = {
  render: () => <Stream events={oauthEvents} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const list = await canvas.findByRole("list", { name: "Chat" });
    await expect(list).toHaveTextContent("Fix OAuth token refresh after provider timeouts");
    const group = list.querySelector<HTMLElement>("[data-tool-group]")?.closest("button");
    if (group && group.getAttribute("aria-expanded") === "false") {
      await userEvent.click(group);
    }
    const edit = within(list).getByRole("button", { name: /Edit .*tokenRefresh\.ts/ });
    await userEvent.click(edit);
    await expect(edit).toHaveAttribute("aria-expanded", "true");
    await expect(list).toHaveTextContent("Reply finished");
  }
};

export const ConversationLight: Story = { ...Conversation, globals: { theme: "light" } };

const attachmentEvents = chat(oauthSession.id, [
  {
    kind: "Prompt",
    text: "The login page shows this error after the refresh. Trace attached.",
    attachments: [
      { id: "att-1", name: "login-error.png", mediaType: "image/png", sizeBytes: 182_400, kind: "Image", delivery: "Native" },
      { id: "att-2", name: "provider-trace.har", mediaType: "application/json", sizeBytes: 1_240_000, kind: "File", delivery: "Path" },
      { id: "att-3", name: "refresh-spec.pdf", mediaType: "application/pdf", sizeBytes: 96_000, kind: "File", delivery: "Path" }
    ]
  },
  { kind: "Text", text: "The trace shows the provider returning `expires_at` without an offset. That matches the screenshot." },
  { kind: "Prompt", text: "Keep the old cookie name for now." },
  { kind: "Usage", costUsd: 0.04, inputTokens: 3_200, outputTokens: 410, costSource: "Estimated", usage: { model: "opus", inputTokens: 3_200, cachedInputTokens: 2_800, cacheWriteTokens: 0, outputTokens: 410, reasoningTokens: 0, contextTokens: null, contextWindow: null, occurredAt: null } }
]);

export const PromptWithAttachments: Story = {
  render: () => <Stream events={attachmentEvents} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const sent = await canvas.findByRole("list", { name: "Attached files" });
    await expect(sent).toHaveTextContent("provider-trace.har");
    await waitFor(() => expect(within(sent).getByRole("button", { name: "Preview login-error.png" })).toBeEnabled());
    await expect(canvas.getByText("sent during the reply")).toBeVisible();
  }
};

export const PromptWithAttachmentsLight: Story = { ...PromptWithAttachments, globals: { theme: "light" } };

export const AttachmentPreview: Story = {
  render: () => <Stream events={attachmentEvents} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const preview = await canvas.findByRole("button", { name: "Preview login-error.png" });
    await waitFor(() => expect(preview).toBeEnabled());
    await userEvent.click(preview);
    const dialog = await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "login-error.png" });
    await expect(within(dialog).getByRole("img", { name: "login-error.png" })).toBeVisible();
  }
};

export const AttachmentPreviewLight: Story = { ...AttachmentPreview, globals: { theme: "light" } };

const statusEvents = chat(oauthSession.id, [
  { kind: "Prompt", text: "Run the full suite and push if it is green." },
  ...toolCall("s1", "Bash", { command: "pnpm test" }, "Exit code 1\n FAIL src/http/client.test.ts > retries once on 503\n AssertionError: expected 2 calls, got 1", { isError: true }),
  { kind: "Error", text: "The provider sandbox rejected the request: rate limit reached. Try again in 40 s." },
  { kind: "Interrupted" },
  { kind: "ModeChanged", text: "plan" },
  { kind: "Cleared" },
  { kind: "Status", status: "Stopped" }
]);

export const ErrorsAndStatus: Story = {
  render: () => <Stream events={statusEvents} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("note")).toHaveTextContent("rate limit reached");
    await expect(canvas.getByRole("button", { name: /Bash pnpm test/ })).toHaveTextContent("failed");
    await expect(canvas.getByText(/^Mode: /)).toBeVisible();
    await expect(canvas.getByRole("separator", { name: "New session" })).toBeVisible();
    await expect(canvas.getByText("Agent stopped")).toBeVisible();
  }
};

export const ErrorsAndStatusLight: Story = { ...ErrorsAndStatus, globals: { theme: "light" } };

function workingFooter(session: AgentSession, events: AgentEvent[]) {
  return <WorkingIndicator session={session} events={events} />;
}

export const Working: Story = {
  render: () => <Stream events={runningEvents} footer={workingFooter(runningSession, runningEvents)} />,
  play: async ({ canvasElement }) => {
    const status = await within(canvasElement).findByRole("status");
    await expect(status).toHaveTextContent("Working…");
    await expect(status).toHaveTextContent("pnpm vitest run src/auth --reporter=dot");
  }
};

export const WorkingLight: Story = { ...Working, globals: { theme: "light" } };

export const VerificationPassed: Story = {
  render: () => <Stream events={oauthEvents} footer={<VerificationCard verification={{ command: "pnpm test", passed: true, finishedAt: ago(2 * 60_000) }} />} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Verification complete")).toBeVisible();
  }
};

export const VerificationPassedLight: Story = { ...VerificationPassed, globals: { theme: "light" } };

export const VerificationFailed: Story = {
  render: () => <Stream events={oauthEvents} footer={<VerificationCard verification={{ command: "dotnet test backend/Laneforge.slnx", passed: false, finishedAt: ago(60_000) }} />} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Verification failed")).toBeVisible();
  }
};

export const VerificationFailedLight: Story = { ...VerificationFailed, globals: { theme: "light" } };

const runsScenario: AgentScenario = { sessions: [earlierRun, oauthSession], events: { [earlierRun.id]: earlierEvents, [oauthSession.id]: oauthEvents } };

export const EarlierRunsCollapsed: Story = {
  render: () => (
    <Stream
      scenario={runsScenario}
      events={oauthEvents}
      earlier={<EarlierRuns runs={[earlierRun]} latest={oauthSession} context={null} focusRunId={null} focusSequence={null} />}
    />
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const run = await canvas.findByRole("button", { name: /^Session 1 · Claude/ });
    await expect(run).toHaveAttribute("aria-expanded", "false");
    await expect(canvas.getByRole("separator", { name: /^Session 2 · Claude/ })).toBeVisible();
  }
};

export const EarlierRunsCollapsedLight: Story = { ...EarlierRunsCollapsed, globals: { theme: "light" } };

export const EarlierRunOpen: Story = {
  render: EarlierRunsCollapsed.render,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: /^Session 1 · Claude/ }));
    await expect(await canvas.findByRole("list", { name: "Session 1 chat" })).toHaveTextContent("Reproduced it");
  }
};

export const EarlierRunOpenLight: Story = { ...EarlierRunOpen, globals: { theme: "light" } };

export const RunDividerLight: Story = {
  render: () => (
    <SeededAgent>
      <div className="w-[720px] p-6">
        <RunDivider run={oauthSession} number={3} />
      </div>
    </SeededAgent>
  ),
  globals: { theme: "light" }
};

export const RunDividerOnly: Story = {
  render: () => (
    <SeededAgent>
      <div className="w-[720px] p-6">
        <RunDivider run={oauthSession} number={3} />
      </div>
    </SeededAgent>
  ),
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("separator")).toHaveAccessibleName(/^Session 3 · Claude · .+ · Fix OAuth token refresh after provider timeouts$/);
  }
};

export const Empty: Story = {
  render: () => <Stream events={[]} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("No messages yet. Send a message to start.")).toBeVisible();
  }
};

export const Loading: Story = {
  render: () => (
    <SeededAgent>
      <div className="flex h-[480px] flex-col">
        <EventStream events={[]} context={null} loading />
      </div>
    </SeededAgent>
  )
};
