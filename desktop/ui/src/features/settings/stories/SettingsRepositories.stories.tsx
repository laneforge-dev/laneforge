import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { SettingsView } from "../SettingsView";
import { renderScenario } from "./settingsStoryData";

const meta = {
  title: "App/Settings/Repositories",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings → Repositories: the added repositories with their paths and remove buttons. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Repositories: Story = {
  render: () => renderScenario({ tab: "workspace" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Repositories" }));
    await expect(canvas.getByTitle("/Users/dev/code/laneforge")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Remove laneforge" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Add repository…" })).toBeVisible();
  }
};

export const RepositoriesLight: Story = { ...Repositories, globals: { theme: "light" } };

export const RepositoriesEmpty: Story = {
  render: () => renderScenario({ repositories: [] }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Repositories" }));
    await expect(await canvas.findByText("No repositories yet")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Add repository…" })).toBeVisible();
  }
};
