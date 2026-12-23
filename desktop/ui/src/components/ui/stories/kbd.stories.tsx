import type { Meta, StoryObj } from "@storybook/react-vite";
import { Command, Search } from "lucide-react";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "../card";
import { Kbd, KbdGroup } from "../kbd";
import { Separator } from "../separator";
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from "../tooltip";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const meta = {
  title: "Building blocks/Primitives/Kbd",
  component: Kbd,
  args: { children: "K" },
  parameters: {
    docs: {
      description: {
        component:
          "Keyboard key hint. Use `Kbd` for a single key and `KbdGroup` to chain keys of one shortcut. Inside a tooltip it switches to the inverted text colour automatically."
      }
    }
  }
} satisfies Meta<typeof Kbd>;

export default meta;
type Story = StoryObj<typeof meta>;

function ShortcutRow({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex items-center justify-between px-4 py-2 text-[13px]">
      <span>{label}</span>
      {children}
    </div>
  );
}

export const Playground: Story = {
  parameters: { layout: "centered" },
  render: (args) => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Keyboard shortcuts</CardTitle>
        <CardDescription>Move through lanes without the mouse.</CardDescription>
      </CardHeader>
      <Separator />
      <ShortcutRow label="Open command palette">
        <KbdGroup>
          <Kbd>Ctrl</Kbd>
          <Kbd {...args} />
        </KbdGroup>
      </ShortcutRow>
    </Card>
  )
};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="single key">
        <Kbd>Esc</Kbd>
        <Kbd>Enter</Kbd>
        <Kbd>K</Kbd>
      </Specimen>
      <Specimen label="group">
        <KbdGroup>
          <Kbd>Ctrl</Kbd>
          <Kbd>Shift</Kbd>
          <Kbd>P</Kbd>
        </KbdGroup>
      </Specimen>
      <Specimen label="with icon">
        <KbdGroup>
          <Kbd>
            <Command />
          </Kbd>
          <Kbd>K</Kbd>
        </KbdGroup>
      </Specimen>
      <Specimen label="inline in text">
        <p className="text-sm text-text">
          Press <Kbd>Esc</Kbd> to close the dialog.
        </p>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  decorators: [
    (Story) => (
      <TooltipProvider>
        <Story />
      </TooltipProvider>
    )
  ],
  render: () => (
    <Card className="w-[400px]">
      <CardHeader>
        <CardTitle>Shortcuts</CardTitle>
        <CardDescription>Keys used across lanes and agents.</CardDescription>
      </CardHeader>
      <Separator />
      <ShortcutRow label="Open command palette">
        <KbdGroup>
          <Kbd>Ctrl</Kbd>
          <Kbd>K</Kbd>
        </KbdGroup>
      </ShortcutRow>
      <Separator />
      <ShortcutRow label="Send message to agent">
        <KbdGroup>
          <Kbd>Ctrl</Kbd>
          <Kbd>Enter</Kbd>
        </KbdGroup>
      </ShortcutRow>
      <Separator />
      <ShortcutRow label="Close dialog">
        <Kbd>Esc</Kbd>
      </ShortcutRow>
      <Separator />
      <CardContent className="flex items-center justify-between pt-1">
        <Tooltip>
          <TooltipTrigger asChild>
            <Button variant="outline" size="sm">
              <Search />
              Search lanes
              <Kbd>/</Kbd>
            </Button>
          </TooltipTrigger>
          <TooltipContent>
            Search lanes
            <Kbd className="ml-1.5">/</Kbd>
          </TooltipContent>
        </Tooltip>
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="grid gap-3 text-sm">
        <KbdGroup>
          <Kbd>Ctrl</Kbd>
          <Kbd>K</Kbd>
        </KbdGroup>
        <p>
          Press <Kbd>Esc</Kbd> to close.
        </p>
      </div>
    </ThemePair>
  )
};
