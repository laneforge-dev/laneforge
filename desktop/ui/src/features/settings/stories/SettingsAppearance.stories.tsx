import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { SettingsView } from "../SettingsView";
import { renderScenario, infoHint } from "./settingsStoryData";

const meta = {
  title: "App/Settings/Appearance",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings → Appearance: theme and accent color with its picker. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Appearance: Story = {
  render: () => renderScenario({ tab: "appearance" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "Appearance" })).toBeVisible();
    const chip = canvas.getByRole("button", { name: /^Accent color:/ });
    await userEvent.click(chip);
    const page = within(canvasElement.ownerDocument.body);
    const field = await page.findByRole("textbox", { name: "Hex value" });
    await userEvent.clear(field);
    await userEvent.type(field, "#12{Enter}");
    await expect(await page.findByRole("alert")).toHaveTextContent("Enter a hex color like #5b8def or #abc.");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(page.queryByRole("dialog", { name: "Pick accent color" })).not.toBeInTheDocument());
    await expect(chip).toHaveFocus();
  }
};

export const AppearanceLight: Story = { ...Appearance, globals: { theme: "light" } };

export const AppearanceModeInfo: Story = infoHint("appearance", "Appearance", /^The color theme of Laneforge\./);

export const AppearanceModeInfoLight: Story = { ...AppearanceModeInfo, globals: { theme: "light" } };

export const AccentPickerOpen: Story = {
  render: () => renderScenario({ tab: "appearance" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: /^Accent color:/ }));
    const picker = await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Pick accent color" });
    await waitFor(() => expect(picker).toBeVisible());
  }
};

export const AccentPickerOpenLight: Story = { ...AccentPickerOpen, globals: { theme: "light" } };
