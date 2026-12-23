import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Segmented } from "../Segmented";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const viewOptions = [
  { value: "list", label: "List" },
  { value: "board", label: "Board" },
  { value: "graph", label: "Graph" }
];

function Controlled({ label = "View mode", initial = "list" }: { label?: string; initial?: string }) {
  const [value, setValue] = useState(initial);
  return <Segmented label={label} value={value} options={viewOptions} onChange={setValue} />;
}

function Playground(args: React.ComponentProps<typeof Segmented>) {
  const [value, setValue] = useState(args.value);
  return <Segmented {...args} value={value} onChange={setValue} />;
}

const meta = {
  title: "Building blocks/Components/Segmented",
  component: Segmented,
  args: { label: "View mode", value: "list", options: viewOptions, onChange: () => {} },
  parameters: {
    docs: {
      description: {
        component:
          "Single-choice toggle group for switching between a few mutually exclusive views. The `label` becomes the group's accessible name; selecting the active option again does nothing. The neutral selection pill slides to the new option with the same motion as `UnderlineTabs`, stays still on first render and resize, and respects `prefers-reduced-motion`."
      }
    }
  }
} satisfies Meta<typeof Segmented>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: (args) => <Playground {...args} />
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="first selected">
        <Controlled label="First selected" initial="list" />
      </Specimen>
      <Specimen label="last selected">
        <Controlled label="Last selected" initial="graph" />
      </Specimen>
    </Matrix>
  )
};

export const KeyboardNavigation: Story = {
  render: () => <Controlled />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.tab();
    await userEvent.keyboard("{ArrowRight}");
    await userEvent.keyboard("{Enter}");
    await expect(canvas.getByRole("radio", { name: "Board" })).toBeChecked();
  }
};

const spend = {
  day: { amount: "$4.20", note: "Today across 3 lanes" },
  week: { amount: "$27.80", note: "Last 7 days across 9 lanes" },
  month: { amount: "$96.40", note: "Last 30 days across 21 lanes" }
};

function SpendCard() {
  const [range, setRange] = useState<keyof typeof spend>("week");
  return (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Spend</CardTitle>
        <CardDescription>{spend[range].note}</CardDescription>
        <CardAction>
          <Segmented
            label="Time range"
            value={range}
            onChange={setRange}
            options={[
              { value: "day", label: "Day" },
              { value: "week", label: "Week" },
              { value: "month", label: "Month" }
            ]}
          />
        </CardAction>
      </CardHeader>
      <CardContent className="text-2xl tracking-[-.03em] tabular-nums">{spend[range].amount}</CardContent>
    </Card>
  );
}

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => <SpendCard />
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <Controlled />
    </ThemePair>
  )
};
