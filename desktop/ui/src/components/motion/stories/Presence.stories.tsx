import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { Presence, PresenceList, type PresenceVariant } from "@/components/motion";
import { Button } from "@/components/ui/button";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const variants: PresenceVariant[] = ["fade", "rise", "panel", "pop"];

function Toggle({ variant }: { variant: PresenceVariant }) {
  const [present, setPresent] = useState(true);
  return (
    <div className="grid w-[240px] gap-2 text-[13px]">
      <Button size="sm" variant="outline" aria-pressed={present} onClick={() => setPresent((value) => !value)}>
        Toggle {variant}
      </Button>
      <div className="h-10">
        <Presence present={present} variant={variant} className="rounded-md bg-raised px-3 py-2">
          Waiting for approval
        </Presence>
      </div>
    </div>
  );
}

interface Request {
  id: string;
  title: string;
}

const requests: Request[] = [
  { id: "r1", title: "Run the identity-provider integration tests?" },
  { id: "r2", title: "Edit src/http/retry.ts?" },
  { id: "r3", title: "Keep the old coupon field or remove it?" }
];

function Requests() {
  const [items, setItems] = useState(requests);
  return (
    <div className="grid w-[420px] gap-2 text-[13px]">
      <ul aria-label="Needs you" className="m-0 grid list-none gap-1.5 p-0">
        <PresenceList items={items} keyOf={(item) => item.id} as="li" variant="panel" itemClassName="flex items-center justify-between gap-2 rounded-md bg-raised px-3 py-2">
          {(item) => (
            <>
              <span className="min-w-0 truncate">{item.title}</span>
              <Button size="xs" variant="ghost" onClick={() => setItems((current) => current.filter((candidate) => candidate.id !== item.id))}>
                Answer
              </Button>
            </>
          )}
        </PresenceList>
      </ul>
      <Button size="sm" variant="outline" disabled={items.length === requests.length} onClick={() => setItems(requests)}>
        Restore requests
      </Button>
    </div>
  );
}

const meta = {
  title: "Building blocks/Motion/Presence",
  component: Presence,
  args: { present: true, variant: "fade", children: "Waiting for approval" },
  argTypes: { variant: { control: "inline-radio", options: variants } },
  parameters: {
    docs: {
      description: {
        component:
          "`Presence` keeps its child mounted while it plays the exit animation, so it can leave instead of vanishing. Leaving content is `inert` and `aria-hidden`. `PresenceList` does the same per item for lists keyed by `keyOf`. Variants: fade, rise, panel and pop; reduced motion skips the animation."
      }
    }
  }
} satisfies Meta<typeof Presence>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      {variants.map((variant) => (
        <Specimen key={variant} label={variant}>
          <Toggle variant={variant} />
        </Specimen>
      ))}
    </Matrix>
  )
};

export const EnterAndLeave: Story = {
  render: () => <Toggle variant="rise" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByText("Waiting for approval")).toBeVisible();
    await userEvent.click(canvas.getByRole("button", { name: "Toggle rise" }));
    await waitFor(() => expect(canvas.queryByText("Waiting for approval")).toBeNull());
    await userEvent.click(canvas.getByRole("button", { name: "Toggle rise" }));
    await expect(await canvas.findByText("Waiting for approval")).toBeVisible();
  }
};

export const EnterAndLeaveLight: Story = { ...EnterAndLeave, globals: { theme: "light" } };

export const List: Story = {
  render: () => <Requests />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const list = within(canvas.getByRole("list", { name: "Needs you" }));
    await userEvent.click(list.getAllByRole("button", { name: "Answer" })[1]);
    await waitFor(() => expect(canvas.queryByText("Edit src/http/retry.ts?")).toBeNull());
    await expect(list.getAllByRole("listitem")).toHaveLength(2);
    await userEvent.click(canvas.getByRole("button", { name: "Restore requests" }));
    await expect(await canvas.findByText("Edit src/http/retry.ts?")).toBeVisible();
  }
};

export const ListLight: Story = { ...List, globals: { theme: "light" } };

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <Requests />
    </ThemePair>
  )
};
