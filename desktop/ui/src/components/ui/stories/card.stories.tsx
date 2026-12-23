import type { Meta, StoryObj } from "@storybook/react-vite";
import type { ComponentProps } from "react";
import { Badge } from "../badge";
import { Button } from "../button";
import { Card, CardAction, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Progress } from "../progress";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function LaneCard({ className, ...props }: ComponentProps<typeof Card>) {
  return (
    <Card className={className ?? "w-[360px]"} {...props}>
      <CardHeader>
        <CardTitle>fix-login-redirect</CardTitle>
        <CardDescription>Claude on worktree feature/login-redirect</CardDescription>
        <CardAction>
          <Badge variant="good">Running</Badge>
        </CardAction>
      </CardHeader>
      <CardContent className="grid gap-2 text-[13px]">
        <div className="flex items-center justify-between text-muted-foreground">
          <span>Plan progress</span>
          <span className="tabular-nums">62%</span>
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
  );
}

function FullCard({ className }: { className?: string }) {
  return (
    <Card className={className ?? "w-[360px]"}>
      <CardHeader>
        <CardTitle>Lane overview</CardTitle>
        <CardDescription>Three agents running on isolated worktrees.</CardDescription>
        <CardAction>
          <Button variant="ghost" size="xs">
            Edit
          </Button>
        </CardAction>
      </CardHeader>
      <Separator />
      <CardContent className="text-[13px]">Each lane keeps its own branch and working directory.</CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button variant="outline" size="sm">
          Cancel
        </Button>
        <Button size="sm">Save</Button>
      </CardFooter>
    </Card>
  );
}

const meta = {
  title: "Building blocks/Primitives/Card",
  component: Card,
  args: { className: "w-[360px]" },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Surface container that groups related content. Compose it from `CardHeader`, `CardTitle`, `CardDescription`, `CardAction`, `CardContent` and `CardFooter`."
      }
    }
  },
  render: (args) => <LaneCard {...args} />
} satisfies Meta<typeof Card>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  render: () => (
    <Matrix>
      <Specimen label="content only">
        <Card className="w-[360px]">
          <CardContent className="text-[13px]">Content without a header.</CardContent>
        </Card>
      </Specimen>
      <Specimen label="header and content">
        <Card className="w-[360px]">
          <CardHeader>
            <CardTitle>Lane overview</CardTitle>
            <CardDescription>Three agents running on isolated worktrees.</CardDescription>
          </CardHeader>
          <CardContent className="text-[13px]">Each lane keeps its own branch and working directory.</CardContent>
        </Card>
      </Specimen>
      <Specimen label="header action, dividers and footer">
        <FullCard />
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  render: () => (
    <Matrix>
      <Specimen label="default">
        <Card className="w-[360px]">
          <CardContent className="text-[13px]">Default</CardContent>
        </Card>
      </Specimen>
      <Specimen label="focus-visible">
        <Card tabIndex={0} className="w-[360px] outline outline-1 outline-offset-1 outline-ring">
          <CardContent className="text-[13px]">Focusable card</CardContent>
        </Card>
      </Specimen>
      <Specimen label="disabled">
        <Card aria-disabled="true" className="w-[360px] opacity-50">
          <CardContent className="text-[13px]">Disabled</CardContent>
        </Card>
      </Specimen>
      <Specimen label="invalid">
        <Card aria-invalid="true" className="w-[360px] border-destructive">
          <CardContent className="text-[13px]">Invalid</CardContent>
        </Card>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  render: () => (
    <div className="flex flex-wrap items-start gap-4">
      <LaneCard />
      <Card className="w-[360px]">
        <CardHeader>
          <CardTitle>refactor-session-store</CardTitle>
          <CardDescription>Codex on worktree refactor/session-store</CardDescription>
          <CardAction>
            <Badge variant="destructive">Needs input</Badge>
          </CardAction>
        </CardHeader>
        <CardContent className="grid gap-2 text-[13px]">
          <div className="flex items-center justify-between text-muted-foreground">
            <span>Plan progress</span>
            <span className="tabular-nums">30%</span>
          </div>
          <Progress value={30} aria-label="Plan progress" />
        </CardContent>
        <Separator />
        <CardFooter className="justify-end gap-2">
          <Button variant="ghost" size="sm">
            Open worktree
          </Button>
          <Button size="sm">Answer agent</Button>
        </CardFooter>
      </Card>
    </div>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <LaneCard className="w-full" />
    </ThemePair>
  )
};
