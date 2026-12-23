import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { agentCatalog, settings } from "../../../test/fixtures";
import { SettingsView } from "../SettingsView";
import { renderScenario, infoHint } from "./settingsStoryData";

const meta = {
  title: "App/Settings/Tools",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings → Tools: Git, GitHub CLI and the editor. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Tools: Story = {
  render: () => renderScenario({ tab: "tools" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "Tools" })).toBeVisible();
    await expect(within(canvas.getByRole("region", { name: "GitHub CLI" })).getByText("octocat")).toBeVisible();
    await expect(await canvas.findByRole("combobox", { name: "Editor" })).toBeVisible();
  }
};

export const ToolsLight: Story = { ...Tools, globals: { theme: "light" } };

export const ToolsWithProblems: Story = {
  render: () =>
    renderScenario({
      tab: "tools",
      tools: {
        git: { ...agentCatalog().tools.git, readiness: "TooOld", version: "2.30.1" },
        gitHub: { found: false, version: null, signedIn: false, account: null }
      }
    }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Git 2.40.0 or newer is required.")).toBeVisible();
    await expect(canvas.getByText("GitHub CLI not found")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Tools" })).toHaveAccessibleDescription(/^2 issues\. /);
  }
};

export const UnsavedChange: Story = {
  render: () => renderScenario({ tab: "tools", settings: settings({ editor: "nvim-qt {path}" }) }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const command = await canvas.findByRole("textbox", { name: "Custom editor command" });
    await userEvent.clear(command);
    await userEvent.type(command, "code {{path}");
    await expect(canvas.getByRole("img", { name: "Unsaved change" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Tools" })).toHaveAccessibleDescription("Unsaved changes");
  }
};

export const GitToolInfo: Story = infoHint("tools", "Git", /^Creates the worktree, commits and branches/);
