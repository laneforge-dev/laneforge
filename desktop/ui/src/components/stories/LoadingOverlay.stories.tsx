import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { LoadingOverlay } from "../LoadingOverlay";

const meta = {
  title: "Building blocks/Components/LoadingOverlay",
  component: LoadingOverlay,
  args: { label: "Loading diff…" },
  parameters: {
    docs: {
      description: {
        component:
          "Dimmed overlay with a spinner and status label. It is absolutely positioned: render it inside a `relative` container that it should cover."
      }
    }
  },
  decorators: [
    (Story) => (
      <div className="relative h-48 w-[420px] overflow-hidden rounded-[var(--r-md)] bg-raised p-4 text-sm">
        <p>Underlying content stays visible but dimmed while loading.</p>
        {Story()}
      </div>
    )
  ]
} satisfies Meta<typeof LoadingOverlay>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("status")).toHaveTextContent("Loading diff…");
  }
};

export const States: Story = {
  parameters: { layout: "padded" },
  decorators: [(Story) => <div>{Story()}</div>],
  render: () => (
    <Matrix>
      <Specimen label="short label">
        <div className="relative h-32 w-[360px] overflow-hidden rounded-[var(--r-md)] bg-raised p-4 text-sm">
          Content
          <LoadingOverlay label="Loading…" />
        </div>
      </Specimen>
      <Specimen label="long label (truncated)">
        <div className="relative h-32 w-[360px] overflow-hidden rounded-[var(--r-md)] bg-raised p-4 text-sm">
          Content
          <LoadingOverlay label="Reading every changed file in the worktree, this can take a while" />
        </div>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  decorators: [(Story) => <div>{Story()}</div>],
  render: () => (
    <Card className="relative w-[420px] overflow-hidden">
      <CardHeader>
        <CardTitle>Changed files</CardTitle>
      </CardHeader>
      <CardContent className="grid h-32 gap-1 text-[13px]">
        <span>src/app.ts</span>
        <span>src/lib/format.ts</span>
        <span>README.md</span>
        <LoadingOverlay label="Loading the diff…" />
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  decorators: [(Story) => <div className="w-[1040px]">{Story()}</div>],
  render: () => (
    <ThemePair>
      <div className="relative h-32 overflow-hidden rounded-[var(--r-md)] bg-raised p-4 text-sm">
        Content
        <LoadingOverlay label="Loading diff…" />
      </div>
    </ThemePair>
  )
};
