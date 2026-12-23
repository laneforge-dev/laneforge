import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { loaded, longNameTasks, storyTasks, renderScenario, cancelledTask, fade, openCardMenu } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Board",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Tasks → Board view: status columns with task cards and their menus. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Board: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const progress = await canvas.findByRole("region", { name: "In progress" });
    await expect(within(progress).getByText("Fix OAuth token refresh after provider timeouts")).toBeVisible();
    await expect(within(progress).getByText("Needs you")).toBeVisible();
    await expect(within(progress).getByText("OAuth refresh")).toBeVisible();
    await expect(canvas.getByText("by Codex · OAuth refresh")).toBeVisible();
    await expect(within(canvas.getByRole("listitem", { name: /^API-12 / })).getByRole("button", { name: "More actions for API-12" })).toBeVisible();
  }
};

export const BoardLight: Story = {
  globals: { theme: "light" },
  render: () => renderScenario({})
};

export const BoardScrollCue: Story = {
  render: () => renderScenario({ tasks: loaded([...storyTasks, cancelledTask]), width: 900 }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const board = await canvas.findByRole("group", { name: "Task board" });
    await expect(await canvas.findByRole("region", { name: "Canceled" })).toBeInTheDocument();
    await waitFor(() => expect(getComputedStyle(fade(canvasElement, "after")).opacity).toBe("1"));
    await expect(getComputedStyle(fade(canvasElement, "before")).opacity).toBe("0");
    board.scrollLeft = board.scrollWidth;
    await waitFor(() => expect(getComputedStyle(fade(canvasElement, "before")).opacity).toBe("1"));
    await waitFor(() => expect(getComputedStyle(fade(canvasElement, "after")).opacity).toBe("0"));
  }
};

export const BoardScrollCueLight: Story = { ...BoardScrollCue, globals: { theme: "light" } };

export const PriorityTooltip: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const card = await canvas.findByRole("listitem", { name: /^API-14 / });
    await userEvent.hover(card.querySelector<HTMLElement>("[data-priority-hint]")!);
    const body = within(canvasElement.ownerDocument.body);
    await expect(await body.findByRole("tooltip")).toHaveTextContent("Priority: High");
  }
};

export const PriorityTooltipLight: Story = { ...PriorityTooltip, globals: { theme: "light" } };

export const BoardBesideSidebar: Story = {
  render: () => <div className="flex h-screen w-[960px]">{renderScenario({})}</div>,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const board = await canvas.findByRole("group", { name: "Task board" });
    await canvas.findByRole("region", { name: "Done" });
    for (const heading of within(board).getAllByRole("heading", { level: 3 })) {
      await expect(heading.scrollWidth).toBeLessThanOrEqual(heading.clientWidth);
    }
    await expect(board.scrollWidth).toBeLessThanOrEqual(board.clientWidth);
  }
};

export const BoardInNarrowWindow: Story = {
  render: () => <div className="flex h-screen w-[824px]">{renderScenario({})}</div>,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const board = await canvas.findByRole("group", { name: "Task board" });
    await canvas.findByRole("region", { name: "Done" });
    await expect(board.scrollWidth).toBeLessThanOrEqual(board.clientWidth);
    for (const heading of within(board).getAllByRole("heading", { level: 3 })) {
      await expect(heading.scrollWidth).toBeLessThanOrEqual(heading.clientWidth);
    }
  }
};

export const ManyTasksPerLane: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const review = await canvas.findByRole("region", { name: "Review" });
    await expect(within(review).getByRole("listitem", { name: /API-14/ })).toHaveTextContent("OAuth refresh");
    await expect(within(await canvas.findByRole("region", { name: "In progress" })).getByRole("listitem", { name: /API-12/ })).toHaveTextContent("OAuth refresh");
  }
};

export const CardMenu: Story = {
  parameters: { a11y: { config: { rules: [{ id: "aria-hidden-focus", enabled: false }] } } },
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const menu = await openCardMenu(canvasElement);
    await waitFor(() => expect(menu.getByRole("menuitem", { name: /Open lane/ })).toBeVisible());
    await expect(menu.queryByRole("menuitem", { name: /Start lane…/ })).toBeNull();
    await expect(menu.getByRole("menuitem", { name: /Move to trash/ })).toBeVisible();
  }
};

export const CardMenuLight: Story = { ...CardMenu, globals: { theme: "light" } };

export const CardMenuWithoutGitHubRemote: Story = {
  parameters: { a11y: { config: { rules: [{ id: "aria-hidden-focus", enabled: false }] } } },
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const card = await canvas.findByRole("listitem", { name: /^WEB-6 / });
    await userEvent.click(within(card).getByRole("button", { name: "More actions for WEB-6" }));
    const menu = within(await within(canvasElement.ownerDocument.body).findByRole("menu"));
    await waitFor(() => expect(menu.getByRole("menuitem", { name: /Start lane…/ })).toBeVisible());
    await expect(menu.queryByRole("menuitem", { name: /Link to GitHub issue/ })).toBeNull();
    await userEvent.keyboard("{Escape}");
    const api = await canvas.findByRole("listitem", { name: /^API-15 / });
    await userEvent.click(within(api).getByRole("button", { name: "More actions for API-15" }));
    const apiMenu = within(await within(canvasElement.ownerDocument.body).findByRole("menu"));
    await expect(await apiMenu.findByRole("menuitem", { name: /Link to GitHub issue/ })).toBeVisible();
  }
};

export const LongNames: Story = {
  render: () => renderScenario({ tasks: loaded(longNameTasks), width: 900 }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const backlog = await canvas.findByRole("region", { name: "Backlog" });
    await expect(backlog.scrollWidth).toBeLessThanOrEqual(backlog.clientWidth);
    for (const label of within(backlog).getAllByText(/label/)) {
      await expect(label.getBoundingClientRect().right).toBeLessThanOrEqual(backlog.getBoundingClientRect().right);
    }
  }
};

export const LongNamesLight: Story = { ...LongNames, globals: { theme: "light" } };
