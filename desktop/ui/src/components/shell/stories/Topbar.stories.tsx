import type { Meta, StoryObj } from "@storybook/react-vite";
import { Download, GitBranchPlus } from "lucide-react";
import { HeaderAction } from "../../HeaderAction";
import { Topbar } from "../Topbar";

const meta = {
  title: "App/Shell/Topbar",
  component: Topbar,
  args: { title: "Costs", subtitle: "Spend by repository, lane and agent" },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Sticky page header with a title, an optional subtitle, page actions as children and the theme toggle. Header icon buttons are ghost; at most one primary action per view is outlined via `HeaderAction primary`. The empty area is the window drag region. Title, actions and the theme toggle always stay in one row; below 720px the subtitle hides."
      }
    }
  }
} satisfies Meta<typeof Topbar>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const WithActions: Story = {
  render: (args) => (
    <Topbar {...args}>
      <HeaderAction label="Export" icon={<Download aria-hidden="true" />} onClick={() => {}} />
      <HeaderAction primary label="New lane" icon={<GitBranchPlus aria-hidden="true" />} keys={["N"]} onClick={() => {}} />
    </Topbar>
  )
};

