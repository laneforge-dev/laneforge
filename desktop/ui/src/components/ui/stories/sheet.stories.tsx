import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { Button } from "../button";
import { Sheet, SheetClose, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle, SheetTrigger } from "../sheet";

type Side = "top" | "right" | "bottom" | "left";

function FiltersSheet({ side }: { side: Side }) {
  return (
    <Sheet side={side}>
      <SheetTrigger asChild>
        <Button variant="outline">Open filters</Button>
      </SheetTrigger>
      <SheetContent>
        <SheetHeader>
          <SheetTitle>Filters</SheetTitle>
          <SheetDescription>Narrow the lanes shown in the cockpit.</SheetDescription>
        </SheetHeader>
        <p className="text-[13px] text-muted-foreground">Agent, status and repository filters go here.</p>
        <SheetFooter>
          <SheetClose asChild>
            <Button variant="ghost">Cancel</Button>
          </SheetClose>
          <SheetClose asChild>
            <Button>Apply</Button>
          </SheetClose>
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
}

const meta = {
  title: "Building blocks/Primitives/Sheet",
  component: Sheet,
  args: { side: "right" },
  argTypes: { side: { control: "inline-radio", options: ["right", "left", "top", "bottom"] } },
  parameters: {
    docs: {
      description: {
        component:
          "Panel that slides in from an edge, built on Vaul. Use it for secondary tasks that need more room than a Popover but should keep the page visible behind a scrim, for example filters or detail on narrow windows. Drag to dismiss, Escape and the close button also close it."
      }
    }
  },
  render: (args) => <FiltersSheet side={args.side ?? "right"} />
} satisfies Meta<typeof Sheet>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Left: Story = { args: { side: "left" } };

export const Bottom: Story = { args: { side: "bottom" } };

export const KeyboardAndFocusReturn: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const trigger = canvas.getByRole("button", { name: "Open filters" });
    await userEvent.click(trigger);
    const body = within(document.body);
    await waitFor(() => expect(body.getByRole("dialog", { name: "Filters" })).toBeInTheDocument());
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(body.queryByRole("dialog")).not.toBeInTheDocument());
    await waitFor(() => expect(trigger).toHaveFocus());
  }
};
