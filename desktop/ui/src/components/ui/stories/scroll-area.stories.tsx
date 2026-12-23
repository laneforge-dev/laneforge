import type { Meta, StoryObj } from "@storybook/react-vite";
import { ScrollArea } from "../scroll-area";
import { Matrix, Specimen, ThemePair } from "./Specimen";

const lanes = Array.from({ length: 24 }, (_, index) => `feature/lane-${index + 1}`);

function LaneList() {
  return (
    <ScrollArea className="h-56 w-64 rounded-[var(--r-md)] border border-line" aria-label="Lanes">
      <ul className="grid gap-px p-2 text-[13px]">
        {lanes.map((lane) => (
          <li key={lane} className="rounded-sm px-2 py-1.5 hover:bg-raised">
            {lane}
          </li>
        ))}
      </ul>
    </ScrollArea>
  );
}

const meta = {
  title: "Building blocks/Primitives/ScrollArea",
  component: ScrollArea,
  parameters: {
    docs: {
      description: {
        component:
          "Scroll container with a slim neutral scrollbar that stays identical on macOS and Windows. The viewport is focusable so keyboard users can scroll it. Prefer native `overflow` for full-page scrolling; use this for panels, lists and menus with a fixed height."
      }
    }
  },
  render: () => <LaneList />
} satisfies Meta<typeof ScrollArea>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Horizontal: Story = {
  render: () => (
    <Matrix>
      <Specimen label="wide content">
        <ScrollArea className="w-64 rounded-[var(--r-md)] border border-line">
          <div className="flex w-[640px] gap-3 p-3 text-[13px]">
            {lanes.slice(0, 6).map((lane) => (
              <span key={lane} className="rounded-sm bg-raised px-2 py-1">
                {lane}
              </span>
            ))}
          </div>
        </ScrollArea>
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <LaneList />
    </ThemePair>
  )
};
