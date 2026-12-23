import type { Meta, StoryObj } from "@storybook/react-vite";
import { GitCommitHorizontal, GitMerge, Pencil, Trash2 } from "lucide-react";
import { expect, fn, userEvent, within } from "storybook/test";
import { IconAction } from "../IconAction";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/IconAction",
  component: IconAction,
  args: { label: "Rename lane", children: <Pencil aria-hidden="true" />, onClick: fn() },
  parameters: {
    docs: {
      description: {
        component:
          "Icon-only button with a hint. `keys` adds the shortcut to the hint and `aria-keyshortcuts`. When disabled with a `reason`, the hint says why and a focusable wrapper keeps it reachable by keyboard."
      }
    }
  }
} satisfies Meta<typeof IconAction>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ args, canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "Rename lane" }));
    await expect(args.onClick).toHaveBeenCalledOnce();
  }
};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="ghost">
        <IconAction label="Rename lane">
          <Pencil aria-hidden="true" />
        </IconAction>
        <IconAction label="Delete lane">
          <Trash2 aria-hidden="true" />
        </IconAction>
      </Specimen>
      <Specimen label="outlined with shortcut">
        <IconAction label="Commit" keys={["⇧", "⌘", "C"]} outlined size="icon-sm">
          <GitCommitHorizontal aria-hidden="true" />
        </IconAction>
        <IconAction label="Merge locally" keys={["⇧", "⌘", "M"]} outlined size="icon-sm">
          <GitMerge aria-hidden="true" />
        </IconAction>
      </Specimen>
      <Specimen label="disabled with reason">
        <IconAction label="Merge locally" reason="the lane has no commits" disabled outlined size="icon-sm">
          <GitMerge aria-hidden="true" />
        </IconAction>
      </Specimen>
      <Specimen label="loading">
        <IconAction label="Commit" loading outlined size="icon-sm">
          <GitCommitHorizontal aria-hidden="true" />
        </IconAction>
      </Specimen>
    </Matrix>
  )
};

export const ShortcutHint: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <div className="pt-16">
      <IconAction label="Commit" keys={["⇧", "⌘", "C"]} outlined size="icon-sm">
        <GitCommitHorizontal aria-hidden="true" />
      </IconAction>
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const button = canvas.getByRole("button", { name: "Commit" });
    await expect(button).toHaveAttribute("aria-keyshortcuts", "Shift+Meta+C");
    await userEvent.hover(button);
    await expect(await within(canvasElement.ownerDocument.body).findByRole("tooltip")).toHaveTextContent("Commit");
  }
};

export const DisabledReason: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <div className="pt-16">
      <IconAction label="Merge locally" reason="the lane has no commits" disabled outlined size="icon-sm">
        <GitMerge aria-hidden="true" />
      </IconAction>
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.tab();
    const wrapper = canvas.getByLabelText("Merge locally: the lane has no commits");
    await expect(wrapper).toHaveFocus();
    await expect(canvas.getByRole("button", { name: "Merge locally" })).toBeDisabled();
    await expect(await within(canvasElement.ownerDocument.body).findByRole("tooltip")).toHaveTextContent("the lane has no commits");
  }
};

export const DisabledReasonLight: Story = { ...DisabledReason, globals: { theme: "light" } };

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="flex gap-1">
        <IconAction label="Rename lane">
          <Pencil aria-hidden="true" />
        </IconAction>
        <IconAction label="Commit" outlined size="icon-sm">
          <GitCommitHorizontal aria-hidden="true" />
        </IconAction>
        <IconAction label="Merge locally" reason="the lane has no commits" disabled outlined size="icon-sm">
          <GitMerge aria-hidden="true" />
        </IconAction>
      </div>
    </ThemePair>
  )
};
