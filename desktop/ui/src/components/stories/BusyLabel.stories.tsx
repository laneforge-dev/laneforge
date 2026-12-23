import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { BusyLabel } from "../BusyLabel";

const meta = {
  title: "Building blocks/Components/BusyLabel",
  component: BusyLabel,
  args: { label: "Loading spend…" },
  parameters: {
    docs: {
      description: {
        component:
          "Inline spinner with a text label for work that is running. Without `label` it reads the translated default. Set `announce` to expose it as a polite status region; leave it off when an ancestor is already a live region. The spinner stops for reduced motion."
      }
    }
  }
} satisfies Meta<typeof BusyLabel>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="default text">
        <BusyLabel />
      </Specimen>
      <Specimen label="custom text">
        <BusyLabel label="Opening the diff editor…" />
      </Specimen>
      <Specimen label="announced">
        <BusyLabel announce label="Saving settings…" />
      </Specimen>
    </Matrix>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("status")).toHaveTextContent("Saving settings…");
  }
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <BusyLabel label="Loading spend…" />
    </ThemePair>
  )
};
