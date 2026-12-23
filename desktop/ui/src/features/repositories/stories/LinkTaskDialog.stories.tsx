import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { ApiClient } from "../../../api/apiClient";
import type { TaskContract } from "../../../api/types/tasks";
import { task } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { hostStore } from "../../../state/stores";
import { LinkTaskDialog } from "../lanes/LinkTaskDialog";

const tasks: TaskContract[] = [
  task({ id: "task-12", repositoryId: "repo-api", number: 12, key: "API-12", title: "Fix OAuth token refresh after provider timeouts", status: "in-progress", laneIds: ["lane-oauth-refresh"] }),
  task({ id: "task-14", repositoryId: "repo-api", number: 14, key: "API-14", title: "Retry webhooks with exponential backoff", status: "todo" }),
  task({ id: "task-15", repositoryId: "repo-api", number: 15, key: "API-15", title: "Document the rate limit headers", status: "backlog" })
];

const oauthLane = { repositoryId: "repo-api", id: "lane-oauth-refresh", label: "oauth-refresh" };

function Seeded({ items }: { items: TaskContract[] }) {
  useState(() => {
    hostStore.set({ kind: "connected", client: { getTasks: async () => items } as unknown as ApiClient, streamConnected: true });
    tasksStore.set({ ...initialTasksState, loaded: true, byId: Object.fromEntries(items.map((entry) => [entry.id, entry])) });
  });
  useEffect(
    () => () => {
      hostStore.set({ kind: "starting" });
      tasksStore.set(initialTasksState);
    },
    []
  );
  return <LinkTaskDialog lane={oauthLane} onClose={() => undefined} />;
}

const meta = {
  title: "App/Repositories/Dialogs/Link task",
  component: LinkTaskDialog,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Link a task dialog from the lane row menu. Pressed rows are tasks already linked to the lane; a click links or unlinks. Stores and the host client are mocked."
      }
    }
  },
  args: { lane: oauthLane, onClose: () => undefined },
  render: () => <Seeded items={tasks} />
} satisfies Meta<typeof LinkTaskDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

function dialog(canvasElement: HTMLElement) {
  return within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Link a task to oauth-refresh" });
}

export const LinkTask: Story = {
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement));
    const list = within(view.getByRole("list", { name: "Tasks" }));
    await expect(list.getByRole("button", { name: /API-12/ })).toHaveAttribute("aria-pressed", "true");
    await expect(list.getByRole("button", { name: /API-14/ })).toHaveAttribute("aria-pressed", "false");
    await expect(view.getByRole("button", { name: "Done" })).toBeVisible();
  }
};

export const LinkTaskLight: Story = { ...LinkTask, globals: { theme: "light" } };

export const LinkTaskNoMatch: Story = {
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement));
    await userEvent.type(view.getByRole("textbox", { name: "Search tasks" }), "billing");
    await waitFor(() => expect(view.getByText("No tasks match your search.")).toBeVisible());
  }
};
