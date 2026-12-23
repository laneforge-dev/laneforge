import type { Meta, StoryObj } from "@storybook/react-vite";
import type { ComponentProps } from "react";
import { Badge } from "../badge";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Progress } from "../progress";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function Panel({ separator }: { separator: ComponentProps<typeof Separator> }) {
  return (
    <Card className="w-80">
      <CardHeader>
        <CardTitle>Lane overview</CardTitle>
        <CardDescription>Three agents running on isolated worktrees.</CardDescription>
      </CardHeader>
      <Separator {...separator} />
      <CardContent className="text-[13px]">Each lane keeps its own branch and working directory.</CardContent>
    </Card>
  );
}

function ToolbarSeparators() {
  return (
    <div className="flex h-8 items-center gap-3 text-[13px]">
      <span>Diff</span>
      <Separator orientation="vertical" />
      <span>Files</span>
      <Separator orientation="vertical" />
      <span>Timeline</span>
    </div>
  );
}

const meta = {
  title: "Building blocks/Primitives/Separator",
  component: Separator,
  argTypes: {
    orientation: { control: "inline-radio", options: ["horizontal", "vertical"] },
    decorative: { control: "boolean" }
  },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Hairline divider in a neutral grey. It is inset by the card padding so its ends line up with the text and it never runs to the edge. Use it between sections of a card or panel; use spacing alone where content is already clearly grouped."
      }
    }
  },
  render: (args) => (args.orientation === "vertical" ? <ToolbarSeparators /> : <Panel separator={args} />)
} satisfies Meta<typeof Separator>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  render: () => (
    <Matrix>
      <Specimen label="horizontal, inset">
        <Panel separator={{}} />
      </Specimen>
      <Specimen label="horizontal, full width">
        <Panel separator={{ className: "data-[orientation=horizontal]:mx-0" }} />
      </Specimen>
      <Specimen label="vertical">
        <ToolbarSeparators />
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  render: () => (
    <Card className="w-[380px]">
      <CardHeader>
        <CardTitle>fix-login-redirect</CardTitle>
        <CardDescription>Claude on feature/login-redirect</CardDescription>
      </CardHeader>
      <Separator />
      <CardContent className="grid gap-3 text-[13px]">
        <div className="flex h-5 items-center gap-3">
          <Badge variant="good">Running</Badge>
          <Separator orientation="vertical" className="my-0 h-4" />
          <span className="text-muted-foreground">3 files changed</span>
          <Separator orientation="vertical" className="my-0 h-4" />
          <span className="text-muted-foreground">12 min</span>
        </div>
        <Progress value={62} aria-label="Plan progress" />
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button variant="ghost" size="sm">
          Open worktree
        </Button>
        <Button size="sm">Open pull request</Button>
      </CardFooter>
    </Card>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <Panel separator={{}} />
    </ThemePair>
  )
};
