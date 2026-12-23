import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import { SettingsView } from "../SettingsView";
import { problemAgents, renderScenario, infoHint } from "./settingsStoryData";

const meta = {
  title: "App/Settings/Agents",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings → Agents: readiness, plugin state and executable of each agent. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const AgentsReady: Story = {
  render: () => renderScenario({ tab: "agents" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "Agents" })).toBeVisible();
    await expect(within(canvas.getByRole("region", { name: "Claude" })).getByText("Ready")).toBeVisible();
    await expect(within(canvas.getByRole("region", { name: "Codex" })).getByText("Ready")).toBeVisible();
    await expect(canvas.getByText("Checked 2 minutes ago")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Agents" })).not.toHaveAccessibleDescription();
  }
};

export const AgentsReadyLight: Story = { ...AgentsReady, globals: { theme: "light" } };

export const AgentsWithProblems: Story = {
  render: () => renderScenario({ tab: "agents", agents: problemAgents }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const codex = within(await canvas.findByRole("region", { name: "Codex" }));
    await expect(codex.getByText("Needs attention")).toBeVisible();
    await expect(codex.getByRole("button", { name: "Reinstall plugin" })).toBeVisible();
    await expect(codex.getByText("Signed in with an API key")).toBeVisible();
    const gemini = within(canvas.getByRole("region", { name: "Gemini CLI" }));
    await expect(gemini.getByRole("button", { name: "Check again" })).toBeVisible();
    await expect(within(canvas.getByRole("region", { name: "Aider" })).getByRole("button", { name: "Trust plugin" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Agents" })).toHaveAccessibleDescription(/^5 issues\. /);
  }
};

export const AgentsWithProblemsLight: Story = { ...AgentsWithProblems, globals: { theme: "light" } };

export const AgentsLoading: Story = {
  render: () => renderScenario({ tab: "agents", catalog: "loading" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findAllByText("Checking the installed agents.")).toHaveLength(1);
  }
};

export const AgentsError: Story = {
  render: () => renderScenario({ tab: "agents", catalog: "error" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("alert")).toHaveTextContent("Agent status could not be loaded");
    await expect(canvas.getByRole("button", { name: "Try again" })).toBeVisible();
  }
};

export const ChangeExecutable: Story = {
  render: () => renderScenario({ tab: "agents" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const claude = within(await canvas.findByRole("region", { name: "Claude" }));
    await userEvent.click(claude.getByRole("button", { name: "Change executable" }));
    const dialog = within(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Claude executable" }));
    await expect(dialog.getByRole("radio", { name: "Custom path" })).toBeChecked();
    await expect(dialog.getByLabelText("Claude path")).toHaveValue("/Users/dev/.local/bin/claude");
  }
};

export const ChangeExecutableLight: Story = { ...ChangeExecutable, globals: { theme: "light" } };

export const ChangeExecutableError: Story = {
  render: () =>
    renderScenario({
      tab: "agents",
      rejectSettings: new ApiError(400, "Validation failed", "", "Validation.Failed", {}, [
        { field: "agents[0].executablePath", code: "Settings.PathInvalid", text: "Codex path must be an absolute path to an existing file.", values: {} }
      ])
    }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const codex = within(await canvas.findByRole("region", { name: "Codex" }));
    await userEvent.click(codex.getByRole("button", { name: "Change executable" }));
    const dialog = within(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Codex executable" }));
    await userEvent.type(dialog.getByLabelText("Codex path"), "codex");
    await userEvent.click(dialog.getByRole("button", { name: "Use this executable" }));
    await expect(await dialog.findByRole("alert")).toHaveTextContent("Codex path must be an absolute path to an existing file.");
  }
};

export const AgentExecutableInfo: Story = infoHint("agents", "Claude Executable", /^The program Laneforge starts for new Claude lanes\./);

export const AgentExecutableInfoLight: Story = { ...AgentExecutableInfo, globals: { theme: "light" } };
