import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, fireEvent, userEvent, waitFor, within } from "storybook/test";
import { Hint } from "../Hint";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Plus, Settings, Trash2 } from "lucide-react";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/Hint",
  component: Hint,
  args: {
    label: "Create a new lane",
    side: "top",
    children: <Button variant="outline">Hover or focus me</Button>
  },
  argTypes: {
    side: { control: "select", options: ["top", "right", "bottom", "left"] },
    label: { control: "text" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Tooltip shortcut for a single trigger element; it shares the app-wide `TooltipProvider` delay. The child must accept a ref and focus; the label appears on hover and keyboard focus."
      }
    }
  }
} satisfies Meta<typeof Hint>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Sides: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="hover each">
        {(["top", "right", "bottom", "left"] as const).map((side) => (
          <Hint key={side} label={`Side ${side}`} side={side}>
            <Button variant="outline">{side}</Button>
          </Hint>
        ))}
      </Specimen>
    </Matrix>
  )
};

export const OpenOnFocus: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <div className="pt-16 pb-4">
      <Hint label="Create a new lane">
        <Button variant="outline">Focus me</Button>
      </Hint>
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.tab();
    await expect(canvas.getByRole("button", { name: "Focus me" })).toHaveFocus();
  }
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[320px]">
      <CardContent className="flex items-center justify-between">
        <span className="text-[13px] font-medium">Lane toolbar</span>
        <div className="flex gap-1">
          <Hint label="New lane">
            <Button variant="ghost" size="icon" aria-label="New lane">
              <Plus />
            </Button>
          </Hint>
          <Hint label="Lane settings">
            <Button variant="ghost" size="icon" aria-label="Lane settings">
              <Settings />
            </Button>
          </Hint>
          <Hint label="Delete lane">
            <Button variant="ghost" size="icon" aria-label="Delete lane">
              <Trash2 />
            </Button>
          </Hint>
        </div>
      </CardContent>
    </Card>
  )
};

export const MovingBetweenNeighbours: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <div className="flex gap-0.5 pt-16">
      <Hint label="Commit the lane changes" keys={["⇧", "⌘", "C"]}>
        <Button variant="outline" size="icon-sm" aria-label="Commit">
          <Plus />
        </Button>
      </Hint>
      <Hint label="Merge locally" keys={["⇧", "⌘", "M"]}>
        <Button variant="outline" size="icon-sm" aria-label="Merge locally">
          <Settings />
        </Button>
      </Hint>
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    const commit = canvas.getByRole("button", { name: "Commit" });
    const merge = canvas.getByRole("button", { name: "Merge locally" });
    const from = commit.getBoundingClientRect();
    const to = merge.getBoundingClientRect();
    const y = from.top + from.height / 2;
    fireEvent.pointerMove(commit, { pointerType: "mouse", clientX: from.left + from.width / 2, clientY: y });
    await waitFor(() => expect(page.getByRole("tooltip")).toHaveTextContent("Commit the lane changes"));
    fireEvent.pointerLeave(commit, { pointerType: "mouse", clientX: from.right, clientY: y });
    fireEvent.pointerMove(merge, { pointerType: "mouse", clientX: to.left + to.width / 2, clientY: y });
    await waitFor(() => expect(page.getByRole("tooltip")).toHaveTextContent("Merge locally"));
  }
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <Hint label="Create a new lane">
        <Button variant="outline">Trigger</Button>
      </Hint>
    </ThemePair>
  )
};
