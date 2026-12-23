import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useRef, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Switch } from "../switch";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const meta = {
  title: "Building blocks/Primitives/Switch",
  component: Switch,
  args: { checked: false, disabled: false, "aria-label": "Discover sessions" },
  argTypes: { checked: { control: "boolean" }, disabled: { control: "boolean" } },
  parameters: {
    docs: {
      description: {
        component:
          "Radix switch for settings that apply immediately. Neutral: the track fills with the text colour when on. Pair it with a visible label or pass `aria-label`; it exposes `role=\"switch\"`."
      }
    }
  }
} satisfies Meta<typeof Switch>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = { args: { onCheckedChange: () => undefined } };

function FocusedSwitch() {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    ref.current?.querySelector("button")?.focus({ focusVisible: true } as FocusOptions);
  }, []);
  return (
    <div ref={ref}>
      <Switch checked={false} aria-label="Focused" />
    </div>
  );
}

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="off / on">
        <Switch checked={false} aria-label="Off" />
        <Switch checked aria-label="On" />
      </Specimen>
      <Specimen label="disabled">
        <Switch checked={false} disabled aria-label="Disabled off" />
        <Switch checked disabled aria-label="Disabled on" />
      </Specimen>
      <Specimen label="invalid">
        <Switch checked={false} aria-invalid="true" aria-label="Invalid" />
      </Specimen>
      <Specimen label="focus-visible">
        <FocusedSwitch />
      </Specimen>
    </Matrix>
  )
};

function LabelledSwitch() {
  const [on, setOn] = useState(false);
  return (
    <label className="flex items-center justify-between gap-6 text-[13px]">
      Discover sessions automatically
      <Switch checked={on} onCheckedChange={setOn} />
    </label>
  );
}

export const Interaction: Story = {
  render: () => <LabelledSwitch />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const toggle = canvas.getByRole("switch");
    await expect(toggle).toHaveAttribute("aria-checked", "false");
    await userEvent.click(toggle);
    await expect(toggle).toHaveAttribute("aria-checked", "true");
    toggle.focus();
    await userEvent.keyboard(" ");
    await expect(toggle).toHaveAttribute("aria-checked", "false");
  }
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="flex gap-3">
        <Switch checked={false} aria-label="Off" />
        <Switch checked aria-label="On" />
      </div>
    </ThemePair>
  )
};
