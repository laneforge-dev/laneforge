import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { StatusDot } from "../../StatusDot";
import { TreeGroup } from "../TreeGroup";
import { TreeRow } from "../TreeRow";

function Tree({ selectable = false }: { selectable?: boolean }) {
  const [expanded, setExpanded] = useState(true);
  const [selected, setSelected] = useState("lf/login");
  return (
    <nav aria-label="Lanes" className="grid w-60 gap-0.5 rounded-[var(--r-md)] border border-line bg-surface p-2.5">
      <TreeGroup
        label="api"
        count={3}
        countDescription="lanes"
        highlighted
        expanded={expanded}
        onToggle={() => setExpanded((current) => !current)}
        active={selectable && selected === "api"}
        onSelect={selectable ? () => setSelected("api") : undefined}
        menuItems={[{ label: "Remove repository", onSelect: () => undefined, destructive: true }]}
      >
        {["lf/login", "lf/retries", "lf/docs"].map((name, index) => (
          <TreeRow
            key={name}
            label={name}
            active={selected === name}
            muted={index === 2}
            leading={<StatusDot compact tone={index === 0 ? "live" : "idle"} />}
            trailing={index === 0 ? <span className="text-[11px]">2</span> : undefined}
            onSelect={() => setSelected(name)}
          />
        ))}
      </TreeGroup>
    </nav>
  );
}

const meta = {
  title: "App/Shell/Layouts/Tree group",
  component: TreeGroup,
  args: { label: "api", count: 3, countDescription: "lanes", expanded: true, onToggle: () => undefined, children: null },
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Collapsible group of tree rows used in repository and lane trees. The header toggles with a Collapsible reveal; with `onSelect` the header selects and a separate chevron toggles. ArrowRight and ArrowLeft expand and collapse, ArrowUp and ArrowDown move between rows. Right click or the context-menu key opens `menuItems`."
      }
    }
  },
  render: () => <Tree />
} satisfies Meta<typeof TreeGroup>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const header = canvas.getByRole("button", { name: /api/ });
    await expect(header).toHaveAttribute("aria-expanded", "true");
    await userEvent.click(header);
    await expect(header).toHaveAttribute("aria-expanded", "false");
    await userEvent.click(header);
    await expect(canvas.getByRole("button", { name: /lf\/login/ })).toHaveAttribute("aria-current", "page");
  }
};

export const SelectableHeader: Story = {
  render: () => <Tree selectable />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "Collapse api" }));
    await expect(canvas.getByRole("button", { name: "Expand api" })).toHaveAttribute("aria-expanded", "false");
  }
};
