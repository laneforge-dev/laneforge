import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import type { Route } from "../../../router/route";
import { AppRail } from "../AppRail";

function Frame({ route, narrow = false }: { route: Route; narrow?: boolean }) {
  return (
    <div className="flex h-[520px] bg-bg" style={narrow ? { width: 72 } : { width: 260 }}>
      <AppRail route={route} />
    </div>
  );
}

const meta = {
  title: "App/Shell/Rail",
  component: AppRail,
  args: { route: { name: "home" } },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Main navigation rail. Items are buttons with `aria-current=\"page\"` on the active one and a thin marker bar. Arrow keys, Home and End move between items. Hints show the label and shortcut on hover or focus."
      }
    }
  },
  render: (args) => <Frame route={args.route} />
} satisfies Meta<typeof AppRail>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("button", { name: /Home/ })).toHaveAttribute("aria-current", "page");
    canvas.getByRole("button", { name: /Home/ }).focus();
    await userEvent.keyboard("{ArrowDown}");
    await expect(canvas.getByRole("button", { name: /Tasks/ })).toHaveFocus();
  }
};

export const SettingsActive: Story = {
  args: { route: { name: "settings" } },
  render: (args) => <Frame route={args.route} />
};

export const RepositoriesContainsActive: Story = {
  args: { route: { name: "repositories", repositoryId: "repo-1" } },
  render: (args) => <Frame route={args.route} />
};
