import type { Meta, StoryObj } from "@storybook/react-vite";
import { Card, CardContent, CardHeader } from "../card";
import { Skeleton } from "../skeleton";
import { Matrix, Specimen, ThemePair } from "./Specimen";

function LaneCardSkeleton() {
  return (
    <Card className="w-80" aria-busy="true">
      <CardHeader className="gap-2">
        <Skeleton className="h-4 w-40" />
        <Skeleton className="h-3 w-24" />
      </CardHeader>
      <CardContent className="grid gap-2">
        <Skeleton className="h-3 w-full" />
        <Skeleton className="h-3 w-5/6" />
        <Skeleton className="h-1.5 w-full" />
      </CardContent>
    </Card>
  );
}

const meta = {
  title: "Building blocks/Primitives/Skeleton",
  component: Skeleton,
  args: { className: "h-4 w-48" },
  parameters: {
    docs: {
      description: {
        component:
          "Pulsing placeholder that keeps the layout stable while a view loads. It is hidden from assistive technology; mark the loading region with `aria-busy` and give it a text status elsewhere. The pulse stops when the user prefers reduced motion."
      }
    }
  }
} satisfies Meta<typeof Skeleton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Shapes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="text lines">
        <div className="grid w-64 gap-2">
          <Skeleton className="h-3 w-full" />
          <Skeleton className="h-3 w-4/5" />
        </div>
      </Specimen>
      <Specimen label="avatar and bar">
        <Skeleton className="size-9 rounded-full" />
        <Skeleton className="h-3 w-40" />
      </Specimen>
      <Specimen label="card">
        <LaneCardSkeleton />
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <LaneCardSkeleton />
    </ThemePair>
  )
};
