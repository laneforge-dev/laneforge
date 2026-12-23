import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { uiStore } from "../../../state/stores";
import { AppTopbar } from "../AppTopbar";

const meta = {
  title: "App/Shell/App topbar",
  component: AppTopbar,
  args: { railCollapsed: false, onToggleRail: () => undefined, platform: "mac", nativeWindow: false },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Window-wide bar above the main sidebar and the page panel, in the sidebar colour. It holds the sidebar toggle, a command icon that opens the command launcher, keyboard shortcuts and the theme toggle. In the macOS app it leaves room for the window buttons; in the Windows app it draws minimize, maximize and close on the right."
      }
    }
  },
  render: (args) => (
    <div className="bg-[var(--app-chrome)]">
      <AppTopbar {...args} />
    </div>
  )
} satisfies Meta<typeof AppTopbar>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "Search or run a command" }));
    await expect(uiStore.get().commandMenuOpen).toBe(true);
    uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
  }
};

export const SidebarCollapsed: Story = { args: { railCollapsed: true } };

export const MacApp: Story = { args: { nativeWindow: true } };
