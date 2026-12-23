import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useRef, type ReactNode } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Input } from "../input";
import { Label } from "../label";
import { RadioGroup, RadioGroupItem } from "../radio-group";
import { Separator } from "../separator";
import { Textarea } from "../textarea";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const options = ["Claude", "Codex", "Other"] as const;

function Options({ prefix, disabled, invalid }: { prefix: string; disabled?: boolean; invalid?: boolean }) {
  return (
    <>
      {options.map((option) => (
        <Label key={option} className="text-[13px] text-text">
          <RadioGroupItem
            value={option}
            id={`${prefix}-${option}`}
            disabled={disabled}
            aria-invalid={invalid ? "true" : undefined}
          />
          {option}
        </Label>
      ))}
    </>
  );
}

function FieldRow({
  title,
  hint,
  error,
  errorId,
  children
}: {
  title: string;
  hint?: ReactNode;
  error?: string;
  errorId?: string;
  children: ReactNode;
}) {
  return (
    <div className="grid w-72 content-start gap-2">
      <span className="text-xs text-muted-foreground">{title}</span>
      {children}
      {error ? (
        <p id={errorId} role="alert" className="text-[11px] leading-[1.35] text-warn">
          {error}
        </p>
      ) : (
        hint && <p className="text-[11px] leading-[1.35] text-muted-foreground">{hint}</p>
      )}
    </div>
  );
}

function FocusedRadio() {
  const ref = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    ref.current?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return (
    <FieldRow title="Agent" hint="Focus ring is a neutral 1px ring.">
      <RadioGroup defaultValue="Codex" aria-label="Focused agent">
        <Label className="text-[13px] text-text">
          <RadioGroupItem ref={ref} value="Codex" />
          Codex
        </Label>
      </RadioGroup>
    </FieldRow>
  );
}

const meta = {
  title: "Building blocks/Primitives/RadioGroup",
  component: RadioGroup,
  args: { defaultValue: "Claude", "aria-label": "Agent" },
  argTypes: {
    disabled: { control: "boolean" },
    orientation: { control: "select", options: ["vertical", "horizontal"] }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Single choice from a small set of options. Give every `RadioGroupItem` a `Label` and the group an `aria-label`. Arrow keys move the selection once the group has focus."
      }
    }
  },
  render: (args) => (
    <Card className="w-96">
      <CardHeader>
        <CardTitle>Agent</CardTitle>
        <CardDescription>Choose which agent runs in this lane.</CardDescription>
      </CardHeader>
      <Separator />
      <CardContent>
        <RadioGroup {...args}>
          <Options prefix="playground" />
        </RadioGroup>
      </CardContent>
    </Card>
  )
} satisfies Meta<typeof RadioGroup>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="vertical">
        <FieldRow title="Agent" hint="One agent per lane.">
          <RadioGroup defaultValue="Codex" aria-label="Vertical agent">
            <Options prefix="vertical" />
          </RadioGroup>
        </FieldRow>
      </Specimen>
      <Specimen label="horizontal">
        <FieldRow title="Agent" hint="One agent per lane.">
          <RadioGroup
            defaultValue="Codex"
            aria-label="Horizontal agent"
            className="grid-flow-col justify-start gap-4"
            orientation="horizontal"
          >
            <Options prefix="horizontal" />
          </RadioGroup>
        </FieldRow>
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="unchecked">
        <FieldRow title="Agent" hint="Nothing selected yet.">
          <RadioGroup aria-label="Unchecked agent">
            <Options prefix="unchecked" />
          </RadioGroup>
        </FieldRow>
      </Specimen>
      <Specimen label="checked">
        <FieldRow title="Agent">
          <RadioGroup defaultValue="Claude" aria-label="Checked agent">
            <Options prefix="checked" />
          </RadioGroup>
        </FieldRow>
      </Specimen>
      <Specimen label="focus-visible">
        <FocusedRadio />
      </Specimen>
      <Specimen label="disabled">
        <FieldRow title="Agent" hint="Locked after the lane starts.">
          <RadioGroup defaultValue="Codex" aria-label="Disabled agent" disabled>
            <Options prefix="disabled" disabled />
          </RadioGroup>
        </FieldRow>
      </Specimen>
      <Specimen label="invalid">
        <FieldRow title="Agent" error="Choose an agent to continue." errorId="invalid-agent-error">
          <RadioGroup aria-label="Invalid agent" aria-describedby="invalid-agent-error">
            <Options prefix="invalid" invalid />
          </RadioGroup>
        </FieldRow>
      </Specimen>
    </Matrix>
  )
};

export const Keyboard: Story = {
  render: () => (
    <FieldRow title="Agent" hint="Use the arrow keys to move, Space to select.">
      <RadioGroup defaultValue="Claude" aria-label="Keyboard agent">
        <Options prefix="keyboard" />
      </RadioGroup>
    </FieldRow>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    canvas.getByRole("radio", { name: "Claude" }).focus();
    await userEvent.keyboard("{ArrowDown}");
    await expect(canvas.getByRole("radio", { name: "Codex" })).toHaveFocus();
    await userEvent.keyboard("{ArrowDown}");
    await expect(canvas.getByRole("radio", { name: "Other" })).toHaveFocus();
    await userEvent.keyboard("{ArrowUp}");
    await expect(canvas.getByRole("radio", { name: "Codex" })).toHaveFocus();
    await userEvent.keyboard(" ");
    await expect(canvas.getByRole("radio", { name: "Codex" })).toBeChecked();
  }
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <FieldRow title="Agent" hint="One agent per lane.">
        <RadioGroup defaultValue="Codex" aria-label="Theme agent">
          <Options prefix="theme" />
        </RadioGroup>
      </FieldRow>
    </ThemePair>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <Card className="w-[30rem]">
      <CardHeader>
        <CardTitle>New lane</CardTitle>
        <CardDescription>Start an agent in its own Git worktree.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <div className="grid gap-1.5">
          <Label htmlFor="composition-name" required>
            Lane name
          </Label>
          <Input id="composition-name" placeholder="Fix login flow" />
        </div>
        <div className="grid gap-2">
          <span className="text-xs text-muted-foreground">Agent</span>
          <RadioGroup defaultValue="Claude" aria-label="Composition agent">
            <Options prefix="composition" />
          </RadioGroup>
        </div>
        <div className="grid gap-1.5">
          <Label htmlFor="composition-prompt">Prompt</Label>
          <Textarea id="composition-prompt" placeholder="Describe what the agent should do" />
        </div>
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button>Cancel</Button>
        <Button variant="default">Create lane</Button>
      </CardFooter>
    </Card>
  )
};
