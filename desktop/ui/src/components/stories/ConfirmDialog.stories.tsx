import type { Meta, StoryObj } from "@storybook/react-vite";
import { type ComponentProps, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { Button } from "@/components/ui/button";
import { Card, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { ConfirmDialog } from "../ConfirmDialog";

function Controlled(props: Partial<ComponentProps<typeof ConfirmDialog>>) {
  const [open, setOpen] = useState(true);
  return (
    <div className="min-h-[480px] p-6">
      <Button onClick={() => setOpen(true)}>Open dialog</Button>
      <ConfirmDialog
        title="Delete lane?"
        body="The worktree and its uncommitted changes will be removed."
        confirmLabel="Delete lane"
        {...props}
        open={open}
        onConfirm={() => setOpen(false)}
        onCancel={() => setOpen(false)}
      />
    </div>
  );
}

const meta = {
  title: "Building blocks/Components/ConfirmDialog",
  component: ConfirmDialog,
  args: {
    open: true,
    title: "Delete lane?",
    body: "The worktree and its uncommitted changes will be removed.",
    confirmLabel: "Delete lane",
    cancelLabel: "Cancel",
    badge: "Destructive",
    tone: "danger",
    onConfirm: () => {},
    onCancel: () => {}
  },
  argTypes: {
    tone: { control: "inline-radio", options: ["primary", "danger"] }
  },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Modal alert dialog for confirming consequential actions. Focus starts on the cancel button; use `tone=\"danger\"` for irreversible actions and `detail` to show what will be affected."
      }
    }
  }
} satisfies Meta<typeof ConfirmDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  render: (args) => <Controlled {...args} />
};

export const Danger: Story = {
  render: () => <Controlled tone="danger" badge="Destructive" />
};

export const Primary: Story = {
  render: () => (
    <Controlled
      tone="primary"
      title="Start agent?"
      body="A new Claude session starts in this lane."
      confirmLabel="Start agent"
    />
  )
};

export const WithDetail: Story = {
  render: () => <Controlled tone="danger" detail={<p className="text-xs">3 files changed, 1 untracked file</p>} />
};

function LaneCardWithConfirm() {
  const [open, setOpen] = useState(false);
  return (
    <div className="min-h-[480px] p-6">
      <Card className="w-[360px]">
        <CardHeader>
          <CardTitle>fix-login-redirect</CardTitle>
          <CardDescription>Claude on worktree feature/login-redirect</CardDescription>
        </CardHeader>
        <CardFooter className="justify-end">
          <Button variant="destructive" size="sm" onClick={() => setOpen(true)}>
            Delete lane
          </Button>
        </CardFooter>
      </Card>
      <ConfirmDialog
        open={open}
        title="Delete lane?"
        body="The worktree and its uncommitted changes will be removed."
        confirmLabel="Delete lane"
        badge="Destructive"
        tone="danger"
        detail={<p className="text-xs">3 files changed, 1 untracked file</p>}
        onConfirm={() => setOpen(false)}
        onCancel={() => setOpen(false)}
      />
    </div>
  );
}

export const Composition: Story = {
  render: () => <LaneCardWithConfirm />,
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: "Delete lane" }));
    await expect(await within(document.body).findByRole("alertdialog")).toBeInTheDocument();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(within(document.body).queryByRole("alertdialog")).toBeNull());
  }
};

export const Themes: Story = {
  globals: { theme: "light" },
  render: () => <Controlled tone="danger" badge="Destructive" />
};

export const KeyboardBehaviour: Story = {
  render: () => <Controlled tone="danger" />,
  play: async () => {
    const body = within(document.body);
    const cancel = await body.findByRole("button", { name: "Cancel" });
    await expect(cancel).toHaveFocus();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(body.queryByRole("alertdialog")).toBeNull());
  }
};
