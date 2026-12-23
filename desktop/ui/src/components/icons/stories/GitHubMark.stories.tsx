import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { FolderPlus, GitBranchPlus, Import } from "lucide-react";
import { GitHubMark } from "../GitHubMark";
import { HeaderAction } from "../../HeaderAction";

const meta = {
  title: "Building blocks/Components/Icons/GitHubMark",
  component: GitHubMark,
  parameters: {
    docs: {
      description: {
        component:
          "GitHub logo from Primer Octicons (`mark-github`, MIT). Use it only for GitHub-specific actions such as importing or opening GitHub issues; generic imports keep the lucide `Import` icon. It renders at 15px so its filled shape weighs like the 16px stroke icons next to it."
      }
    }
  }
} satisfies Meta<typeof GitHubMark>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = { args: { "aria-hidden": true } };

export const NextToHeaderActions: Story = {
  render: () => (
    <div className="flex items-center gap-2">
      <HeaderAction label="Import sessions" icon={<Import aria-hidden="true" />} />
      <HeaderAction label="Import from GitHub" icon={<GitHubMark aria-hidden="true" />} keys={["I"]} />
      <HeaderAction label="Add repository" icon={<FolderPlus aria-hidden="true" />} />
      <HeaderAction primary label="New lane" icon={<GitBranchPlus aria-hidden="true" />} />
    </div>
  ),
  play: async ({ canvasElement }) => {
    const mark = within(canvasElement).getByRole("button", { name: "Import from GitHub" }).querySelector("svg");
    await expect(mark?.getBoundingClientRect().width).toBe(15);
  }
};
