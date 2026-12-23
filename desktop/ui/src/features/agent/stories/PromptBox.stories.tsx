import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { AgentSession } from "../../../api/types/agents";
import type { AgentCatalogEntry } from "../../../api/types/agentCatalog";
import type { PendingInputKind } from "../../../api/types/pendingInputs";
import { PromptBox } from "../PromptBox";
import { catalogAgent, codexAgent, displayText } from "../../../test/fixtures";
import type { ComposerAttachment } from "../../../components/attachments/useAttachments";
import { codexSession, composerAttachments, oauthEvents, oauthSession, runningEvents, runningSession, SeededAgent, staticAttachments } from "./agentStoryData";

interface BoxProps {
  session?: AgentSession;
  items?: ComposerAttachment[];
  pending?: PendingInputKind | null;
  agents?: AgentCatalogEntry[];
  running?: boolean;
}

function Box({ session = oauthSession, items = [], pending = null, agents, running = false }: BoxProps) {
  return (
    <SeededAgent scenario={{ sessions: [session], agents }}>
      <div className="flex h-[560px] w-[880px] flex-col justify-end">
        <PromptBox session={session} events={running ? runningEvents : oauthEvents} context={null} attachments={staticAttachments(items)} pending={pending} />
      </div>
    </SeededAgent>
  );
}

function body(canvasElement: HTMLElement) {
  return within(canvasElement.ownerDocument.body);
}

const meta = {
  title: "App/Lane/Chat/Composer",
  component: PromptBox,
  args: { session: oauthSession, events: [], context: null, attachments: staticAttachments() },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Composer under the chat of a managed agent run: attachments, model picker, permission mode chip, slash commands, usage limits and Send. While the agent works it shows Stop and queues or steers messages; with a pending request Send becomes Deny and send. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof PromptBox>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Empty: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByPlaceholderText("Message Claude…")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Send ↑" })).toBeDisabled();
    await expect(canvas.getByTestId("agent-model-picker")).toHaveTextContent("Opus 5.5");
  }
};

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const WithText: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(canvas.getByRole("textbox", { name: "Message the agent" }), "Also add a test for a 503 from the provider.");
    await expect(canvas.getByRole("button", { name: "Send ↑" })).toBeEnabled();
  }
};

export const WithTextLight: Story = { ...WithText, globals: { theme: "light" } };

export const Attachments: Story = {
  render: () => <Box items={composerAttachments} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const tray = canvas.getByRole("list", { name: "Attachments" });
    await expect(within(tray).getAllByRole("listitem")).toHaveLength(4);
    await expect(tray).toHaveTextContent("session.mov is empty.");
    await expect(within(tray).getByLabelText("Uploading refresh-log.txt")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Send ↑" })).toBeDisabled();
  }
};

export const AttachmentsLight: Story = { ...Attachments, globals: { theme: "light" } };

export const AttachmentPreview: Story = {
  render: () => <Box items={composerAttachments.slice(0, 2)} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: "Preview login-error.png" }));
    const dialog = await body(canvasElement).findByRole("dialog", { name: "login-error.png" });
    await expect(dialog).toHaveTextContent("178.1 KB");
  }
};

export const AttachmentPreviewLight: Story = { ...AttachmentPreview, globals: { theme: "light" } };

export const SlashCommands: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "/ commands" }));
    const menu = await canvas.findByRole("listbox", { name: "Commands" });
    await expect(within(menu).getByRole("option", { name: /\/clear/ })).toBeVisible();
    await expect(within(menu).getAllByRole("option").length).toBeGreaterThan(5);
  }
};

export const SlashCommandsLight: Story = { ...SlashCommands, globals: { theme: "light" } };

export const SlashModes: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(canvas.getByRole("textbox", { name: "Message the agent" }), "/mode ");
    const menu = await canvas.findByRole("listbox", { name: "Modes" });
    await expect(within(menu).getByRole("option", { name: /Accept edits/ })).toHaveAttribute("aria-current", "true");
  }
};

export const SlashModesLight: Story = { ...SlashModes, globals: { theme: "light" } };

export const ModeMenu: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: "Accept edits" }));
    const menu = await body(canvasElement).findByRole("menu");
    await waitFor(() => expect(within(menu).getByRole("menuitem", { name: /Plan only/ })).toBeVisible());
    await expect(menu).toHaveTextContent("Claude runs this lane · set when it started");
  }
};

export const ModeMenuLight: Story = { ...ModeMenu, globals: { theme: "light" } };

export const ModelPicker: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByTestId("agent-model-picker"));
    await userEvent.click(await body(canvasElement).findByRole("menuitem", { name: "Claude" }));
    const option = await body(canvasElement).findByRole("menuitemradio", { name: "Sonnet 5.5" });
    await waitFor(() => expect(option).toBeVisible());
  }
};

export const ModelPickerLight: Story = { ...ModelPicker, globals: { theme: "light" } };

export const HelpDialog: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(canvas.getByRole("textbox", { name: "Message the agent" }), "/help{Enter}");
    const dialog = await body(canvasElement).findByRole("dialog", { name: "Chat commands" });
    await expect(dialog).toHaveTextContent("/mode <mode>");
    await expect(dialog).toHaveTextContent("Edit your last message (empty box)");
  }
};

export const HelpDialogLight: Story = { ...HelpDialog, globals: { theme: "light" } };

export const ClearConfirm: Story = {
  render: () => <Box />,
  play: async ({ canvasElement }) => {
    await userEvent.type(within(canvasElement).getByRole("textbox", { name: "Message the agent" }), "/clear{Enter}");
    await expect(await body(canvasElement).findByRole("alertdialog", { name: "Clear the session?" })).toBeVisible();
  }
};

export const Working: Story = {
  render: () => <Box session={runningSession} running />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByPlaceholderText("Queue a message for Claude. It reads it after this reply.")).toBeVisible();
    await expect(canvas.getByRole("button", { name: /^Stop/ })).toBeVisible();
  }
};

export const WorkingLight: Story = { ...Working, globals: { theme: "light" } };

export const WorkingCodex: Story = {
  render: () => <Box session={{ ...codexSession, status: "Running" }} running />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByPlaceholderText("Message Codex. It reads it during this reply.")).toBeVisible();
  }
};

export const WorkingCodexLight: Story = { ...WorkingCodex, globals: { theme: "light" } };

export const PendingRequest: Story = {
  render: () => <Box pending="Approval" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByPlaceholderText("Reply to deny the pending request and tell the agent what to do instead")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Deny and send" })).toBeVisible();
  }
};

export const PendingRequestLight: Story = { ...PendingRequest, globals: { theme: "light" } };

export const PendingQuestion: Story = {
  render: () => <Box pending="Question" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByPlaceholderText("Answer in the card above or type a different reply")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Send reply" })).toBeVisible();
  }
};

const signedOut = catalogAgent({
  readiness: { ...catalogAgent().readiness, state: "NotReady", failedStep: "SignIn", message: displayText("Claude is not signed in. Run claude login in a terminal.", "Agent.NotSignedIn") }
});

export const AgentNotReady: Story = {
  render: () => <Box agents={[signedOut, codexAgent()]} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByTestId("composer-blocked")).toHaveTextContent("Claude is not signed in.");
    await expect(canvas.getByRole("button", { name: "Send ↑" })).toBeDisabled();
  }
};

export const AgentNotReadyLight: Story = { ...AgentNotReady, globals: { theme: "light" } };
