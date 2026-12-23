import type { Meta, StoryObj } from "@storybook/react-vite";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { StatusDot } from "../StatusDot";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const tones = ["live", "waiting", "idle", "observed", "failed"] as const;

const meta = {
  title: "Building blocks/Components/StatusDot",
  component: StatusDot,
  args: { tone: "live", compact: false },
  argTypes: {
    tone: { control: "select", options: tones },
    compact: { control: "boolean" }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Decorative indicator of an agent session state. It is hidden from assistive technology, so always pair it with a visible text label. The `live` tone breathes with a slow, low-contrast ring; the pulse is off under reduced motion, and a tone change fades in."
      }
    }
  }
} satisfies Meta<typeof StatusDot>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      {tones.map((tone) => (
        <Specimen key={tone} label={tone}>
          <span className="flex items-center gap-3 p-1">
            <StatusDot tone={tone} />
            <span>{tone}</span>
          </span>
        </Specimen>
      ))}
    </Matrix>
  )
};

export const Sizes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="default">
        {tones.map((tone) => (
          <span key={tone} className="flex items-center gap-3 p-1">
            <StatusDot tone={tone} />
            <span>{tone}</span>
          </span>
        ))}
      </Specimen>
      <Specimen label="compact">
        {tones.map((tone) => (
          <span key={tone} className="flex items-center gap-3 p-1">
            <StatusDot tone={tone} compact />
            <span>{tone}</span>
          </span>
        ))}
      </Specimen>
    </Matrix>
  )
};

const lanes = [
  { name: "fix-login-redirect", tone: "live", note: "Running" },
  { name: "refactor-session-store", tone: "waiting", note: "Needs your input" },
  { name: "update-docs", tone: "idle", note: "Idle" },
  { name: "migrate-db", tone: "failed", note: "Failed" }
] as const;

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[360px]">
      <CardHeader>
        <CardTitle>Lanes</CardTitle>
        <CardDescription>Only a running agent pulses.</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-3">
        {lanes.map((lane) => (
          <div key={lane.name} className="flex items-center gap-3">
            <StatusDot tone={lane.tone} />
            <span className="min-w-0 flex-1 truncate">{lane.name}</span>
            <span className="text-xs text-muted-foreground">{lane.note}</span>
          </div>
        ))}
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="grid gap-3">
        {tones.map((tone) => (
          <span key={tone} className="flex items-center gap-3">
            <StatusDot tone={tone} />
            <span>{tone}</span>
          </span>
        ))}
      </div>
    </ThemePair>
  )
};
