import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import type { ApiClient } from "../../../api/apiClient";
import type { PendingInput } from "../../../api/types/pendingInputs";
import { hostStore } from "../../../state/stores";
import { PendingInputCard } from "../PendingInputCard";

type Answer = "resolve" | "hang" | "fail";

const minute = 60_000;

function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

const approval: PendingInput = {
  id: "input-approval",
  sessionId: "agent-oauth",
  laneId: "lane-oauth-refresh",
  kind: "Approval",
  source: "Managed",
  status: "Open",
  action: "RunCommand",
  title: "Run the identity-provider integration tests?",
  detail: "dotnet test --filter OAuthRefresh",
  reason: "The targeted unit tests pass; the provider stub covers the timeout path.",
  workingDirectory: "/Users/dev/lanes/oauth-refresh",
  toolName: "Bash",
  toolUseId: "use-17",
  toolInput: JSON.stringify({ command: "dotnet test --filter OAuthRefresh", timeout: 120000, description: "Run OAuth refresh tests" }),
  questions: [],
  canAllowForSession: true,
  isSubagent: false,
  createdAt: ago(minute),
  resolvedAt: null,
  decision: null
};

const hookApproval: PendingInput = {
  ...approval,
  id: "input-hook",
  source: "Hook",
  isSubagent: true,
  action: "EditFile",
  title: "Edit src/http/retry.ts?",
  detail: "- const attempts = 3;\n+ const attempts = config.retry.attempts ?? 3;",
  reason: null,
  toolName: "Edit",
  toolInput: JSON.stringify({ file_path: "src/http/retry.ts", old_string: "const attempts = 3;", new_string: "const attempts = config.retry.attempts ?? 3;" }),
  canAllowForSession: false,
  createdAt: ago(4 * minute)
};

const question: PendingInput = {
  ...approval,
  id: "input-question",
  kind: "Question",
  action: "AnswerQuestions",
  title: "Keep the old coupon field or remove it?",
  detail: null,
  reason: null,
  workingDirectory: null,
  toolName: "AskUserQuestion",
  toolInput: null,
  canAllowForSession: false,
  questions: [
    {
      header: "Coupon",
      question: "Keep the old coupon field or remove it?",
      multiSelect: false,
      options: [
        { label: "Keep it", description: "Leave the field below the summary." },
        { label: "Remove it", description: "Drop the field and its styles." }
      ]
    }
  ]
};

const questions: PendingInput = {
  ...question,
  id: "input-questions",
  title: "Two choices before the checkout redesign ships",
  questions: [
    {
      header: "Layout",
      question: "Which summary layout should ship?",
      multiSelect: false,
      options: [
        { label: "Sidebar", description: "Summary stays visible on the right." },
        { label: "Stacked", description: "Summary sits below the form." }
      ]
    },
    {
      header: "Payments",
      question: "Which wallets should the first release show?",
      multiSelect: true,
      options: [
        { label: "Apple Pay", description: null },
        { label: "Google Pay", description: null },
        { label: "PayPal", description: "Needs the merchant account first." }
      ]
    }
  ]
};

const plan: PendingInput = {
  ...approval,
  id: "input-plan",
  kind: "Plan",
  action: "ReviewPlan",
  title: "Plan: retry provider calls with backoff",
  detail: "## Steps\n\n1. Add `RetryPolicy` with exponential backoff and jitter.\n2. Wrap the token and userinfo calls.\n3. Cover timeouts with the provider stub.\n\n**Out of scope:** circuit breaking.",
  reason: null,
  toolName: "ExitPlanMode",
  toolInput: null,
  canAllowForSession: false
};

function buildClient(answer: Answer): ApiClient {
  return {
    answerPendingInput: (id: string) => {
      if (answer === "hang") {
        return new Promise(() => undefined);
      }
      if (answer === "fail") {
        return Promise.reject(new ApiError(409, "The agent stopped before the answer arrived.", "", "PendingInput.SessionGone", {}, []));
      }
      return Promise.resolve({ ...approval, id, status: "Answered" });
    },
    dismissPendingInput: async (id: string) => ({ ...approval, id, status: "Dismissed" }),
    getPendingInputs: async () => []
  } as unknown as ApiClient;
}

function Seeded({ input, answer = "resolve", shortcuts = false, compact = false }: { input: PendingInput; answer?: Answer; shortcuts?: boolean; compact?: boolean }) {
  useState(() => hostStore.set({ kind: "connected", client: buildClient(answer), streamConnected: true }));
  useEffect(() => () => hostStore.set({ kind: "starting" }), []);
  return (
    <div className="w-[440px]">
      <PendingInputCard input={input} shortcuts={shortcuts} compact={compact} />
    </div>
  );
}

const meta = {
  title: "App/Lane/Chat/Approval",
  component: PendingInputCard,
  args: { input: approval },
  parameters: {
    docs: {
      description: {
        component:
          "Approval, question, plan and input requests an agent waits on, as shown in the Home lane panel and the lane chat. Approvals offer Deny, Allow for session and Allow once (A, ⇧A, D with `shortcuts`); the tool input opens in a collapsible. Questions show one option group per question with an Other answer. The host client is mocked."
      }
    }
  }
} satisfies Meta<typeof PendingInputCard>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Approval: Story = {
  render: () => <Seeded input={approval} shortcuts />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await expect(card.getByRole("heading", { name: "Run the identity-provider integration tests?" })).toBeVisible();
    await expect(card.getByText("Approval")).toBeVisible();
    await expect(card.queryByText("Run a command")).not.toBeInTheDocument();
    await expect(card.getByRole("button", { name: /Allow once/ })).toHaveAttribute("aria-keyshortcuts", "A");
    await expect(card.queryByText(/"timeout": 120000/)).not.toBeInTheDocument();
    await userEvent.click(card.getByRole("button", { name: "Tool input" }));
    await waitFor(() => expect(card.getByText(/"timeout": 120000/)).toBeVisible());
  }
};

export const ApprovalLight: Story = { ...Approval, globals: { theme: "light" } };

const longCommandApproval: PendingInput = {
  ...approval,
  id: "input-long-command",
  title: "Run a command",
  detail: "pnpm install --frozen-lockfile\npnpm lint\npnpm exec tsc -b\npnpm vitest run src/auth"
};

export const CompactApproval: Story = {
  render: () => <Seeded input={longCommandApproval} shortcuts compact />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await expect(card.getByRole("heading", { name: "Run a command" })).toBeVisible();
    await expect(card.queryByText("Approval")).not.toBeInTheDocument();
    await expect(card.getByText(/· The targeted unit tests pass/)).toBeVisible();
    await expect(canvasElement.querySelector("code[data-clamped]")).not.toBeNull();
    await userEvent.click(card.getByRole("button", { name: "Show full command" }));
    await waitFor(() => expect(canvasElement.querySelector("code[data-clamped]")).toBeNull());
    await expect(card.getByRole("button", { name: /Allow for session/ })).toHaveAttribute("aria-keyshortcuts", "Shift+A");
  }
};

export const CompactApprovalLight: Story = { ...CompactApproval, globals: { theme: "light" } };

export const ApprovalFromTerminal: Story = {
  render: () => <Seeded input={hookApproval} />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await expect(card.getByText("Subagent")).toBeVisible();
    await expect(card.getByText("Terminal")).toBeVisible();
    await expect(card.queryByRole("button", { name: "Allow for session" })).not.toBeInTheDocument();
  }
};

export const ApprovalFromTerminalLight: Story = { ...ApprovalFromTerminal, globals: { theme: "light" } };

export const SingleQuestion: Story = {
  render: () => <Seeded input={question} />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await expect(card.getAllByText("Keep the old coupon field or remove it?")).toHaveLength(2);
    await expect(card.getByRole("button", { name: "Send answers" })).toBeDisabled();
    await userEvent.click(card.getByRole("radio", { name: /Remove it/ }));
    await expect(card.getByRole("button", { name: "Send answers" })).toBeEnabled();
  }
};

export const SingleQuestionLight: Story = { ...SingleQuestion, globals: { theme: "light" } };

export const MultipleQuestions: Story = {
  render: () => <Seeded input={questions} />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await userEvent.click(card.getByRole("radio", { name: /Sidebar/ }));
    await userEvent.click(card.getByRole("checkbox", { name: /Apple Pay/ }));
    await userEvent.click(card.getAllByRole("checkbox", { name: "Other" })[0]);
    await expect(card.getByRole("button", { name: "Send answers" })).toBeDisabled();
    await userEvent.type(card.getByRole("textbox", { name: /Which wallets/ }), "Klarna");
    await expect(card.getByRole("button", { name: "Send answers" })).toBeEnabled();
  }
};

export const MultipleQuestionsLight: Story = { ...MultipleQuestions, globals: { theme: "light" } };

export const PlanReview: Story = {
  render: () => <Seeded input={plan} />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await expect(card.getByText("Plan review")).toBeVisible();
    await expect(card.getByRole("button", { name: "Approve plan" })).toBeVisible();
    await expect(card.getByRole("combobox", { name: /Mode after approval/i })).toBeVisible();
  }
};

export const PlanReviewLight: Story = { ...PlanReview, globals: { theme: "light" } };

export const Answering: Story = {
  render: () => <Seeded input={approval} answer="hang" shortcuts />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await waitFor(() => expect(card.getByRole("button", { name: /Allow once/ })).not.toHaveAttribute("aria-disabled"));
    await userEvent.click(card.getByRole("button", { name: /Allow once/ }));
    await waitFor(() => expect(card.getByRole("article")).toHaveAttribute("aria-busy", "true"));
    await expect(card.getByRole("button", { name: /Deny/ })).toBeDisabled();
  }
};

export const AnswerFailed: Story = {
  render: () => <Seeded input={question} answer="fail" />,
  play: async ({ canvasElement }) => {
    const card = within(canvasElement);
    await userEvent.click(card.getByRole("radio", { name: /Keep it/ }));
    await waitFor(() => expect(card.getByRole("button", { name: "Send answers" })).not.toHaveAttribute("aria-disabled"));
    await userEvent.click(card.getByRole("button", { name: "Send answers" }));
    await expect(await card.findByRole("alert")).toBeVisible();
  }
};

export const AnswerFailedLight: Story = { ...AnswerFailed, globals: { theme: "light" } };
