import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { loaded, archivedTasks, renderScenario, sameLine } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Page",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Tasks page frame: filter bar, loading, error and empty states. Stores and the host client are mocked, so nothing touches the network."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Empty: Story = {
  render: () => renderScenario({ tasks: loaded([]) }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("No tasks yet")).toBeVisible();
    await expect(canvas.getAllByRole("button", { name: "New task" })).toHaveLength(2);
    await expect(canvas.queryByRole("button", { name: "Open archive" })).toBeNull();
  }
};

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const Loading: Story = {
  render: () => renderScenario({ tasks: { loading: true, loaded: false } }),
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByLabelText("Loading tasks…")).toBeVisible();
  }
};

export const LoadingLight: Story = { ...Loading, globals: { theme: "light" } };

export const LoadError: Story = {
  render: () => renderScenario({ tasks: { loaded: false, error: "Host unavailable" } }),
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("alert")).toHaveTextContent("Host unavailable");
  }
};

export const NoRepositories: Story = {
  render: () => renderScenario({ repositories: [], tasks: loaded([]) }),
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("No repositories yet")).toBeVisible();
  }
};

export const NoOpenTasks: Story = {
  render: () => renderScenario({ tasks: loaded([]), archived: archivedTasks }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("No open tasks")).toBeVisible();
    await userEvent.click(canvas.getByRole("button", { name: "Open archive" }));
    await waitFor(() => expect(window.location.hash).toContain("archive"));
  }
};

export const Filtered: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.type(await canvas.findByRole("textbox", { name: "Search tasks" }), "no such task");
    await expect(await canvas.findByText("No tasks match the filter")).toBeVisible();
  }
};

export const ClearFilters: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    const clear = await canvas.findByRole("button", { name: "Clear filters" });
    await expect(clear).toHaveAttribute("aria-disabled", "true");
    await userEvent.click(canvas.getByRole("button", { name: "Labels" }));
    await userEvent.click(await page.findByRole("menuitemcheckbox", { name: "auth" }));
    await expect(page.getByRole("menuitem", { name: "Clear filter" })).not.toHaveAttribute("aria-disabled");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(page.queryByRole("menu")).not.toBeInTheDocument());
    await userEvent.click(canvas.getByRole("button", { name: "Priority" }));
    await userEvent.click(await page.findByRole("menuitemcheckbox", { name: /Urgent$/ }));
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(page.queryByRole("menu")).not.toBeInTheDocument());
    await expect(clear).not.toHaveAttribute("aria-disabled");
    await userEvent.click(clear);
    await expect(await canvas.findByRole("button", { name: "Labels" })).toBeVisible();
    await expect(await canvas.findByRole("button", { name: "Priority" })).toBeVisible();
    await expect(clear).toHaveAttribute("aria-disabled", "true");
  }
};

export const ClearFiltersLight: Story = { ...ClearFilters, globals: { theme: "light" } };

export const PriorityFilterValue: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click(await canvas.findByRole("button", { name: "Priority" }));
    const menu = within(await page.findByRole("menu"));
    await expect(menu.getByText("Filter by priority")).toBeVisible();
    await userEvent.click(menu.getByRole("menuitemcheckbox", { name: /Low/ }));
    await userEvent.keyboard("{Escape}");
    await expect(await canvas.findByRole("button", { name: "Priority: Low" })).toBeVisible();
  }
};

export const FilterBarOneLine: Story = {
  render: () => renderScenario({ width: 1180 }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const search = await canvas.findByRole("textbox", { name: "Search tasks" });
    await waitFor(() => expect(sameLine(search, canvas.getByRole("button", { name: "Needs you" }))).toBe(true));
    const controls = [canvas.getByRole("combobox", { name: "Repository" }), search.closest("label"), canvas.getByRole("button", { name: "Labels" }), canvas.getByRole("button", { name: "Needs you" })];
    await expect(controls.map((control) => control?.getBoundingClientRect().height)).toEqual([30, 30, 30, 30]);
  }
};

export const FilterBarOneLineLight: Story = { ...FilterBarOneLine, globals: { theme: "light" } };

export const FilterBarWrapped: Story = {
  render: () => renderScenario({ width: 560 }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const search = await canvas.findByRole("textbox", { name: "Search tasks" });
    const needsYou = canvas.getByRole("button", { name: "Needs you" });
    await waitFor(() => expect(search.getBoundingClientRect().top).toBeGreaterThan(needsYou.getBoundingClientRect().bottom));
    await expect(sameLine(search, canvas.getByRole("button", { name: "Trash" }))).toBe(true);
  }
};

export const FilterBarWrappedLight: Story = { ...FilterBarWrapped, globals: { theme: "light" } };
