import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { ClampedPreview } from "../ClampedPreview";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const longText = Array.from({ length: 12 }, (_, index) => `Line ${index + 1}: the agent inspected the worktree and reported its findings.`);

function Lines({ count }: { count: number }) {
  return (
    <div className="grid gap-1 py-3 text-sm">
      {longText.slice(0, count).map((line) => (
        <p key={line}>{line}</p>
      ))}
    </div>
  );
}

const meta = {
  title: "Building blocks/Components/ClampedPreview",
  component: ClampedPreview,
  args: { maxHeight: 96, moreLabel: "Show more", children: <Lines count={12} /> },
  argTypes: { maxHeight: { control: { type: "number", min: 40, max: 400 } } },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Clips tall content to `maxHeight` with a fade and a toggle to expand. The toggle only appears when the content overflows."
      }
    }
  },
  decorators: [(Story) => <div className="w-[520px]">{Story()}</div>]
} satisfies Meta<typeof ClampedPreview>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const toggle = await canvas.findByRole("button", { name: "Show more" });
    await expect(toggle).toHaveAttribute("aria-expanded", "false");
    await userEvent.click(toggle);
    await expect(canvas.getByRole("button", { name: "Show less" })).toHaveAttribute("aria-expanded", "true");
  }
};

export const States: Story = {
  render: () => (
    <Matrix>
      <Specimen label="fits (no toggle)">
        <ClampedPreview maxHeight={200} moreLabel="Show more" className="w-full">
          <Lines count={2} />
        </ClampedPreview>
      </Specimen>
      <Specimen label="clamped">
        <ClampedPreview maxHeight={96} moreLabel="Show 12 lines" className="w-full">
          <Lines count={12} />
        </ClampedPreview>
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  decorators: [(Story) => <div className="w-[1040px]">{Story()}</div>],
  render: () => (
    <ThemePair>
      <ClampedPreview maxHeight={96} moreLabel="Show more" className="w-full">
        <Lines count={12} />
      </ClampedPreview>
    </ThemePair>
  )
};
