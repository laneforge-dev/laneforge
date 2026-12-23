import type { Meta, StoryObj } from "@storybook/react-vite";
import { GitPullRequest, Plus, RefreshCw } from "lucide-react";
import { expect, userEvent, within } from "storybook/test";
import { Button } from "../button";
import { Card, CardAction, CardDescription, CardHeader, CardTitle } from "../card";
import { Kbd, KbdGroup } from "../kbd";
import { Separator } from "../separator";
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from "../tooltip";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const sides = ["top", "right", "bottom", "left"] as const;

const meta = {
  title: "Building blocks/Primitives/Tooltip",
  component: TooltipContent,
  args: { children: "Create lane", side: "top" },
  argTypes: {
    side: { control: "select", options: sides },
    sideOffset: { control: "number" }
  },
  parameters: {
    layout: "centered",
    docs: {
      description: {
        component:
          "Short hint for a control, shown on hover and keyboard focus. Wrap the app in `TooltipProvider`; icon-only triggers still need their own `aria-label`."
      }
    }
  },
  decorators: [
    (Story) => (
      <TooltipProvider>
        <div className="p-16">
          <Story />
        </div>
      </TooltipProvider>
    )
  ],
  render: (args) => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Lanes</CardTitle>
        <CardDescription>laneforge-dev/laneforge</CardDescription>
        <CardAction>
          <Tooltip defaultOpen>
            <TooltipTrigger asChild>
              <Button variant="outline" size="icon-sm" aria-label="Create lane">
                <Plus />
              </Button>
            </TooltipTrigger>
            <TooltipContent {...args} />
          </Tooltip>
        </CardAction>
      </CardHeader>
    </Card>
  )
} satisfies Meta<typeof TooltipContent>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  decorators: [
    (Story) => (
      <TooltipProvider>
        <div className="min-h-40 p-16">
          <Story />
        </div>
      </TooltipProvider>
    )
  ],
  render: () => (
    <Matrix>
      <Specimen label="with shortcut">
        <Tooltip defaultOpen>
          <TooltipTrigger asChild>
            <Button variant="outline">Open palette</Button>
          </TooltipTrigger>
          <TooltipContent side="bottom">
            Open palette
            <KbdGroup className="ml-1.5">
              <Kbd>Ctrl</Kbd>
              <Kbd>K</Kbd>
            </KbdGroup>
          </TooltipContent>
        </Tooltip>
      </Specimen>
    </Matrix>
  )
};

export const Sides: Story = {
  parameters: { layout: "padded" },
  decorators: [
    (Story) => (
      <TooltipProvider>
        <div className="p-24">
          <Story />
        </div>
      </TooltipProvider>
    )
  ],
  render: () => (
    <div className="flex gap-48">
      {sides.map((side) => (
        <Tooltip key={side} defaultOpen>
          <TooltipTrigger asChild>
            <Button variant="outline" size="sm">
              {side}
            </Button>
          </TooltipTrigger>
          <TooltipContent side={side}>Tooltip {side}</TooltipContent>
        </Tooltip>
      ))}
    </div>
  )
};

export const Composition: Story = {
  decorators: [
    (Story) => (
      <TooltipProvider>
        <div className="px-16 pt-16 pb-20">
          <Story />
        </div>
      </TooltipProvider>
    )
  ],
  render: () => (
    <Card className="w-[400px]">
      <CardHeader>
        <CardTitle>Fix login redirect</CardTitle>
        <CardDescription>Worktree feature/fix-login</CardDescription>
      </CardHeader>
      <Separator />
      <div className="flex items-center gap-2 px-4">
        <Tooltip defaultOpen>
          <TooltipTrigger asChild>
            <Button variant="outline" size="sm">
              <GitPullRequest />
              Open pull request
            </Button>
          </TooltipTrigger>
          <TooltipContent side="bottom">
            Create a pull request
            <Kbd className="ml-1.5">P</Kbd>
          </TooltipContent>
        </Tooltip>
        <Tooltip>
          <TooltipTrigger asChild>
            <Button variant="ghost" size="icon-sm" aria-label="Refresh lane">
              <RefreshCw />
            </Button>
          </TooltipTrigger>
          <TooltipContent>Refresh lane</TooltipContent>
        </Tooltip>
      </div>
    </Card>
  )
};

export const Keyboard: Story = {
  render: () => (
    <Tooltip>
      <TooltipTrigger asChild>
        <Button variant="outline" size="icon" aria-label="Create lane">
          <Plus />
        </Button>
      </TooltipTrigger>
      <TooltipContent>Create lane</TooltipContent>
    </Tooltip>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.tab();
    await expect(canvas.getByRole("button", { name: "Create lane" })).toHaveFocus();
    const tip = await within(document.body).findByRole("tooltip");
    await expect(tip).toHaveTextContent("Create lane");
    await userEvent.keyboard("{Escape}");
    await expect(within(document.body).queryByRole("tooltip")).not.toBeInTheDocument();
  }
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  decorators: [
    (Story) => (
      <TooltipProvider>
        <div className="min-h-40">
          <Story />
        </div>
      </TooltipProvider>
    )
  ],
  render: () => (
    <ThemePair>
      <div className="grid place-items-center pt-10 pb-4">
        <Tooltip defaultOpen>
          <TooltipTrigger asChild>
            <Button variant="outline" size="icon" aria-label="Create lane">
              <Plus />
            </Button>
          </TooltipTrigger>
          <TooltipContent side="bottom">Create lane</TooltipContent>
        </Tooltip>
      </div>
    </ThemePair>
  )
};
