import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useRef, type ReactNode } from "react";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Kbd } from "../kbd";
import { Label } from "../label";
import { Separator } from "../separator";
import { Textarea } from "../textarea";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function FieldRow({
  id,
  label,
  hint,
  error,
  children
}: {
  id: string;
  label: string;
  hint?: ReactNode;
  error?: string;
  children: ReactNode;
}) {
  return (
    <div className="grid w-80 content-start gap-1.5">
      <Label htmlFor={id}>{label}</Label>
      {children}
      {error ? (
        <p id={`${id}-error`} role="alert" className="text-[11px] leading-[1.35] text-warn">
          {error}
        </p>
      ) : (
        hint && <p className="text-[11px] leading-[1.35] text-muted-foreground">{hint}</p>
      )}
    </div>
  );
}

function FocusedTextarea() {
  const ref = useRef<HTMLTextAreaElement>(null);
  useEffect(() => {
    ref.current?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return (
    <FieldRow id="state-focus" label="Prompt" hint="Focus ring is a neutral 1px ring.">
      <Textarea ref={ref} id="state-focus" defaultValue="Refactor the lane list" />
    </FieldRow>
  );
}

const meta = {
  title: "Building blocks/Primitives/Textarea",
  component: Textarea,
  args: { id: "playground-textarea", placeholder: "Describe what the agent should do" },
  argTypes: {
    disabled: { control: "boolean" },
    placeholder: { control: "text" },
    rows: { control: "number" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Multi-line text input. Pair it with a `Label` or an `aria-label`; mark validation failures with `aria-invalid`. Autocorrect, autocapitalize and spellcheck are off by design."
      }
    }
  },
  render: (args) => (
    <Card className="w-[28rem]">
      <CardHeader>
        <CardTitle>Prompt</CardTitle>
        <CardDescription>The first message sent to the agent.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-1.5">
        <Label htmlFor={args.id}>Task description</Label>
        <Textarea {...args} />
      </CardContent>
      <CardFooter className="justify-end gap-2">
        <Button>Clear</Button>
        <Button variant="default">Send</Button>
      </CardFooter>
    </Card>
  )
} satisfies Meta<typeof Textarea>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="placeholder">
        <FieldRow id="variant-placeholder" label="Prompt" hint="Grows from 82px up to 240px.">
          <Textarea id="variant-placeholder" placeholder="Describe the task" />
        </FieldRow>
      </Specimen>
      <Specimen label="with value">
        <FieldRow id="variant-value" label="Prompt">
          <Textarea id="variant-value" defaultValue="Refactor the lane list" />
        </FieldRow>
      </Specimen>
      <Specimen label="rows">
        <FieldRow id="variant-rows" label="Notes" hint="Six rows.">
          <Textarea id="variant-rows" rows={6} />
        </FieldRow>
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="default">
        <FieldRow id="state-default" label="Prompt" hint="Markdown is supported.">
          <Textarea id="state-default" defaultValue="Add dark mode to the settings page" />
        </FieldRow>
      </Specimen>
      <Specimen label="focus-visible">
        <FocusedTextarea />
      </Specimen>
      <Specimen label="disabled">
        <FieldRow id="state-disabled" label="Prompt" hint="Locked while the agent is running.">
          <Textarea id="state-disabled" defaultValue="Add dark mode to the settings page" disabled />
        </FieldRow>
      </Specimen>
      <Specimen label="invalid">
        <FieldRow id="state-invalid" label="Prompt" error="Describe the task before starting the lane.">
          <Textarea id="state-invalid" aria-invalid="true" aria-describedby="state-invalid-error" />
        </FieldRow>
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="grid gap-4">
        <FieldRow id="theme-placeholder" label="Prompt" hint="Markdown is supported.">
          <Textarea id="theme-placeholder" placeholder="Describe the task" />
        </FieldRow>
        <FieldRow id="theme-value" label="Prompt">
          <Textarea id="theme-value" defaultValue="Add dark mode to the settings page" />
        </FieldRow>
        <FieldRow id="theme-invalid" label="Prompt" error="Describe the task before starting the lane.">
          <Textarea id="theme-invalid" aria-invalid="true" aria-describedby="theme-invalid-error" />
        </FieldRow>
        <FieldRow id="theme-disabled" label="Prompt">
          <Textarea id="theme-disabled" defaultValue="Locked" disabled />
        </FieldRow>
      </div>
    </ThemePair>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <Card className="w-[30rem]">
      <CardHeader>
        <CardTitle>Follow-up message</CardTitle>
        <CardDescription>Sent to the running agent in this lane.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-1.5">
        <Label htmlFor="composition-message" required>
          Message
        </Label>
        <Textarea id="composition-message" defaultValue="Also cover the empty state in the tests." />
        <p className="text-[11px] leading-[1.35] text-muted-foreground">
          Press <Kbd>⌘</Kbd> <Kbd>Enter</Kbd> to send.
        </p>
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button>Discard</Button>
        <Button variant="default">Send message</Button>
      </CardFooter>
    </Card>
  )
};
