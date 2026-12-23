import type { Meta, StoryObj } from "@storybook/react-vite";
import { Eyebrow } from "../Eyebrow";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { Card, CardContent } from "@/components/ui/card";

const meta = {
  title: "Building blocks/Components/Eyebrow",
  component: Eyebrow,
  args: { children: "Section label" },
  parameters: {
    docs: {
      description: {
        component: "Small muted label placed above a heading or group to name the section. Accepts a `className` for spacing."
      }
    }
  }
} satisfies Meta<typeof Eyebrow>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="above heading">
        <div className="grid gap-1">
          <Eyebrow>Repositories</Eyebrow>
          <h3 className="text-lg font-semibold">Your lanes</h3>
        </div>
      </Specimen>
      <Specimen label="with className">
        <Eyebrow className="text-muted-foreground">Muted override</Eyebrow>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[360px]">
      <CardContent className="grid gap-4">
        <div className="grid gap-1">
          <Eyebrow>Needs you</Eyebrow>
          <p className="text-[13px]">Allow the agent to run the migration?</p>
        </div>
        <div className="grid gap-1">
          <Eyebrow>Commits</Eyebrow>
          <p className="text-[13px]">3 commits ahead of main</p>
        </div>
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <Eyebrow>Section label</Eyebrow>
    </ThemePair>
  )
};
