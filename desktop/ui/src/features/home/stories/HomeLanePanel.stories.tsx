import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import { HomePage } from "../HomePage";
import { loaded, baseConflict, Seeded, markdownScenario, statesScenario, laneRow } from "./homeStoryData";

const meta = {
  title: "App/Home/Lane panel",
  component: HomePage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "The side panel Home opens for the selected lane: chat tail, approvals, questions, conflict cards and the composer. A / ⇧A / D answer the selected approval. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof HomePage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Question: Story = {
  render: () => <Seeded scenario={loaded} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: /^checkout-redesign.*Answer a question/ }));
    const panel = canvas.getByRole("complementary", { name: "Lane checkout-redesign" });
    await expect(within(panel).getByRole("heading", { name: "Keep the old coupon field or remove it?" })).toBeVisible();
  }
};

export const QuestionLight: Story = { ...Question, globals: { theme: "light" } };

export const Approval: Story = {
  render: () => <Seeded scenario={loaded} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "oauth-refresh"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane oauth-refresh" }));
    await expect(panel.getByRole("heading", { name: "Run the identity-provider integration tests?" })).toBeVisible();
    await expect(panel.getByRole("button", { name: "Deny" })).toBeVisible();
    await expect(panel.getByRole("button", { name: /Allow for session/ })).toBeVisible();
    await expect(panel.getByRole("button", { name: /Allow once/ })).toBeVisible();
  }
};

export const ApprovalLight: Story = { ...Approval, globals: { theme: "light" } };

export const Running: Story = {
  render: () => <Seeded scenario={statesScenario} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "retry-policy"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane retry-policy" }));
    await expect(await panel.findByText("Running the provider test suite with the new backoff.")).toBeVisible();
    await expect(panel.getByRole("button", { name: "Stop" })).toBeVisible();
  }
};

export const RunningLight: Story = { ...Running, globals: { theme: "light" } };

export const Failed: Story = {
  render: () => <Seeded scenario={statesScenario} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "image-cdn"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane image-cdn" }));
    await expect(await panel.findByText("The agent stopped: the usage limit was reached.")).toBeVisible();
    await expect(panel.getByRole("textbox", { name: "Message image-cdn" })).toBeVisible();
  }
};

export const FailedLight: Story = { ...Failed, globals: { theme: "light" } };

export const KeyboardApproval: Story = {
  render: () => <Seeded scenario={loaded} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await laneRow(canvasElement, "oauth-refresh"));
    await expect(canvas.getByRole("heading", { name: "Run the identity-provider integration tests?" })).toBeVisible();
    await waitFor(() => expect(canvas.getByRole("button", { name: /Allow once/ })).not.toHaveAttribute("aria-disabled"));
    await userEvent.keyboard("a");
    await waitFor(() => expect(canvas.queryByRole("heading", { name: "Run the identity-provider integration tests?" })).not.toBeInTheDocument());
  }
};

export const BaseConflict: Story = {
  render: () => <Seeded scenario={baseConflict} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "1 thing needs you: Conflict: Conflicts with main · 2 files" }));
    const panel = canvas.getByRole("complementary", { name: "Lane schema-v2" });
    await expect(within(panel).getByRole("heading", { name: "Conflicts with main" })).toBeVisible();
    await expect(within(panel).getByRole("button", { name: "Resolve with agent" })).toBeVisible();
  }
};

export const BaseConflictLight: Story = { ...BaseConflict, globals: { theme: "light" } };

export const AnswerError: Story = {
  render: () => <Seeded scenario={{ ...loaded, answerError: new ApiError(409, "The agent stopped before the answer arrived.", "", "PendingInput.SessionGone", {}, []) }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await laneRow(canvasElement, "oauth-refresh"));
    const panel = canvas.getByRole("complementary", { name: "Lane oauth-refresh" });
    await waitFor(() => expect(within(panel).getByRole("button", { name: /Allow once/ })).not.toHaveAttribute("aria-disabled"));
    await userEvent.click(within(panel).getByRole("button", { name: /Allow once/ }));
    await expect(await within(panel).findByRole("alert")).toBeVisible();
  }
};

export const PlainTextPreviews: Story = {
  render: () => <Seeded scenario={markdownScenario} width={1280} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const row = await canvas.findByRole("button", { name: /^oauth-refresh/ });
    await expect(row).toHaveTextContent("Fix OAuth refresh in tokenRefresh.ts");
    await expect(row).not.toHaveTextContent("**");
    await userEvent.click(row);
    const chatLog = within(await canvas.findByRole("log"));
    await expect(await chatLog.findByText(/^Done\. The expiry is now normalized in tokenRefresh\.ts:/)).toBeVisible();
    await expect(chatLog.getByText(/Fix the refresh for API-12\./)).toBeVisible();
    await expect(canvas.getByRole("complementary", { name: "Lane oauth-refresh" })).not.toHaveTextContent("**");
  }
};

export const PlainTextPreviewsLight: Story = { ...PlainTextPreviews, globals: { theme: "light" } };

export const NoAgentLane: Story = {
  render: () => <Seeded scenario={statesScenario} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "metrics-export"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane metrics-export" }));
    await expect(panel.getByText("No agent in this lane yet")).toBeVisible();
    await expect(panel.getByText("No agent in this lane yet")).toBeVisible();
    await expect(panel.queryByText(/Send a message/)).not.toBeInTheDocument();
  }
};

export const NoAgentLaneLight: Story = { ...NoAgentLane, globals: { theme: "light" } };

export const ConflictCard: Story = {
  render: () => <Seeded scenario={loaded} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "retry-policy"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane retry-policy" }));
    const heading = panel.getByRole("heading", { name: "oauth-refresh and retry-policy change the same file" });
    await expect(heading).toBeVisible();
    const card = within(heading.closest("article")!);
    await expect(card.getByRole("list", { name: "Shared files" })).toHaveTextContent("src/http/client.ts");
    await expect(card.getByRole("button", { name: "Open repository" })).toBeVisible();
    await expect(card.getByRole("button", { name: "Open diff" })).toBeVisible();
  }
};

export const ConflictCardLight: Story = { ...ConflictCard, globals: { theme: "light" } };

export const Composer: Story = {
  render: () => <Seeded scenario={loaded} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "retry-policy"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane retry-policy" }));
    const composer = panel.getByRole("textbox", { name: "Message retry-policy" });
    await expect(panel.getByRole("button", { name: "Send ↑" })).toBeDisabled();
    await userEvent.type(composer, "Also cap the backoff at 30 seconds.");
    await expect(panel.getByRole("button", { name: "Send ↑" })).toBeEnabled();
  }
};

export const ComposerLight: Story = { ...Composer, globals: { theme: "light" } };

export const ObservedLane: Story = {
  render: () => <Seeded scenario={loaded} width={1280} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await laneRow(canvasElement, "docs-sync"));
    const panel = within(within(canvasElement).getByRole("complementary", { name: "Lane docs-sync" }));
    await expect(panel.getByText("Connected · running in your terminal")).toBeVisible();
    await expect(panel.getByRole("button", { name: "Continue in Laneforge" })).toBeVisible();
  }
};
