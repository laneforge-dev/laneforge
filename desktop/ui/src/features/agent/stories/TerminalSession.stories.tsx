import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import type { AgentSession } from "../../../api/types/agents";
import type { AgentCatalogEntry } from "../../../api/types/agentCatalog";
import { LiveMessageBox } from "../LiveMessageBox";
import { ObservedSessionBar } from "../ObservedSessionBar";
import { catalogAgent, codexAgent } from "../../../test/fixtures";
import { ago, composerAttachments, oauthSession, SeededAgent, staticAttachments } from "./agentStoryData";

const observed: AgentSession = {
  ...oauthSession,
  id: "agent-terminal",
  kind: "Observed",
  status: "Running",
  isConnected: true,
  title: "Tighten webhook signature checks"
};

const queued: AgentSession = {
  ...observed,
  queuedMessages: [
    { id: "q1", text: "Also reject signatures older than five minutes.", createdAt: ago(60_000), state: "Queued", updatedAt: ago(60_000) },
    {
      id: "q2",
      text: "",
      createdAt: ago(30_000),
      state: "Queued",
      updatedAt: ago(30_000),
      attachments: [{ id: "att-9", name: "webhook-payload.json", mediaType: "application/json", sizeBytes: 2_400, kind: "File", delivery: "Path" }]
    }
  ]
};

function Live({ session, agents, withAttachments = false }: { session: AgentSession; agents?: AgentCatalogEntry[]; withAttachments?: boolean }) {
  return (
    <SeededAgent scenario={{ sessions: [session], agents }}>
      <div className="w-[860px]">
        <LiveMessageBox session={session} attachments={staticAttachments(withAttachments ? composerAttachments.slice(0, 2) : [])} />
      </div>
    </SeededAgent>
  );
}

function Bar({ session, agents }: { session: AgentSession; agents?: AgentCatalogEntry[] }) {
  return (
    <SeededAgent scenario={{ sessions: [session], agents }}>
      <div className="w-[860px]">
        <ObservedSessionBar session={session} />
      </div>
    </SeededAgent>
  );
}

const meta = {
  title: "App/Lane/Chat/Terminal session",
  component: LiveMessageBox,
  args: { session: observed, attachments: staticAttachments() },
  parameters: {
    docs: {
      description: {
        component:
          "Composer and status bar for sessions that run in a terminal. Connected sessions get a message box with waiting messages that Laneforge hands over after the turn; sessions that are not connected show why and how to fix it."
      }
    }
  }
} satisfies Meta<typeof LiveMessageBox>;

export default meta;
type Story = StoryObj<typeof meta>;

export const MessageBox: Story = {
  render: () => <Live session={observed} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByPlaceholderText("Message the agent in its terminal")).toBeVisible();
    await expect(canvas.getByText(/Laneforge hands your message over/)).toBeVisible();
  }
};

export const MessageBoxLight: Story = { ...MessageBox, globals: { theme: "light" } };

export const SharedAgent: Story = {
  render: () => <Live session={{ ...observed, agentId: "codex" }} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("Codex receives queued messages after it finishes its current reply.")).toBeVisible();
  }
};

export const QueuedMessages: Story = {
  render: () => <Live session={queued} withAttachments />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const list = canvas.getByRole("list", { name: "Waiting messages" });
    await expect(within(list).getAllByRole("listitem")).toHaveLength(2);
    await expect(canvas.getByRole("button", { name: "Cancel message: webhook-payload.json" })).toBeVisible();
    await expect(canvas.getByRole("list", { name: "Attachments" })).toBeVisible();
  }
};

export const QueuedMessagesLight: Story = { ...QueuedMessages, globals: { theme: "light" } };

export const NotConnected: Story = {
  render: () => <Bar session={{ ...observed, isConnected: false }} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("Not connected. Laneforge connects when Claude next calls the plugin.")).toBeVisible();
  }
};

export const NotConnectedLight: Story = { ...NotConnected, globals: { theme: "light" } };

export const PluginMissing: Story = {
  render: () => <Bar session={{ ...observed, isConnected: false }} agents={[catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent()]} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("Not connected. The Laneforge plugin for Claude is not installed.")).toBeVisible();
  }
};

export const PluginMissingLight: Story = { ...PluginMissing, globals: { theme: "light" } };

export const Ended: Story = {
  render: () => <Bar session={{ ...observed, isConnected: false, status: "Stopped" }} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByText("Session ended in the terminal.")).toBeVisible();
  }
};

export const EndedLight: Story = { ...Ended, globals: { theme: "light" } };
