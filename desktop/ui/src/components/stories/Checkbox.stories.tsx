import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useRef, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Checkbox } from "@/components/ui/checkbox";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/Checkbox",
  component: Checkbox,
  args: { checked: false, disabled: false, "aria-label": "Select all" },
  argTypes: {
    checked: { control: "radio", options: [true, false, "indeterminate"] },
    disabled: { control: "boolean" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Radix checkbox with an `indeterminate` state (`checked=\"indeterminate\"`), used for parent selections where only some children are selected. Pass `aria-label` or wrap it in a label."
      }
    }
  }
} satisfies Meta<typeof Checkbox>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  args: { onCheckedChange: () => undefined }
};

function FocusedCheckbox() {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    ref.current?.querySelector("button")?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return (
    <div ref={ref}>
      <Checkbox checked={false} aria-label="Focused" />
    </div>
  );
}

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="unchecked">
        <Checkbox checked={false} aria-label="Unchecked" />
      </Specimen>
      <Specimen label="checked">
        <Checkbox checked aria-label="Checked" />
      </Specimen>
      <Specimen label="indeterminate">
        <Checkbox checked="indeterminate" aria-label="Indeterminate" />
      </Specimen>
      <Specimen label="disabled">
        <Checkbox checked={false} disabled aria-label="Disabled" />
        <Checkbox checked disabled aria-label="Disabled checked" />
        <Checkbox checked="indeterminate" disabled aria-label="Disabled indeterminate" />
      </Specimen>
      <Specimen label="invalid">
        <Checkbox checked={false} aria-invalid="true" aria-label="Invalid" />
      </Specimen>
      <Specimen label="focus-visible">
        <FocusedCheckbox />
      </Specimen>
    </Matrix>
  )
};

const files = ["src/app.ts", "src/main.ts", "README.md"];

function SelectionTree() {
  const [selected, setSelected] = useState<string[]>(["src/app.ts"]);
  const all = selected.length === files.length;
  const some = selected.length > 0 && !all;
  return (
    <div className="grid gap-2">
      <label className="flex cursor-pointer items-center gap-2">
        <Checkbox
          checked={all ? true : some ? "indeterminate" : false}
          onCheckedChange={(checked) => setSelected(checked === true ? files : [])}
        />
        Select all
      </label>
      {files.map((file) => (
        <label key={file} className="ml-6 flex cursor-pointer items-center gap-2">
          <Checkbox
            checked={selected.includes(file)}
            onCheckedChange={(checked) =>
              setSelected((current) => (checked === true ? [...current, file] : current.filter((entry) => entry !== file)))
            }
          />
          {file}
        </label>
      ))}
    </div>
  );
}

export const ParentSelection: Story = {
  render: () => <SelectionTree />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const parent = canvas.getByRole("checkbox", { name: "Select all" });
    await expect(parent).toHaveAttribute("aria-checked", "mixed");
    parent.focus();
    await userEvent.keyboard(" ");
    await expect(parent).toHaveAttribute("aria-checked", "true");
    await userEvent.keyboard(" ");
    await expect(parent).toHaveAttribute("aria-checked", "false");
    await userEvent.click(canvas.getByRole("checkbox", { name: "README.md" }));
    await expect(parent).toHaveAttribute("aria-checked", "mixed");
  }
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Import sessions</CardTitle>
        <CardDescription>Choose which sessions become lanes.</CardDescription>
      </CardHeader>
      <CardContent>
        <SelectionTree />
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="flex gap-3">
        <Checkbox checked={false} aria-label="Unchecked" />
        <Checkbox checked aria-label="Checked" />
        <Checkbox checked="indeterminate" aria-label="Indeterminate" />
      </div>
    </ThemePair>
  )
};
