import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { AgentMode } from "../../../api/types/agents";
import { AgentModeChip } from "../AgentModeChip";
import { PermissionModeChip } from "../../../components/agents/PermissionModeChip";

function ChatChip({ initial, agentId = "claude-code", disabled = false }: { initial: AgentMode | null; agentId?: string; disabled?: boolean }) {
  const [mode, setMode] = useState(initial);
  return (
    <div className="grid min-h-[320px] place-items-end justify-start p-6">
      <AgentModeChip agent={agentId === "codex" ? "Codex" : "Claude"} agentId={agentId} mode={mode} unknownLabel="bypassPermissions" disabled={disabled} onChange={setMode} />
    </div>
  );
}

function StartChip({ initial, agentId = "claude-code" }: { initial: AgentMode; agentId?: string }) {
  const [mode, setMode] = useState(initial);
  return (
    <div className="grid min-h-[320px] place-items-end justify-start p-6">
      <PermissionModeChip value={mode} onChange={setMode} agentId={agentId} />
    </div>
  );
}

function body(canvasElement: HTMLElement) {
  return within(canvasElement.ownerDocument.body);
}

const meta = {
  title: "App/Lane/Chat/Permission chip",
  component: AgentModeChip,
  args: { agent: "Claude", mode: "acceptEdits", onChange: () => undefined },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Permission mode chips. The chat chip switches the mode of a running session from the next message; the start chip picks the mode before a lane starts and explains it in a tooltip. Hints name what the chosen agent may do on its own."
      }
    }
  }
} satisfies Meta<typeof AgentModeChip>;

export default meta;
type Story = StoryObj<typeof meta>;

export const ChatChipClosed: Story = {
  render: () => <ChatChip initial="acceptEdits" />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("button", { name: "Accept edits" })).toBeVisible();
  }
};

export const ChatChipOpen: Story = {
  render: () => <ChatChip initial="plan" />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: "Plan only" }));
    const menu = await body(canvasElement).findByRole("menu");
    await waitFor(() => expect(within(menu).getByRole("menuitem", { name: /Ask before edits/ })).toBeVisible());
    await expect(menu).toHaveTextContent("Claude reads and plans.");
  }
};

export const ChatChipOpenLight: Story = { ...ChatChipOpen, globals: { theme: "light" } };

export const ChatChipCodex: Story = {
  render: () => <ChatChip initial="acceptEdits" agentId="codex" />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: "Accept edits" }));
    const menu = await body(canvasElement).findByRole("menu");
    await expect(menu).toHaveTextContent("Every shell command, including rm, needs your approval.");
  }
};

export const ChatChipUnknownMode: Story = {
  render: () => <ChatChip initial={null} />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("button", { name: "bypassPermissions" })).toBeVisible();
  }
};

export const ChatChipDisabled: Story = {
  render: () => <ChatChip initial="default" disabled />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("button", { name: "Ask before edits" })).toBeDisabled();
  }
};

export const StartChipClosed: Story = {
  render: () => <StartChip initial="acceptEdits" />,
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByTestId("permission-mode-chip")).toHaveTextContent("Accept edits");
  }
};

export const StartChipTooltip: Story = {
  render: () => <StartChip initial="acceptEdits" />,
  play: async ({ canvasElement }) => {
    await userEvent.hover(within(canvasElement).getByTestId("permission-mode-chip"));
    await expect(await body(canvasElement).findByRole("tooltip")).toHaveTextContent("Claude edits files in its lane without asking");
  }
};

export const StartChipOpen: Story = {
  render: () => <StartChip initial="default" />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByTestId("permission-mode-chip"));
    const menu = await body(canvasElement).findByRole("menu");
    await waitFor(() => expect(within(menu).getByRole("menuitemradio", { name: /Ask before edits/ })).toHaveAttribute("aria-checked", "true"));
  }
};

export const StartChipOpenLight: Story = { ...StartChipOpen, globals: { theme: "light" } };
