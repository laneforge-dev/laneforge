import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { SettingsView } from "../SettingsView";
import { renderScenario } from "./settingsStoryData";

const meta = {
  title: "App/Settings/Agent defaults",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings → Agent defaults: the permission mode new lanes start with. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const AgentDefaults: Story = {
  render: () => renderScenario({ tab: "agent-defaults" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "Agent defaults" })).toBeVisible();
    await expect(canvas.getByRole("combobox", { name: "Permission mode" })).toHaveTextContent("Accept edits");
  }
};

export const AgentDefaultsLight: Story = { ...AgentDefaults, globals: { theme: "light" } };

export const PermissionModeInfo: Story = {
  render: () => renderScenario({ tab: "agent-defaults" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.hover(await canvas.findByRole("button", { name: "About Permission mode" }));
    const body = within(canvasElement.ownerDocument.body);
    await expect(await body.findByRole("tooltip")).toHaveTextContent(/^How much an agent may do on its own\./);
  }
};

export const PermissionModeInfoLight: Story = { ...PermissionModeInfo, globals: { theme: "light" } };
