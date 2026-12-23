import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { snapshot } from "../../../test/fixtures";
import { HomePage } from "../HomePage";
import { api, web, loaded, quiet, Seeded, openStatusFilter, laneRowCount, laneRowNames, filterByStatus, statesScenario, laneRow } from "./homeStoryData";

const meta = {
  title: "App/Home/Page",
  component: HomePage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Home: lane rows grouped by repository with a button for what needs you on each row, a status filter menu and a text filter. Stores and the host client are mocked. J / K move, Enter opens, / filters, N jumps to the next waiting lane."
      }
    }
  }
} satisfies Meta<typeof HomePage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Loaded: Story = {
  render: () => <Seeded scenario={loaded} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "Home" })).toBeVisible();
    await expect(canvas.getByText("5 lanes · 2 need you")).toBeVisible();
    await expect(canvas.queryByRole("region", { name: "Needs you" })).not.toBeInTheDocument();
    await expect(canvas.getByRole("button", { name: "1 thing needs you: Question: Keep the old coupon field or remove it?" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: /needs? you: Approval: Run the identity-provider integration tests\?/ })).toBeVisible();
    await expect(canvas.queryByRole("complementary")).not.toBeInTheDocument();
    await userEvent.click(canvas.getByRole("button", { name: /^oauth-refresh/ }));
    const panel = canvas.getByRole("complementary", { name: "Lane oauth-refresh" });
    await expect(within(panel).getByRole("button", { name: /Allow once/ })).toBeVisible();
    await expect(await within(panel).findByText(/UTC normalization fix is ready/)).toBeVisible();
  }
};

export const LoadedLight: Story = {
  ...Loaded,
  globals: { theme: "light" }
};

export const Quiet: Story = {
  render: () => <Seeded scenario={quiet} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("5 lanes · nothing needs you")).toBeVisible();
    await expect(canvasElement.querySelector("[data-lane-attention]")).not.toBeInTheDocument();
  }
};

export const QuietLight: Story = {
  ...Quiet,
  globals: { theme: "light" }
};

export const Filtered: Story = {
  render: () => <Seeded scenario={loaded} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(await canvas.findByRole("searchbox", { name: "Filter lanes" }), "docs");
    await waitFor(() => expect(canvas.getAllByRole("listitem").filter((item) => item.hasAttribute("data-lane-row"))).toHaveLength(1));
  }
};

export const NoMatch: Story = {
  render: () => <Seeded scenario={loaded} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(await canvas.findByRole("searchbox", { name: "Filter lanes" }), "billing");
    await expect(canvas.getByText("No lanes match “billing”")).toBeVisible();
  }
};

export const Empty: Story = {
  render: () => (
    <Seeded scenario={{ ...quiet, radar: { [api.id]: snapshot({ repositoryId: api.id }), [web.id]: snapshot({ repositoryId: web.id }) }, agents: [] }} />
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("No lanes yet")).toBeVisible();
  }
};

export const NoRepositories: Story = {
  render: () => <Seeded scenario={{ ...quiet, repositories: [], radar: {}, agents: [] }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("No repositories yet")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Add repository…" })).toBeVisible();
  }
};

export const NoRepositoriesLight: Story = {
  ...NoRepositories,
  globals: { theme: "light" }
};

export const Loading: Story = {
  render: () => <Seeded scenario={{ ...quiet, radar: {} }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByLabelText("Loading lanes")).toHaveAttribute("aria-busy", "true");
  }
};

export const FilterMenu: Story = {
  render: () => <Seeded scenario={loaded} width={1280} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.queryByRole("radiogroup")).not.toBeInTheDocument();
    const body = await openStatusFilter(canvasElement);
    await expect(await body.findAllByRole("menuitemcheckbox")).toHaveLength(4);
    await userEvent.click(body.getByRole("menuitemcheckbox", { name: /^Running/ }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(laneRowCount(canvasElement)).toBeLessThan(5));
    await expect(canvas.getByRole("button", { name: "Filter, 1 filter active" })).toBeVisible();
  }
};

export const FilterMenuLight: Story = { ...FilterMenu, globals: { theme: "light" } };

export const FilterMenuNarrow: Story = {
  render: () => <Seeded scenario={loaded} width={420} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const body = await openStatusFilter(canvasElement);
    await userEvent.click(await body.findByRole("menuitemcheckbox", { name: /^Needs you/ }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(laneRowCount(canvasElement)).toBe(2));
    await expect(canvas.getByRole("button", { name: "Remove filter Status: Needs you" })).toBeVisible();
  }
};

export const FilterMenuNarrowLight: Story = { ...FilterMenuNarrow, globals: { theme: "light" } };

function filteredBy(status: string, lanes: string[]): Story {
  return {
    render: () => <Seeded scenario={statesScenario} width={1280} />,
    play: async ({ canvasElement }) => {
      await filterByStatus(canvasElement, status);
      await waitFor(() => expect(laneRowNames(canvasElement)).toEqual(lanes));
      await expect(within(canvasElement).getByRole("button", { name: `Remove filter Status: ${status}` })).toBeVisible();
    }
  };
}

export const NeedsYouFilter: Story = filteredBy("Needs you", ["oauth-refresh", "checkout-redesign"]);

export const NeedsYouFilterLight: Story = { ...NeedsYouFilter, globals: { theme: "light" } };

export const RunningFilter: Story = filteredBy("Running", ["retry-policy", "docs-sync"]);

export const RunningFilterLight: Story = { ...RunningFilter, globals: { theme: "light" } };

export const ReviewFilter: Story = filteredBy("Response ready", ["schema-v2"]);

export const ReviewFilterLight: Story = { ...ReviewFilter, globals: { theme: "light" } };

export const DoneFilter: Story = filteredBy("Idle", ["image-cdn", "metrics-export", "legacy-forms"]);

export const DoneFilterLight: Story = { ...DoneFilter, globals: { theme: "light" } };

export const LaneRowStates: Story = {
  render: () => <Seeded scenario={statesScenario} width={1280} />,
  play: async ({ canvasElement }) => {
    await expect(await laneRow(canvasElement, "oauth-refresh")).toHaveTextContent("Approve a command");
    await expect(await laneRow(canvasElement, "checkout-redesign")).toHaveTextContent("Answer a question");
    await expect(await laneRow(canvasElement, "retry-policy")).toHaveTextContent("Running");
    await expect(await laneRow(canvasElement, "schema-v2")).toHaveTextContent("Response ready");
    await expect(await laneRow(canvasElement, "image-cdn")).toHaveTextContent("Failed");
    await expect(await laneRow(canvasElement, "legacy-forms")).toHaveTextContent("Deleting");
    await expect(await laneRow(canvasElement, "metrics-export")).toHaveTextContent("Idle");
    await expect(within(await laneRow(canvasElement, "retry-policy")).getByLabelText("Overlaps with oauth-refresh")).toBeVisible();
  }
};

export const LaneRowStatesLight: Story = { ...LaneRowStates, globals: { theme: "light" } };
