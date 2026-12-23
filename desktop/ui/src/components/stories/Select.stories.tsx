import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, screen, userEvent, waitFor, within } from "storybook/test";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Separator } from "@/components/ui/separator";
import { Field } from "../Field";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const agents = [
  { value: "claude", label: "Claude" },
  { value: "codex", label: "Codex" }
];

const modes = [
  { value: "default", label: "Ask before edits" },
  { value: "acceptEdits", label: "Accept edits" },
  { value: "plan", label: "Plan only" }
];

interface DemoSelectProps {
  id?: string;
  label?: string;
  options?: { value: string; label: string }[];
  initial?: string;
  disabled?: boolean;
  invalid?: boolean;
  open?: boolean;
  placeholder?: string;
}

function DemoSelect({
  id,
  label = "Agent",
  options = agents,
  initial,
  disabled,
  invalid,
  open,
  placeholder = "Choose an option"
}: DemoSelectProps) {
  const [value, setValue] = useState(initial);
  return (
    <Select value={value} onValueChange={setValue} disabled={disabled} open={open}>
      <SelectTrigger id={id} aria-label={label} aria-invalid={invalid || undefined}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent>
        {options.map((option) => (
          <SelectItem key={option.value} value={option.value}>
            {option.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}

const meta = {
  title: "Building blocks/Components/Select",
  component: Select,
  decorators: [
    (Story) => (
      <div className="w-64">
        <Story />
      </div>
    )
  ],
  parameters: {
    docs: {
      description: {
        component:
          "Radix Select with a flat popup. The trigger fills its container width, so size it through a wrapper or `className`. Give the trigger an accessible name through `aria-label` or a `Field` label."
      }
    }
  }
} satisfies Meta<typeof Select>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  render: () => <DemoSelect initial="claude" />
};

export const States: Story = {
  parameters: { layout: "padded" },
  decorators: [],
  render: () => (
    <Matrix>
      <Specimen label="placeholder">
        <div className="w-64">
          <DemoSelect label="Placeholder agent" />
        </div>
      </Specimen>
      <Specimen label="selected">
        <div className="w-64">
          <DemoSelect label="Selected agent" initial="claude" />
        </div>
      </Specimen>
      <Specimen label="disabled">
        <div className="w-64">
          <DemoSelect label="Disabled agent" initial="claude" disabled />
        </div>
      </Specimen>
      <Specimen label="invalid">
        <div className="w-64">
          <DemoSelect label="Invalid agent" invalid />
        </div>
      </Specimen>
    </Matrix>
  )
};

export const KeyboardSelection: Story = {
  render: () => <DemoSelect initial="claude" />,
  play: async ({ canvasElement }) => {
    const trigger = within(canvasElement).getByRole("combobox", { name: "Agent" });
    await userEvent.click(trigger);
    await userEvent.click(await screen.findByRole("option", { name: "Codex" }));
    await expect(trigger).toHaveTextContent("Codex");
    await waitFor(() => expect(screen.queryByRole("listbox")).not.toBeInTheDocument());
  }
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  decorators: [],
  render: () => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>New lane</CardTitle>
        <CardDescription>Pick the agent and how much it may do on its own.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <Field id="composition-agent" label="Agent">
          <DemoSelect id="composition-agent" label="Agent" initial="claude" />
        </Field>
        <Field id="composition-mode" label="Permission mode" hint="Changeable later per session.">
          <DemoSelect id="composition-mode" label="Permission mode" options={modes} initial="default" />
        </Field>
      </CardContent>
      <Separator />
      <CardFooter className="justify-end gap-2">
        <Button variant="ghost" size="sm">
          Cancel
        </Button>
        <Button size="sm">Create lane</Button>
      </CardFooter>
    </Card>
  )
};

export const Themes: Story = {
  decorators: [],
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <DemoSelect label="Agent" initial="claude" />
    </ThemePair>
  )
};
