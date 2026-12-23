import type { Meta, StoryObj } from "@storybook/react-vite";
import { Copy, EllipsisVertical, GitPullRequest, Pencil, Trash2 } from "lucide-react";
import { useState } from "react";
import type { ComponentProps } from "react";
import { expect, screen, userEvent, waitFor, within } from "storybook/test";
import { Badge } from "../badge";
import { Button } from "../button";
import { Card, CardAction, CardDescription, CardHeader, CardTitle } from "../card";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuShortcut,
  DropdownMenuTrigger
} from "../dropdown-menu";
import { Kbd } from "../kbd";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function Example({ modal = false, ...props }: ComponentProps<typeof DropdownMenu>) {
  return (
    <DropdownMenu modal={modal} {...props}>
      <DropdownMenuTrigger asChild>
        <Button variant="outline">Lane actions</Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-56">
        <DropdownMenuLabel>fix-login-redirect</DropdownMenuLabel>
        <DropdownMenuGroup>
          <DropdownMenuItem>
            <Pencil />
            Rename
            <DropdownMenuShortcut>
              <Kbd>⌘R</Kbd>
            </DropdownMenuShortcut>
          </DropdownMenuItem>
          <DropdownMenuItem>
            <Copy />
            Duplicate
            <DropdownMenuShortcut>
              <Kbd>⌘D</Kbd>
            </DropdownMenuShortcut>
          </DropdownMenuItem>
          <DropdownMenuItem disabled>
            <GitPullRequest />
            Open pull request
          </DropdownMenuItem>
        </DropdownMenuGroup>
        <DropdownMenuSeparator />
        <DropdownMenuItem variant="destructive">
          <Trash2 />
          Delete
          <DropdownMenuShortcut>
            <Kbd>⌘⌫</Kbd>
          </DropdownMenuShortcut>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

function SelectionExample() {
  const [showArchived, setShowArchived] = useState(true);
  const [sort, setSort] = useState("name");
  return (
    <DropdownMenu defaultOpen modal={false}>
      <DropdownMenuTrigger asChild>
        <Button variant="outline">View</Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-56">
        <DropdownMenuCheckboxItem checked={showArchived} onCheckedChange={setShowArchived}>
          Show archived lanes
        </DropdownMenuCheckboxItem>
        <DropdownMenuSeparator />
        <DropdownMenuRadioGroup value={sort} onValueChange={setSort}>
          <DropdownMenuRadioItem value="name">Sort by name</DropdownMenuRadioItem>
          <DropdownMenuRadioItem value="date">Sort by date</DropdownMenuRadioItem>
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

const meta = {
  title: "Building blocks/Primitives/DropdownMenu",
  component: DropdownMenu,
  args: { defaultOpen: true },
  argTypes: {
    defaultOpen: { control: "boolean" },
    modal: { control: "boolean" }
  },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Menu of actions anchored to a trigger. Navigate with the arrow keys, activate with Enter or Space and close with Escape, which returns focus to the trigger."
      }
    }
  },
  render: (args) => (
    <div className="h-[300px]">
      <Example {...args} />
    </div>
  )
} satisfies Meta<typeof DropdownMenu>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  render: () => (
    <div className="h-[200px]">
      <SelectionExample />
    </div>
  )
};

export const States: Story = {
  render: () => (
    <Matrix>
      <Specimen label="disabled trigger">
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="outline" disabled>
              Lane actions
            </Button>
          </DropdownMenuTrigger>
        </DropdownMenu>
      </Specimen>
      <Specimen label="open with disabled and destructive items">
        <div className="h-[240px] w-full">
          <Example defaultOpen />
        </div>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  render: () => (
    <div className="h-[300px]">
      <Card className="w-[380px]">
        <CardHeader>
          <CardTitle>fix-login-redirect</CardTitle>
          <CardDescription>Claude on feature/login-redirect</CardDescription>
          <CardAction className="flex items-center gap-2">
            <Badge variant="good">Running</Badge>
            <DropdownMenu defaultOpen modal={false}>
              <DropdownMenuTrigger asChild>
                <Button variant="ghost" size="icon-xs" aria-label="Lane actions">
                  <EllipsisVertical />
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="w-56">
                <DropdownMenuItem>
                  <Pencil />
                  Rename
                  <DropdownMenuShortcut>
                    <Kbd>⌘R</Kbd>
                  </DropdownMenuShortcut>
                </DropdownMenuItem>
                <DropdownMenuItem>
                  <GitPullRequest />
                  Open pull request
                  <DropdownMenuShortcut>
                    <Kbd>⌘P</Kbd>
                  </DropdownMenuShortcut>
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem variant="destructive">
                  <Trash2 />
                  Delete lane
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </CardAction>
        </CardHeader>
      </Card>
    </div>
  )
};

export const Keyboard: Story = {
  args: { defaultOpen: false },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const trigger = canvas.getByRole("button", { name: "Lane actions" });
    await userEvent.tab();
    await expect(trigger).toHaveFocus();
    await userEvent.keyboard("{ArrowDown}");
    const menu = await screen.findByRole("menu");
    await waitFor(() => expect(menu).toBeVisible());
    await waitFor(() => expect(menu).toContainElement(document.activeElement as HTMLElement));
    const first = document.activeElement;
    await userEvent.keyboard("{ArrowDown}");
    await waitFor(() => expect(document.activeElement).not.toBe(first));
    await expect(menu).toContainElement(document.activeElement as HTMLElement);
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("menu")).not.toBeInTheDocument());
    await expect(trigger).toHaveFocus();
  }
};

export const Themes: Story = {
  args: { defaultOpen: false },
  render: () => (
    <ThemePair>
      <Example />
    </ThemePair>
  )
};
