import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { ChevronDown } from "lucide-react";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuCheckboxItem, DropdownMenuContent, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { ClearFiltersButton } from "../ClearFiltersButton";
import { FilterMenuFooter } from "../FilterMenuFooter";

const priorities = ["Urgent", "High", "Medium", "Low"];

function PriorityFilter({ initial = [] }: { initial?: string[] }) {
  const [chosen, setChosen] = useState(initial);
  return (
    <div className="flex items-center gap-1.5">
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button size="sm" variant={chosen.length > 0 ? "selected" : "ghost"}>
            {chosen.length > 0 ? `${chosen.length} priorities` : "Priority"}
            <ChevronDown className="size-3" />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start" className="w-48">
          {priorities.map((priority) => (
            <DropdownMenuCheckboxItem
              key={priority}
              checked={chosen.includes(priority)}
              onSelect={(event) => event.preventDefault()}
              onCheckedChange={(checked) => setChosen(checked === true ? [...chosen, priority] : chosen.filter((value) => value !== priority))}
            >
              {priority}
            </DropdownMenuCheckboxItem>
          ))}
          <FilterMenuFooter active={chosen.length > 0} onClear={() => setChosen([])} />
        </DropdownMenuContent>
      </DropdownMenu>
      <ClearFiltersButton count={chosen.length} onClear={() => setChosen([])} />
    </div>
  );
}

const meta = {
  title: "Building blocks/Components/Filters/FilterControls",
  component: ClearFiltersButton,
  args: { count: 2, onClear: () => {} },
  parameters: {
    docs: {
      description: {
        component:
          "Shared filter controls. `FilterMenuFooter` closes every filter menu with a separator and a Clear filter item for that category; `ClearFiltersButton` ends each filter bar and resets every category. Both stay visible and turn disabled when nothing is set."
      }
    }
  }
} satisfies Meta<typeof ClearFiltersButton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="nothing set">
        <PriorityFilter />
      </Specimen>
      <Specimen label="two set">
        <PriorityFilter initial={["Urgent", "High"]} />
      </Specimen>
    </Matrix>
  )
};

export const ClearsOneCategory: Story = {
  parameters: { layout: "padded" },
  render: () => <PriorityFilter initial={["High"]} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click(canvas.getByRole("button", { name: "1 priorities" }));
    await userEvent.click(await page.findByRole("menuitem", { name: "Clear filter" }));
    await expect(await canvas.findByRole("button", { name: "Priority" })).toBeVisible();
    await expect(await canvas.findByRole("button", { name: "Clear filters" })).toHaveAttribute("aria-disabled", "true");
  }
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="grid gap-3">
        <PriorityFilter />
        <PriorityFilter initial={["Urgent"]} />
      </div>
    </ThemePair>
  )
};
