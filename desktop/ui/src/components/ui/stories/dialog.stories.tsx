import type { Meta, StoryObj } from "@storybook/react-vite";
import type { ComponentProps } from "react";
import { expect, screen, userEvent, waitFor, within } from "storybook/test";
import { Badge } from "../badge";
import { Button } from "../button";
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger
} from "../dialog";
import { Input } from "../input";
import { Label } from "../label";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function Example({
  showCloseButton = true,
  ...props
}: ComponentProps<typeof Dialog> & { showCloseButton?: boolean }) {
  return (
    <Dialog {...props}>
      <DialogTrigger asChild>
        <Button variant="outline">New lane</Button>
      </DialogTrigger>
      <DialogContent showCloseButton={showCloseButton}>
        <DialogHeader>
          <DialogTitle>New lane</DialogTitle>
          <DialogDescription>Start an agent on its own worktree and branch.</DialogDescription>
        </DialogHeader>
        <div className="grid gap-3">
          <div className="grid gap-1.5">
            <Label htmlFor="lane-name">Lane name</Label>
            <Input id="lane-name" placeholder="fix-login-redirect" />
          </div>
          <div className="grid gap-1.5">
            <Label htmlFor="lane-branch">Base branch</Label>
            <Input id="lane-branch" defaultValue="main" />
          </div>
        </div>
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline">Cancel</Button>
          </DialogClose>
          <Button variant="default">Create lane</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function ConfirmExample(props: ComponentProps<typeof Dialog>) {
  return (
    <Dialog {...props}>
      <DialogTrigger asChild>
        <Button variant="outline">Delete lane</Button>
      </DialogTrigger>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Delete lane</DialogTitle>
          <DialogDescription>This removes the worktree and its branch. This cannot be undone.</DialogDescription>
        </DialogHeader>
        <div className="grid gap-1.5">
          <Label htmlFor="confirm-lane">Type the lane name to confirm</Label>
          <Input id="confirm-lane" placeholder="fix-login-redirect" />
        </div>
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline">Cancel</Button>
          </DialogClose>
          <Button variant="destructive">Delete</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

const meta = {
  title: "Building blocks/Primitives/Dialog",
  component: Dialog,
  args: { defaultOpen: true },
  argTypes: {
    defaultOpen: { control: "boolean" },
    modal: { control: "boolean" }
  },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Modal window for focused tasks and confirmations. Focus moves into the dialog on open, is trapped while open and returns to the trigger on close. Always provide a `DialogTitle`."
      }
    }
  },
  render: (args) => <Example {...args} />
} satisfies Meta<typeof Dialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  render: () => <ConfirmExample defaultOpen />
};

export const WithoutCloseButton: Story = {
  render: () => <Example defaultOpen showCloseButton={false} />
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="closed trigger">
        <Example defaultOpen={false} />
      </Specimen>
      <Specimen label="disabled trigger">
        <Dialog>
          <DialogTrigger asChild>
            <Button variant="outline" disabled>
              New lane
            </Button>
          </DialogTrigger>
        </Dialog>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  render: () => (
    <Dialog defaultOpen>
      <DialogContent>
        <DialogHeader>
          <div className="flex items-center gap-2">
            <DialogTitle>Open pull request</DialogTitle>
            <Badge variant="good">Ready</Badge>
          </div>
          <DialogDescription>Push feature/login-redirect and create a pull request against main.</DialogDescription>
        </DialogHeader>
        <Separator className="mx-0" />
        <div className="grid gap-3">
          <div className="grid gap-1.5">
            <Label htmlFor="pr-title">Title</Label>
            <Input id="pr-title" defaultValue="Fix the login redirect loop" />
          </div>
          <div className="grid gap-1.5">
            <Label htmlFor="pr-base">Base branch</Label>
            <Input id="pr-base" defaultValue="main" />
          </div>
        </div>
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline">Cancel</Button>
          </DialogClose>
          <Button>Open pull request</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
};

export const Keyboard: Story = {
  args: { defaultOpen: false },
  parameters: { layout: "padded" },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const trigger = canvas.getByRole("button", { name: "New lane" });
    await userEvent.tab();
    await expect(trigger).toHaveFocus();
    await userEvent.keyboard("{Enter}");
    const dialog = await screen.findByRole("dialog", { name: "New lane" });
    await expect(dialog).toBeVisible();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    await expect(trigger).toHaveFocus();
  }
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  args: { defaultOpen: false },
  render: () => (
    <ThemePair>
      <Example defaultOpen={false} />
    </ThemePair>
  )
};
