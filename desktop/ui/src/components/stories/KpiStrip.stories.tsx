import type { Meta, StoryObj } from "@storybook/react-vite";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { KpiStrip, type Kpi } from "../KpiStrip";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const items: Kpi[] = [
  { label: "Running agents", value: "4", detail: "2 waiting for input" },
  { label: "Lanes", value: "12", detail: "3 with changes" },
  { label: "Cost today", value: "$8.42", detail: "42% cached input", progress: 42 },
  { label: "Tokens", value: "1.2M", detail: "last 24 hours" }
];

const meta = {
  title: "Building blocks/Components/KpiStrip",
  component: KpiStrip,
  args: { label: "Overview", items },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Horizontal strip of key figures. Layout adapts to 3, 4 or 5 items; each item may carry a detail line and a progress bar (0–100)."
      }
    }
  }
} satisfies Meta<typeof KpiStrip>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  render: () => (
    <Matrix>
      <Specimen label="3 items">
        <div className="w-full">
          <KpiStrip label="Three" items={items.slice(0, 3)} />
        </div>
      </Specimen>
      <Specimen label="4 items">
        <div className="w-full">
          <KpiStrip label="Four" items={items} />
        </div>
      </Specimen>
      <Specimen label="5 items">
        <div className="w-full">
          <KpiStrip label="Five" items={[...items, { label: "Needs you", value: "2", valueClassName: "text-warn" }]} />
        </div>
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  render: () => (
    <Matrix>
      <Specimen label="progress 0 / 50 / 100 / clamped">
        <div className="w-full">
          <KpiStrip
            label="Progress"
            items={[
              { label: "Empty", value: "0%", progress: 0 },
              { label: "Half", value: "50%", progress: 50 },
              { label: "Full", value: "100%", progress: 100 },
              { label: "Over", value: "150%", progress: 150 }
            ]}
          />
        </div>
      </Specimen>
      <Specimen label="no detail">
        <div className="w-full">
          <KpiStrip label="Plain" items={items.map(({ label, value }) => ({ label, value }))} />
        </div>
      </Specimen>
    </Matrix>
  )
};


export const Composition: Story = {
  render: () => (
    <div className="grid max-w-3xl gap-4">
      <KpiStrip label="Key figures" items={items} />
      <Card>
        <CardHeader>
          <CardTitle>Daily spend</CardTitle>
          <CardDescription>Last 7 days across all lanes.</CardDescription>
        </CardHeader>
        <CardContent className="text-muted-foreground">Chart placeholder</CardContent>
      </Card>
    </div>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <KpiStrip label="Themed" items={items} />
    </ThemePair>
  )
};
