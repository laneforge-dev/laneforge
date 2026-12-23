import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent } from "@/components/ui/card";
import { Collapsible, CollapsibleContent } from "@/components/ui/collapsible";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { RepoGroupToggle } from "../RepoGroupToggle";

const lanes = ["fix-login-redirect", "refactor-session-store", "update-docs"];

function Group({
  initialOpen = true,
  band = false,
  name = "laneforge",
  meta = "3 lanes",
  badge
}: {
  initialOpen?: boolean;
  band?: boolean;
  name?: string;
  meta?: string;
  badge?: string;
}) {
  const [open, setOpen] = useState(initialOpen);
  return (
    <Collapsible open={open} onOpenChange={setOpen} className="grid gap-2">
      <RepoGroupToggle name={name} meta={meta} band={band}>
        {badge && <Badge className="ml-1">{badge}</Badge>}
      </RepoGroupToggle>
      <CollapsibleContent className="grid gap-1 pl-8 text-[13px]">
        {lanes.map((lane) => (
          <span key={lane} className="min-h-7 content-center">
            {lane}
          </span>
        ))}
      </CollapsibleContent>
    </Collapsible>
  );
}

const meta = {
  title: "Building blocks/Components/Lanes/RepoGroupToggle",
  component: RepoGroupToggle,
  args: { name: "laneforge", meta: "3 lanes", band: false },
  argTypes: { band: { control: "boolean" } },
  parameters: {
    docs: {
      description: {
        component:
          "Trigger for a collapsible repository group. Render it inside a `Collapsible` and put the group content in a `CollapsibleContent`, so it opens with the shared animation. Children render at the end of the row, for example a badge."
      }
    }
  }
} satisfies Meta<typeof RepoGroupToggle>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  render: (args) => (
    <div className="w-80">
      <Group name={args.name} meta={args.meta as string} band={args.band} />
    </div>
  )
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="expanded">
        <div className="w-72">
          <Group />
        </div>
      </Specimen>
      <Specimen label="collapsed">
        <div className="w-72">
          <Group initialOpen={false} />
        </div>
      </Specimen>
      <Specimen label="with badge">
        <div className="w-72">
          <Group badge="2 need you" />
        </div>
      </Specimen>
      <Specimen label="band">
        <div className="w-72">
          <Group band />
        </div>
      </Specimen>
      <Specimen label="long name">
        <div className="w-56">
          <Group name="a-very-long-repository-name-that-needs-truncating" />
        </div>
      </Specimen>
    </Matrix>
  )
};

export const Interactive: Story = {
  render: () => (
    <div className="w-80">
      <Group />
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const toggle = canvas.getByRole("button", { name: /laneforge/ });
    await expect(toggle).toHaveAttribute("aria-expanded", "true");
    await userEvent.click(toggle);
    await expect(toggle).toHaveAttribute("aria-expanded", "false");
    await waitFor(() => expect(canvas.queryByText("update-docs")).toBeNull());
    await userEvent.click(toggle);
    await waitFor(() => expect(canvas.getByText("update-docs")).toBeVisible());
  }
};

export const Composition: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Card className="w-[400px]">
      <CardContent className="grid gap-4">
        <Group name="laneforge" meta="3 lanes" badge="2 need you" />
        <Group name="website" meta="1 lane" initialOpen={false} />
      </CardContent>
    </Card>
  )
};

export const Themes: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <ThemePair>
      <div className="w-72">
        <Group />
      </div>
    </ThemePair>
  )
};
