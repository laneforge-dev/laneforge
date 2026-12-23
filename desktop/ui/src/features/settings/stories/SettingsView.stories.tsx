import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { paneHiddenStore } from "../../../state/sidebar";
import { SettingsView } from "../SettingsView";
import { renderScenario } from "./settingsStoryData";

const meta = {
  title: "App/Settings/Page",
  component: SettingsView,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Settings page frame: the page list on the left, settings search, and the collapsed and narrow sidebar. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof SettingsView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Search: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(await canvas.findByRole("textbox", { name: "Search settings" }), "hex");
    await waitFor(() => expect(canvas.getByRole("heading", { level: 2, name: "Preferences · Appearance" })).toBeVisible());
    await waitFor(() => expect(canvas.getByRole("heading", { level: 3, name: "Accent color" })).toBeVisible());
    await expect(canvas.queryByRole("heading", { level: 2, name: "General" })).not.toBeInTheDocument();
  }
};

export const SearchLight: Story = { ...Search, globals: { theme: "light" } };

export const SearchEmpty: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(await canvas.findByRole("textbox", { name: "Search settings" }), "kubernetes");
    await waitFor(() => expect(canvas.getByText("No settings match “kubernetes”.")).toBeVisible());
  }
};

export const SwitchingPages: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Appearance" }));
    await expect(await canvas.findByRole("heading", { level: 2, name: "Appearance" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Appearance" })).toHaveAttribute("aria-current", "page");
    await expect(canvas.getByRole("button", { name: "General" })).not.toHaveAttribute("aria-current");
  }
};

export const Collapsed: Story = {
  beforeEach: () => paneHiddenStore.set(true),
  render: () => renderScenario({ tab: "workspace" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = within(await canvas.findByRole("group", { name: "Settings sections, collapsed" }));
    await expect(canvas.queryByRole("navigation", { name: "Settings sections" })).not.toBeInTheDocument();
    await expect(strip.getByRole("button", { name: "General" })).toHaveAttribute("aria-current", "page");

    await userEvent.click(strip.getByRole("button", { name: "Appearance" }));
    await expect(await canvas.findByRole("heading", { level: 2, name: "Appearance" })).toBeVisible();
    await expect(strip.getByRole("button", { name: "Appearance" })).toHaveAttribute("aria-current", "page");
    await expect(canvas.queryByRole("navigation", { name: "Settings sections" })).not.toBeInTheDocument();
  }
};

export const CollapsedLight: Story = { ...Collapsed, globals: { theme: "light" } };

export const CollapsedSearch: Story = {
  beforeEach: () => paneHiddenStore.set(true),
  render: () => renderScenario({ tab: "workspace" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = within(await canvas.findByRole("group", { name: "Settings sections, collapsed" }));
    await userEvent.click(strip.getByRole("button", { name: "Search settings" }));
    const body = within(canvasElement.ownerDocument.body);
    const flyout = await body.findByRole("dialog", { name: "Search settings" });
    await waitFor(() => expect(within(flyout).getByRole("textbox", { name: "Search settings" })).toHaveFocus());
    await expect(canvas.queryByRole("navigation", { name: "Settings sections" })).not.toBeInTheDocument();
  }
};

export const NarrowOverlay: Story = {
  parameters: { narrowWindow: true },
  render: () => renderScenario({ tab: "workspace" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("group", { name: "Settings sections, collapsed" })).toBeVisible();
    await userEvent.click(canvas.getByRole("button", { name: "Expand page sidebar" }));
    const nav = canvas.getByRole("navigation", { name: "Settings sections" });
    await waitFor(() => expect(nav).toBeVisible());
    await userEvent.keyboard("{Escape}");
    await expect(canvas.queryByRole("navigation", { name: "Settings sections" })).not.toBeInTheDocument();
  }
};

export const NarrowOverlayLight: Story = { ...NarrowOverlay, globals: { theme: "light" } };
