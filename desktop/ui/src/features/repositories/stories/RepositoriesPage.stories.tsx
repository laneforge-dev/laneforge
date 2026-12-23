import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { PendingInput } from "../../../api/types/pendingInputs";
import { paneHiddenStore } from "../../../state/sidebar";
import { lane, repository, snapshot } from "../../../test/fixtures";
import { RepositoriesPage } from "../RepositoriesPage";
import { api, loadedScenario, oauthRun, SeededRepositories, type RepositoryScenario } from "./repositoryStoryData";

const web = repository({ id: "repo-web", name: "web-dashboard", path: "/Users/dev/code/web-dashboard", mainLaneId: "main-web" });

const stripScenario: RepositoryScenario = {
  ...loadedScenario,
  repositories: [api, web],
  radar: {
    ...loadedScenario.radar,
    [web.id]: snapshot({
      repositoryId: web.id,
      lanes: [lane({ id: "main-web", repositoryId: web.id, name: "main", branch: "main", kind: "Main", worktreePath: web.path, changedFiles: [] })]
    })
  },
  pendingInputs: [{ id: "input-oauth", sessionId: oauthRun.id, kind: "Approval", createdAt: new Date().toISOString() } as PendingInput]
};

const overviewScenario: RepositoryScenario = { ...stripScenario, hash: "#/repositories" };

const meta = {
  title: "App/Repositories/Page",
  component: RepositoriesPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Repositories page from the rail: the repository tree on the left (expanded, collapsed to a strip, or as an overlay in a narrow window) and every repository's lanes when none is selected. Stores and the host client are mocked."
      }
    }
  },
  args: { route: { name: "repositories", repositoryId: null } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Overview: Story = {
  render: () => <SeededRepositories scenario={overviewScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const tree = await canvas.findByRole("navigation", { name: "Repositories" });
    await expect(within(tree).getAllByText("api-gateway")[0]).toBeVisible();
    await expect(within(tree).getAllByText("web-dashboard")[0]).toBeVisible();
    await expect(await canvas.findByRole("heading", { name: "Repositories" })).toBeVisible();
    await expect(canvas.queryByRole("tab", { name: /^Lanes/ })).toBeNull();
  }
};

export const OverviewLight: Story = { ...Overview, globals: { theme: "light" } };

export const Collapsed: Story = {
  beforeEach: () => paneHiddenStore.set(true),
  render: () => <SeededRepositories scenario={stripScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = within(await canvas.findByRole("group", { name: "Repositories, collapsed" }));
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();
    const gateway = await strip.findByRole("button", { name: "api-gateway · 3 lanes · 1 needs you" });
    await expect(gateway).toHaveAttribute("aria-current", "true");
    await expect(gateway.querySelector("[data-initials]")).toHaveAttribute("data-initials", "AG");
    await expect(gateway.querySelector("[data-slot=strip-badge]")).not.toBeNull();
    const dashboard = strip.getByRole("button", { name: "web-dashboard · 0 lanes" });
    await expect(dashboard.querySelector("[data-slot=strip-badge]")).toBeNull();
    await expect(strip.getByRole("button", { name: "Add repository…" })).toBeVisible();
  }
};

export const CollapsedLight: Story = { ...Collapsed, globals: { theme: "light" } };

export const CollapsedReveal: Story = {
  beforeEach: () => paneHiddenStore.set(true),
  render: () => <SeededRepositories scenario={stripScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = within(await canvas.findByRole("group", { name: "Repositories, collapsed" }));
    await userEvent.click(await strip.findByRole("button", { name: "web-dashboard · 0 lanes" }));
    const body = within(canvasElement.ownerDocument.body);
    await waitFor(() => expect(body.getByRole("menuitem", { name: "web-dashboard" })).toBeVisible());
    await expect(body.getByText("No lanes yet")).toBeVisible();
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();
    await userEvent.keyboard("{Escape}");
  }
};

export const CollapsedFilter: Story = {
  beforeEach: () => paneHiddenStore.set(true),
  render: () => <SeededRepositories scenario={stripScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = within(await canvas.findByRole("group", { name: "Repositories, collapsed" }));
    await userEvent.click(strip.getByRole("button", { name: "Filter lanes" }));
    const body = within(canvasElement.ownerDocument.body);
    const item = await body.findByRole("menuitemcheckbox", { name: "Show archived" });
    await waitFor(() => expect(item).toBeVisible());
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(body.queryByRole("menu")).not.toBeInTheDocument());
    await expect(canvas.getByRole("button", { name: "Filter lanes" })).toHaveFocus();
  }
};

export const NarrowOverlay: Story = {
  parameters: { narrowWindow: true },
  render: () => <SeededRepositories scenario={stripScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = within(await canvas.findByRole("group", { name: "Repositories, collapsed" }));
    await userEvent.click(await strip.findByRole("button", { name: "Search repositories and lanes" }));
    const body = within(canvasElement.ownerDocument.body);
    await waitFor(() => expect(body.getByRole("combobox", { name: "Search repositories and lanes" })).toHaveFocus());
    await expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(body.queryByRole("combobox", { name: "Search repositories and lanes" })).not.toBeInTheDocument());
  }
};

export const NarrowOverlayLight: Story = { ...NarrowOverlay, globals: { theme: "light" } };
