import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { FolderGit2, Search } from "lucide-react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { paneHiddenStore } from "../../../state/sidebar";
import { focusPaneSearch, usePane } from "../paneContext";
import { PaneStrip, PaneStripButton, PaneStripSeparator } from "../PaneStrip";
import { StatusDot } from "../../StatusDot";
import { SearchField } from "../../SearchField";
import { Page } from "../Page";
import { Topbar } from "../Topbar";
import { TreeGroup } from "../TreeGroup";
import { TwoPanePage } from "../TwoPanePage";
import { TreeRow } from "../TreeRow";

function ExampleStrip({ selected, onSelect }: { selected: string; onSelect: (name: string) => void }) {
  const { expand } = usePane();
  return (
    <PaneStrip label="Repositories, collapsed">
      <PaneStripButton label="Search" icon={<Search aria-hidden="true" />} onClick={() => expand(focusPaneSearch)} />
      <PaneStripSeparator />
      {["lf/login", "lf/retries"].map((name) => (
        <PaneStripButton key={name} label={name} icon={<FolderGit2 aria-hidden="true" />} current={selected === name ? "page" : undefined} onClick={() => onSelect(name)} />
      ))}
    </PaneStrip>
  );
}

function Example() {
  const [query, setQuery] = useState("");
  const [selected, setSelected] = useState("lf/login");
  return (
    <div className="h-[520px] bg-bg">
      <TwoPanePage
        label="Repositories"
        scrollKey="story"
        header={<SearchField value={query} onChange={setQuery} className="w-full" />}
        strip={<ExampleStrip selected={selected} onSelect={setSelected} />}
        tree={
          <TreeGroup label="api" count={2} countDescription="lanes" expanded onToggle={() => undefined}>
            {["lf/login", "lf/retries"].filter((name) => name.includes(query)).map((name) => (
              <TreeRow key={name} label={name} active={selected === name} leading={<StatusDot compact tone="idle" />} onSelect={() => setSelected(name)} />
            ))}
          </TreeGroup>
        }
      >
        <Topbar title={selected} subtitle="api" />
        <Page className="text-muted-foreground">Details of {selected}.</Page>
      </TwoPanePage>
    </div>
  );
}

const meta = {
  title: "App/Shell/Layouts/Two-pane page",
  component: TwoPanePage,
  args: { label: "Repositories", scrollKey: "story", tree: null, children: null },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Tree on the left, content on the right. The tree is a labelled navigation landmark with sidebar keyboard handling and keeps its scroll position per `scrollKey`. `header` and `footer` pin content above and below the tree. The topbar toggles between the tree and `strip`, a 44px icon strip that stays visible when the tree is collapsed; width and content fade with the slow motion token (260ms) like the main rail. The collapsed tree is inert. Strip items call `usePane().expand(reveal)` to open the tree and then focus or scroll inside it. Below 1000px the strip stays and the tree opens as an overlay that Escape closes."
      }
    }
  },
  render: () => <Example />
} satisfies Meta<typeof TwoPanePage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Collapsed: Story = {
  beforeEach: () => paneHiddenStore.set(true),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();
    await expect(canvas.getByRole("button", { name: "lf/login" })).toHaveAttribute("aria-current", "page");

    await userEvent.click(canvas.getByRole("button", { name: "lf/retries" }));
    await expect(canvas.getByRole("button", { name: "lf/retries" })).toHaveAttribute("aria-current", "page");
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();

    await userEvent.click(canvas.getByRole("button", { name: "Search" }));
    await expect(await canvas.findByRole("navigation", { name: "Repositories" })).toBeInTheDocument();
    await expect(canvas.getByRole("textbox")).toHaveFocus();
  }
};

export const CollapsedLight: Story = { ...Collapsed, globals: { theme: "light" } };

export const NarrowWindow: Story = {
  parameters: { narrowWindow: true },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();
    await expect(canvas.getByRole("group", { name: "Repositories, collapsed" })).toBeVisible();

    await userEvent.click(canvas.getByRole("button", { name: "Expand page sidebar" }));
    const nav = canvas.getByRole("navigation", { name: "Repositories" });
    await waitFor(() => expect(nav).toBeVisible());
    await expect(canvas.getByRole("button", { name: "Collapse page sidebar" })).toHaveAttribute("aria-expanded", "true");
    const aside = nav.closest("aside")!;
    const content = aside.nextElementSibling!.getBoundingClientRect();
    await waitFor(() => expect(nav.getBoundingClientRect().right).toBeGreaterThan(content.left + 100));
    await expect(nav.getBoundingClientRect().top).toBeGreaterThanOrEqual(content.top);

    await userEvent.keyboard("{Escape}");
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();
    await expect(canvas.getByRole("group", { name: "Repositories, collapsed" })).toBeVisible();
  }
};
