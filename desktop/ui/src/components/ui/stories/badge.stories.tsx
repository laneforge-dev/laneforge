import type { Meta, StoryObj } from "@storybook/react-vite";
import { Check, GitBranch, Loader2 } from "lucide-react";
import { Badge } from "../badge";
import { Button } from "../button";
import { Card, CardAction, CardDescription, CardHeader, CardTitle } from "../card";
import { Separator } from "../separator";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const variants = ["default", "good", "destructive", "secondary", "outline", "ghost"] as const;

const meta = {
  title: "Building blocks/Primitives/Badge",
  component: Badge,
  args: { children: "Ready" },
  argTypes: {
    variant: { control: "select", options: variants }
  },
  parameters: {
    docs: {
      description: {
        component:
          "Compact status label. Use `good` for healthy states, `destructive` for warnings and failures, and `outline` or `secondary` for neutral metadata."
      }
    }
  }
} satisfies Meta<typeof Badge>;

export default meta;
type Story = StoryObj<typeof meta>;

function LaneRow({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="flex items-center gap-3 px-4 py-2.5 text-[13px]">
      <span className="flex-1 truncate">{title}</span>
      {children}
    </div>
  );
}

function LaneList({ children }: { children: React.ReactNode }) {
  return (
    <Card className="w-[400px]">
      <CardHeader>
        <CardTitle>Lanes</CardTitle>
        <CardDescription>laneforge-dev/laneforge</CardDescription>
      </CardHeader>
      <Separator />
      {children}
    </Card>
  );
}

export const Playground: Story = {
  parameters: { layout: "centered" },
  render: (args) => (
    <Card className="w-[400px]">
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          Fix login redirect
          <Badge {...args} />
        </CardTitle>
        <CardDescription>Worktree feature/fix-login</CardDescription>
        <CardAction>
          <Button variant="outline" size="xs">
            Open
          </Button>
        </CardAction>
      </CardHeader>
    </Card>
  )
};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="variants">
        {variants.map((variant) => (
          <Badge key={variant} variant={variant}>
            {variant}
          </Badge>
        ))}
      </Specimen>
      <Specimen label="with icon">
        {variants.map((variant) => (
          <Badge key={variant} variant={variant}>
            <Check />
            {variant}
          </Badge>
        ))}
      </Specimen>
      <Specimen label="in list rows">
        <LaneList>
          {variants.map((variant, index) => (
            <div key={variant}>
              {index > 0 && <Separator />}
              <LaneRow title={`Lane ${index + 1}`}>
                <Badge variant={variant}>{variant}</Badge>
              </LaneRow>
            </div>
          ))}
        </LaneList>
      </Specimen>
    </Matrix>
  )
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="default">
        <Badge>Default</Badge>
      </Specimen>
      <Specimen label="loading">
        <Badge variant="secondary">
          <Loader2 className="animate-spin" />
          Loading
        </Badge>
      </Specimen>
      <Specimen label="disabled">
        <Badge variant="outline" aria-disabled="true" className="opacity-50">
          Disabled
        </Badge>
      </Specimen>
      <Specimen label="invalid">
        <Badge variant="destructive" aria-invalid="true">
          Invalid
        </Badge>
      </Specimen>
    </Matrix>
  )
};

export const Composition: Story = {
  parameters: { layout: "centered" },
  render: () => (
    <LaneList>
      <LaneRow title="Fix login redirect">
        <Badge variant="outline">
          <GitBranch />
          feature/fix-login
        </Badge>
        <Badge variant="good">Ready</Badge>
      </LaneRow>
      <Separator />
      <LaneRow title="Storybook primitives">
        <Badge variant="secondary">
          <Loader2 className="animate-spin" />
          Running
        </Badge>
      </LaneRow>
      <Separator />
      <LaneRow title="Stale refresh">
        <Badge variant="destructive">Failed</Badge>
        <Button variant="ghost" size="xs">
          Retry
        </Button>
      </LaneRow>
    </LaneList>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="flex flex-wrap items-center gap-3">
        {variants.map((variant) => (
          <Badge key={variant} variant={variant}>
            {variant}
          </Badge>
        ))}
      </div>
    </ThemePair>
  )
};
