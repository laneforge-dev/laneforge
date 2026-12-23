import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, fn, userEvent, within } from "storybook/test";
import { Callout } from "../Callout";
import { Button } from "@/components/ui/button";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/Callout",
  component: Callout,
  args: {
    tone: "neutral",
    title: "Lanes share files",
    children: "oauth-refresh and retry-policy both change src/http/client.ts. Merge one first to keep the other clean.",
    className: "w-[480px]"
  },
  argTypes: { tone: { control: "inline-radio", options: ["neutral", "warning", "error"] } },
  parameters: {
    docs: {
      description: {
        component:
          "Inline notice inside a page or dialog. `tone` picks the icon: neutral info, warning or error. An optional `action` sits at the right edge, and `title` and the body both wrap."
      }
    }
  }
} satisfies Meta<typeof Callout>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Tones: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="neutral">
        <Callout className="w-[480px]" title="Repository state is local">
          Laneforge never uploads your code.
        </Callout>
      </Specimen>
      <Specimen label="warning">
        <Callout className="w-[480px]" tone="warning" title="main moved ahead">
          This lane is 3 commits behind main. Update it before you merge.
        </Callout>
      </Specimen>
      <Specimen label="error">
        <Callout className="w-[480px]" tone="error" title="Git could not be found">
          Install Git 2.40.0 or newer, then check again.
        </Callout>
      </Specimen>
      <Specimen label="title only">
        <Callout className="w-[480px]" title="No conflicts between your lanes" />
      </Specimen>
    </Matrix>
  )
};

const reinstall = fn();

export const WithAction: Story = {
  render: () => (
    <Callout
      className="w-[480px]"
      tone="warning"
      title="Codex plugin is outdated"
      action={
        <Button size="sm" variant="outline" onClick={reinstall}>
          Reinstall plugin
        </Button>
      }
    >
      Installed 0.4.0, expected 0.5.0.
    </Callout>
  ),
  play: async ({ canvasElement }) => {
    reinstall.mockClear();
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "Reinstall plugin" }));
    await expect(reinstall).toHaveBeenCalledOnce();
  }
};

export const WithActionLight: Story = { ...WithAction, globals: { theme: "light" } };

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="grid w-[360px] gap-2">
        <Callout title="Lanes share files">Merge one first.</Callout>
        <Callout tone="warning" title="main moved ahead">
          3 commits behind.
        </Callout>
        <Callout tone="error" title="Git could not be found" />
      </div>
    </ThemePair>
  )
};
