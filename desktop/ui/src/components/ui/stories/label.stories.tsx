import type { Meta, StoryObj } from "@storybook/react-vite";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Input } from "../input";
import { Label } from "../label";
import { Separator } from "../separator";
import { Textarea } from "../textarea";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const hintClass = "text-[11px] leading-[1.35] text-muted-foreground";

const meta = {
  title: "Building blocks/Primitives/Label",
  component: Label,
  args: { children: "Lane name", htmlFor: "playground-field" },
  argTypes: {
    children: { control: "text" },
    required: { control: "boolean" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Accessible text label for a form control. Always associate it through `htmlFor` or by wrapping the control; it dims automatically when the sibling control is disabled."
      }
    }
  },
  render: (args) => (
    <Card className="w-96">
      <CardHeader>
        <CardTitle>New lane</CardTitle>
        <CardDescription>Labels sit above their control.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-1.5">
        <Label {...args} />
        <Input id="playground-field" placeholder="Fix login flow" />
        <p className={hintClass}>Shown in the sidebar.</p>
      </CardContent>
    </Card>
  )
} satisfies Meta<typeof Label>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="with control">
        <div className="grid w-72 gap-1.5">
          <Label htmlFor="variant-notes">Notes</Label>
          <Textarea id="variant-notes" rows={2} />
          <p className={hintClass}>Optional context for the agent.</p>
        </div>
      </Specimen>
      <Specimen label="required">
        <div className="grid w-72 gap-1.5">
          <Label htmlFor="variant-name" required>
            Lane name
          </Label>
          <Input id="variant-name" required />
          <p className={hintClass}>Required.</p>
        </div>
      </Specimen>
      <Specimen label="wrapping control">
        <Label>
          <input type="checkbox" />
          Remember choice
        </Label>
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="default">
        <div className="grid w-72 gap-1.5">
          <Label htmlFor="state-default">Notes</Label>
          <Textarea id="state-default" rows={2} />
          <p className={hintClass}>Optional context for the agent.</p>
        </div>
      </Specimen>
      <Specimen label="disabled">
        <div className="group grid w-72 gap-1.5" data-disabled="true">
          <Label htmlFor="state-disabled">Notes</Label>
          <Textarea id="state-disabled" rows={2} disabled />
          <p className={hintClass}>Locked while the agent is running.</p>
        </div>
      </Specimen>
      <Specimen label="invalid">
        <div className="grid w-72 gap-1.5">
          <Label htmlFor="state-invalid">Notes</Label>
          <Textarea id="state-invalid" rows={2} aria-invalid="true" aria-describedby="state-invalid-error" />
          <p id="state-invalid-error" role="alert" className="text-[11px] leading-[1.35] text-warn">
            Notes cannot be empty.
          </p>
        </div>
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="grid gap-4">
        <div className="grid gap-1.5">
          <Label htmlFor="theme-field">Notes</Label>
          <Textarea id="theme-field" rows={2} />
          <p className={hintClass}>Optional context for the agent.</p>
        </div>
        <div className="grid gap-1.5">
          <Label htmlFor="theme-required" required>
            Lane name
          </Label>
          <Input id="theme-required" />
        </div>
      </div>
    </ThemePair>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <Card className="w-[28rem]">
      <CardHeader>
        <CardTitle>New lane</CardTitle>
        <CardDescription>Create an isolated worktree for an agent.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <div className="grid gap-1.5">
          <Label htmlFor="composition-name" required>
            Lane name
          </Label>
          <Input id="composition-name" placeholder="Fix login flow" />
        </div>
        <div className="grid gap-1.5">
          <Label htmlFor="composition-notes">Notes</Label>
          <Textarea id="composition-notes" placeholder="Anything the agent should know" />
          <p className={hintClass}>Optional.</p>
        </div>
        <Label>
          <input type="checkbox" defaultChecked />
          Open the lane after creating it
        </Label>
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button>Cancel</Button>
        <Button variant="default">Create lane</Button>
      </CardFooter>
    </Card>
  )
};
