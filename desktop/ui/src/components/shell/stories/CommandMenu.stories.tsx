import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect } from "react";
import { expect, userEvent, within } from "storybook/test";
import { CommandMenu } from "../CommandMenu";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../../state/stores";
import { lane, mainLane, repository, session, snapshot } from "../../../test/fixtures";

function apiLane(name: string) {
  return lane({ id: `lane-${name}`, repositoryId: "repo-api", name, branch: `lf/${name}`, worktreePath: `/Users/dev/lanes/${name}` });
}

function Seeded() {
  useEffect(() => {
    Element.prototype.scrollIntoView ??= () => undefined;
    repositoriesStore.set([
      repository({ id: "repo-api", name: "api-gateway", path: "/Users/dev/code/api-gateway", mainLaneId: "main-api" }),
      repository({ id: "repo-web", name: "web-app", path: "/Users/dev/code/web-app", mainLaneId: "main-web" })
    ]);
    agentsStore.set({
      "agent-oauth": session({ id: "agent-oauth", repositoryId: "repo-api", title: "Fix OAuth token refresh", cwd: "/Users/dev/lanes/oauth-refresh", laneId: "lane-oauth-refresh", status: "Running" }),
      "agent-retry": session({ id: "agent-retry", repositoryId: "repo-api", title: "Retry policy for webhooks", cwd: "/Users/dev/lanes/retry-policy", laneId: "lane-retry-policy", status: "Idle" })
    });
    radarStore.set({
      "repo-api": snapshot({
        repositoryId: "repo-api",
        lanes: [mainLane({ id: "main-api", repositoryId: "repo-api" }), apiLane("oauth-refresh"), apiLane("retry-policy"), apiLane("rate-limit-headers")]
      }),
      "repo-web": snapshot({
        repositoryId: "repo-web",
        lanes: [mainLane({ id: "main-web", repositoryId: "repo-web" }), lane({ id: "lane-dark-mode", repositoryId: "repo-web", name: "dark-mode", branch: "lf/dark-mode", worktreePath: "/Users/dev/lanes/dark-mode" })]
      })
    });
    uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
    return () => {
      uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
      repositoriesStore.set([]);
      agentsStore.set({});
      radarStore.set({});
    };
  }, []);
  return <CommandMenu />;
}

const meta = {
  title: "App/Shell/Command menu",
  component: CommandMenu,
  render: () => <Seeded />,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Command palette (⌘K) with create actions, pages, settings and help. Repositories and lanes show while searching or on the Search lanes page. Seeded with two repositories and their lanes; it opens on load."
      }
    }
  }
} satisfies Meta<typeof CommandMenu>;

export default meta;
type Story = StoryObj<typeof meta>;

const placeholder = "Type a command or search lanes and tasks";

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    const input = await body.findByPlaceholderText(placeholder);
    await expect(input).toBeVisible();
    await expect(body.getByRole("option", { name: /New lane/ })).toBeVisible();
    await expect(body.getByRole("option", { name: /^Home/ })).toBeVisible();
  }
};

export const PlaygroundLight: Story = { ...Playground, globals: { theme: "light" } };

export const LanesPage: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    await userEvent.click(await body.findByRole("option", { name: /Search lanes/ }));
    await expect(await body.findByPlaceholderText("Search lanes by name, branch, or repository")).toBeVisible();
    await expect(body.getByRole("option", { name: /oauth-refresh/ })).toBeVisible();
    await expect(body.getByRole("option", { name: /dark-mode/ })).toBeVisible();
  }
};

export const LanesPageLight: Story = { ...LanesPage, globals: { theme: "light" } };

export const Searching: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    const input = await body.findByPlaceholderText(placeholder);
    await userEvent.type(input, "api");
    await expect(input).toHaveValue("api");
    await expect(await body.findByRole("option", { name: "api-gateway" })).toBeVisible();
  }
};

export const SearchingLight: Story = { ...Searching, globals: { theme: "light" } };

export const NoResults: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    await userEvent.type(await body.findByPlaceholderText(placeholder), "kubernetes");
    await expect(await body.findByText(/kubernetes/)).toBeVisible();
    await expect(body.queryAllByRole("option")).toHaveLength(0);
  }
};

export const KeyboardNavigation: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    const input = await body.findByPlaceholderText(placeholder);
    await userEvent.click(input);
    const options = body.getAllByRole("option");
    await expect(options[0]).toHaveAttribute("data-selected", "true");
    await userEvent.keyboard("{ArrowDown}");
    await expect(options[1]).toHaveAttribute("data-selected", "true");
    await userEvent.keyboard("{Escape}");
    await expect(body.queryByPlaceholderText(placeholder)).toBeNull();
  }
};
