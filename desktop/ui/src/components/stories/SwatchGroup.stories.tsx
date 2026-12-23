import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, fn, userEvent, within } from "storybook/test";
import { SwatchGroup } from "../SwatchGroup";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const labelColors = [
  { value: "#5b8def", label: "Blue" },
  { value: "#9b7be0", label: "Purple" },
  { value: "#3fa37a", label: "Green" },
  { value: "#b8a03a", label: "Yellow" },
  { value: "#d9734e", label: "Orange" },
  { value: "#d65a7a", label: "Pink" },
  { value: "#8a8f98", label: "Gray" }
] as const;

const meta = {
  title: "Building blocks/Components/SwatchGroup",
  component: SwatchGroup,
  args: { label: "Label color", swatches: labelColors, value: "#9b7be0", onChange: fn(), shape: "square" },
  argTypes: { shape: { control: "inline-radio", options: ["square", "round"] } },
  parameters: {
    docs: {
      description: {
        component:
          "Radio group of color swatches, used for label colors and accent presets. Arrow keys move and select, with wrap-around. The check mark picks a readable color against the swatch."
      }
    }
  }
} satisfies Meta<typeof SwatchGroup>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Shapes: Story = {
  parameters: { layout: "padded" },
  render: (args) => (
    <Matrix>
      <Specimen label="square">
        <SwatchGroup {...args} shape="square" />
      </Specimen>
      <Specimen label="round">
        <SwatchGroup {...args} label="Accent color" shape="round" value="#5b8def" />
      </Specimen>
      <Specimen label="nothing selected">
        <SwatchGroup {...args} label="New label color" value={null} />
      </Specimen>
    </Matrix>
  )
};

function Controlled({ onChange }: { onChange: (value: string) => void }) {
  const [value, setValue] = useState<string>("#5b8def");
  return (
    <SwatchGroup
      label="Label color"
      swatches={labelColors}
      value={value}
      onChange={(next) => {
        setValue(next);
        onChange(next);
      }}
    />
  );
}

export const KeyboardSelection: Story = {
  render: (args) => <Controlled onChange={args.onChange} />,
  play: async ({ args, canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.tab();
    await expect(canvas.getByRole("radio", { name: "Blue" })).toHaveFocus();
    await userEvent.keyboard("{ArrowRight}");
    await expect(canvas.getByRole("radio", { name: "Purple" })).toHaveFocus();
    await userEvent.keyboard(" ");
    await expect(canvas.getByRole("radio", { name: "Purple" })).toBeChecked();
    await expect(args.onChange).toHaveBeenLastCalledWith("#9b7be0");
    await userEvent.keyboard("{ArrowLeft}{ArrowLeft}");
    await expect(canvas.getByRole("radio", { name: "Gray" })).toHaveFocus();
  }
};

export const KeyboardSelectionLight: Story = { ...KeyboardSelection, globals: { theme: "light" } };

export const Themes: Story = {
  render: (args) => (
    <ThemePair>
      <SwatchGroup {...args} />
    </ThemePair>
  )
};
