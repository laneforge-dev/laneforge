import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { SettingsView } from "../SettingsView";
import { renderScenario } from "./settingsStoryData";

const meta = {
  title: "App/Settings/General",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings → General. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const General: Story = {
  render: () => renderScenario({ tab: "workspace" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "General" })).toBeVisible();
    await expect(canvas.getByRole("switch", { name: "Discover sessions automatically" })).toBeChecked();
    await expect(canvas.getByRole("button", { name: "General" })).toHaveAttribute("aria-current", "page");
  }
};

export const GeneralLight: Story = { ...General, globals: { theme: "light" } };

export const WorkspaceLocalNote: Story = {
  render: () => renderScenario({ tab: "workspace" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText(/^Repository state is local\. Laneforge never uploads your code\./)).toBeVisible();
    await expect(canvas.queryByRole("button", { name: "About Repository state is local" })).not.toBeInTheDocument();
  }
};
