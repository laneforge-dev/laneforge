import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { Button } from "../button";
import { Popover, PopoverContent, PopoverDescription, PopoverHeader, PopoverTitle, PopoverTrigger } from "../popover";
import { Input } from "../input";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function BranchPopover({ side = "bottom" }: { side?: "top" | "right" | "bottom" | "left" }) {
  return (
    <Popover>
      <PopoverTrigger asChild>
        <Button variant="outline">Rename lane</Button>
      </PopoverTrigger>
      <PopoverContent side={side} aria-label="Rename lane">
        <PopoverHeader>
          <PopoverTitle>Rename lane</PopoverTitle>
          <PopoverDescription>The branch name stays the same.</PopoverDescription>
        </PopoverHeader>
        <Input aria-label="Lane name" defaultValue="fix-login-redirect" />
      </PopoverContent>
    </Popover>
  );
}

const meta = {
  title: "Building blocks/Primitives/Popover",
  component: Popover,
  parameters: {
    docs: {
      description: {
        component:
          "Floating panel anchored to a trigger for small forms or detail that does not need to block the page. It opens with the same reveal as Select and DropdownMenu, returns focus to the trigger on close and closes on Escape or outside click. Use Dialog when the user must decide before continuing."
      }
    }
  },
  render: () => <BranchPopover />
} satisfies Meta<typeof Popover>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Open: Story = {
  render: () => (
    <div className="h-52">
      <Popover defaultOpen>
        <PopoverTrigger asChild>
          <Button variant="outline">Rename lane</Button>
        </PopoverTrigger>
        <PopoverContent aria-label="Rename lane">
          <PopoverHeader>
            <PopoverTitle>Rename lane</PopoverTitle>
            <PopoverDescription>The branch name stays the same.</PopoverDescription>
          </PopoverHeader>
          <Input aria-label="Lane name" defaultValue="fix-login-redirect" />
        </PopoverContent>
      </Popover>
    </div>
  )
};

export const Sides: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="bottom (default)">
        <BranchPopover />
      </Specimen>
      <Specimen label="top">
        <BranchPopover side="top" />
      </Specimen>
    </Matrix>
  )
};

export const FocusReturn: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const trigger = canvas.getByRole("button", { name: "Rename lane" });
    await userEvent.click(trigger);
    const body = within(document.body);
    await waitFor(() => expect(body.getByRole("dialog")).toBeInTheDocument());
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(body.queryByRole("dialog")).not.toBeInTheDocument());
    await expect(trigger).toHaveFocus();
  }
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="h-52">
        <Popover defaultOpen>
          <PopoverTrigger asChild>
            <Button variant="outline">Rename lane</Button>
          </PopoverTrigger>
          <PopoverContent aria-label="Rename lane">
            <PopoverTitle>Rename lane</PopoverTitle>
          </PopoverContent>
        </Popover>
      </div>
    </ThemePair>
  )
};
