import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useRef, type ReactNode } from "react";
import { Button } from "../button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "../card";
import { Input } from "../input";
import { Kbd } from "../kbd";
import { Label } from "../label";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function FieldRow({
  id,
  label,
  hint,
  error,
  required,
  children
}: {
  id: string;
  label: string;
  hint?: ReactNode;
  error?: string;
  required?: boolean;
  children: ReactNode;
}) {
  return (
    <div className="grid w-72 content-start gap-1.5">
      <Label htmlFor={id} required={required}>
        {label}
      </Label>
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

function FocusedInput() {
  const ref = useRef<HTMLInputElement>(null);
  useEffect(() => {
    ref.current?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return (
    <FieldRow id="state-focus" label="Branch" hint="Focus ring is a neutral 1px ring.">
      <Input ref={ref} id="state-focus" defaultValue="feature/storybook" />
    </FieldRow>
  );
}

const meta = {
  title: "Building blocks/Primitives/Input",
  component: Input,
  args: { id: "playground-input", placeholder: "feature/storybook", type: "text" },
  argTypes: {
    type: { control: "select", options: ["text", "password", "email", "number", "search"] },
    disabled: { control: "boolean" },
    placeholder: { control: "text" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Single-line text field. Always pair it with a label or `aria-label`. Mark validation errors with `aria-invalid`."
      }
    }
  },
  render: (args) => (
    <Card className="w-96">
      <CardHeader>
        <CardTitle>Branch</CardTitle>
        <CardDescription>The Git branch a new lane starts from.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-1.5">
        <Label htmlFor={args.id}>Branch name</Label>
        <Input {...args} />
        <p className="text-[11px] leading-[1.35] text-muted-foreground">Use letters, numbers and slashes.</p>
      </CardContent>
    </Card>
  )
} satisfies Meta<typeof Input>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      {(["text", "password", "email", "number", "search"] as const).map((type) => (
        <Specimen key={type} label={type}>
          <FieldRow id={`variant-${type}`} label={`${type[0].toUpperCase()}${type.slice(1)} field`}>
            <Input type={type} id={`variant-${type}`} placeholder={type} />
          </FieldRow>
        </Specimen>
      ))}
      <Specimen label="with value">
        <FieldRow id="variant-value" label="Branch" hint="Created from main.">
          <Input id="variant-value" defaultValue="feature/storybook" />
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
        <FieldRow id="state-default" label="Lane name" hint="Shown in the sidebar.">
          <Input id="state-default" placeholder="Fix login flow" />
        </FieldRow>
      </Specimen>
      <Specimen label="focus-visible">
        <FocusedInput />
      </Specimen>
      <Specimen label="disabled">
        <FieldRow id="state-disabled" label="Repository" hint="Locked after the lane is created.">
          <Input id="state-disabled" defaultValue="laneforge-dev/laneforge" disabled />
        </FieldRow>
      </Specimen>
      <Specimen label="invalid">
        <FieldRow id="state-invalid" label="Lane name" error="A lane with this name already exists.">
          <Input
            id="state-invalid"
            defaultValue="Fix login flow"
            aria-invalid="true"
            aria-describedby="state-invalid-error"
          />
        </FieldRow>
      </Specimen>
      <Specimen label="read only">
        <FieldRow id="state-readonly" label="Worktree path" hint="Managed by Laneforge.">
          <Input id="state-readonly" defaultValue="~/laneforge/worktrees/fix-login" readOnly />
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
        <FieldRow id="theme-default" label="Lane name" hint="Shown in the sidebar.">
          <Input id="theme-default" placeholder="Fix login flow" />
        </FieldRow>
        <FieldRow id="theme-value" label="Branch">
          <Input id="theme-value" defaultValue="feature/storybook" />
        </FieldRow>
        <FieldRow id="theme-disabled" label="Repository">
          <Input id="theme-disabled" defaultValue="laneforge-dev/laneforge" disabled />
        </FieldRow>
        <FieldRow id="theme-invalid" label="Lane name" error="A lane with this name already exists.">
          <Input
            id="theme-invalid"
            defaultValue="Fix login flow"
            aria-invalid="true"
            aria-describedby="theme-invalid-error"
          />
        </FieldRow>
      </div>
    </ThemePair>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <Card className="w-[28rem]">
      <CardHeader>
        <CardTitle>Rename lane</CardTitle>
        <CardDescription>Names appear in the sidebar and in the command menu.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <div className="grid gap-1.5">
          <Label htmlFor="composition-name" required>
            Lane name
          </Label>
          <Input id="composition-name" defaultValue="Fix login flow" />
        </div>
        <div className="grid gap-1.5">
          <Label htmlFor="composition-branch">Branch</Label>
          <Input id="composition-branch" defaultValue="lane/fix-login-flow" />
          <p className="text-[11px] leading-[1.35] text-muted-foreground">
            Press <Kbd>Enter</Kbd> to save.
          </p>
        </div>
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button>Cancel</Button>
        <Button variant="default">Save</Button>
      </CardFooter>
    </Card>
  )
};
