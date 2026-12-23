import type { Meta, StoryObj } from "@storybook/react-vite";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Label } from "../label";
import { Progress } from "../progress";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const meta = {
  title: "Building blocks/Primitives/Progress",
  component: Progress,
  args: { value: 60, "aria-label": "Agent progress" },
  argTypes: {
    value: { control: { type: "range", min: 0, max: 100, step: 1 } }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Determinate progress bar for a value between 0 and 100. Always give it an `aria-label`; override the fill colour through `indicatorClassName`."
      }
    }
  }
} satisfies Meta<typeof Progress>;

export default meta;
type Story = StoryObj<typeof meta>;

function LabeledProgress({
  label,
  id,
  value,
  indicatorClassName
}: {
  label: string;
  id: string;
  value: number;
  indicatorClassName?: string;
}) {
  return (
    <div className="grid gap-2">
      <div className="flex items-center justify-between">
        <Label htmlFor={id}>{label}</Label>
        <span className="text-[11px] text-muted-foreground tabular-nums">{value}%</span>
      </div>
      <Progress id={id} value={value} aria-label={label} indicatorClassName={indicatorClassName} />
    </div>
  );
}

export const Playground: Story = {
  parameters: { layout: "centered" },
  render: (args) => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Importing repository</CardTitle>
        <CardDescription>Cloning laneforge-dev/laneforge.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-2">
        <div className="flex items-center justify-between">
          <Label htmlFor="playground-progress">Progress</Label>
          <span className="text-[11px] text-muted-foreground tabular-nums">{args.value ?? 0}%</span>
        </div>
        <Progress {...args} id="playground-progress" aria-label="Import progress" />
      </CardContent>
    </Card>
  )
};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="default">
        <Card className="w-[360px]">
          <CardContent>
            <LabeledProgress id="variant-default" label="Agent run" value={60} />
          </CardContent>
        </Card>
      </Specimen>
      <Specimen label="custom indicator">
        <Card className="w-[360px]">
          <CardContent>
            <LabeledProgress id="variant-destructive" label="Disk usage" value={60} indicatorClassName="bg-destructive" />
          </CardContent>
        </Card>
      </Specimen>
    </Matrix>
  )
};

export const Values: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[360px]">
      <CardContent className="grid gap-4">
        {[0, 25, 50, 75, 100].map((value) => (
          <LabeledProgress key={value} id={`value-${value}`} label={`${value} percent`} value={value} />
        ))}
      </CardContent>
    </Card>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <Card className="w-[400px]">
      <CardHeader>
        <CardTitle>Creating lane</CardTitle>
        <CardDescription>Preparing worktree for feature/fix-login.</CardDescription>
      </CardHeader>
      <Separator />
      <CardContent className="grid gap-4">
        <LabeledProgress id="composition-checkout" label="Checking out branch" value={100} />
        <LabeledProgress id="composition-install" label="Installing dependencies" value={45} />
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button variant="outline" size="sm">
          Cancel
        </Button>
        <Button size="sm" loading loadingLabel="Creating lane…">
          Create lane
        </Button>
      </CardFooter>
    </Card>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <Progress value={60} aria-label="Theme progress" />
    </ThemePair>
  )
};
