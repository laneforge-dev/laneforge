import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Repository } from "../../api/types/repositories";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { lastTaskRepositoryKey, type NewTaskRequest } from "../../domain/tasks/newTask";
import { repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { repository } from "../../test/fixtures";
import { NewTaskDialog } from "./NewTaskDialog";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const api = repository({ id: "repo-1", name: "api", taskPrefix: "API" });

function postedBody(fetcher: ReturnType<typeof connectFakeHost>): unknown {
  const call = fetcher.mock.calls.find(([input, init]) => init?.method === "POST" && String(input).endsWith("/api/tasks"));
  return call ? JSON.parse(String(call[1]?.body)) : undefined;
}

function renderDialog(request: Partial<NewTaskRequest> = {}, repositories: Repository[] = [api]) {
  repositoriesStore.set(repositories);
  const onClose = vi.fn();
  render(<NewTaskDialog request={{ repositoryId: "repo-1", status: "backlog", ...request }} onClose={onClose} />);
  return onClose;
}

describe("NewTaskDialog", () => {
  beforeEach(() => {
    toast.success.mockClear();
    tasksStore.set({ ...initialTasksState, loaded: true });
    localStorage.removeItem(lastTaskRepositoryKey);
  });

  it("submits_with_command_enter_while_a_select_trigger_has_focus", async () => {
    const fetcher = connectFakeHost({ "POST /api/tasks": { status: 201, body: task({ title: "Fix README typo", priority: "medium" }) } });
    const onClose = renderDialog();

    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "Fix README typo");
    screen.getByRole("combobox", { name: "Priority" }).focus();
    await userEvent.keyboard("{Enter}");
    await userEvent.click(await screen.findByRole("option", { name: /Medium/ }));
    await waitFor(() => expect(screen.getByRole("combobox", { name: "Priority" })).toHaveFocus());

    await userEvent.keyboard("{Meta>}{Enter}{/Meta}");

    await waitFor(() => expect(postedBody(fetcher)).toMatchObject({ title: "Fix README typo", priority: "medium" }));
    expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
    await waitFor(() => expect(onClose).toHaveBeenCalled());
  });

  it("keeps_the_repository_select_controlled_when_choosing_a_repository", async () => {
    connectFakeHost({});
    const warnings = vi.spyOn(console, "warn").mockImplementation(() => undefined);
    renderDialog({ repositoryId: null }, [api, repository({ id: "repo-2", name: "web", taskPrefix: "WEB" })]);

    const trigger = screen.getByRole("combobox", { name: "Repository" });
    expect(trigger).toHaveTextContent("Choose a repository");
    trigger.focus();
    await userEvent.keyboard("{Enter}");
    await userEvent.click(await screen.findByRole("option", { name: "web" }));

    expect(trigger).toHaveTextContent("web");
    expect(warnings.mock.calls.flat().join(" ")).not.toMatch(/uncontrolled to controlled|controlled to uncontrolled/);
    warnings.mockRestore();
  });

  it("marks_the_repository_picker_when_submitting_without_a_repository", async () => {
    connectFakeHost({});
    renderDialog({ repositoryId: null }, [api, repository({ id: "repo-2", name: "web", taskPrefix: "WEB" })]);

    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "Ship it");
    await userEvent.keyboard("{Meta>}{Enter}{/Meta}");

    const trigger = screen.getByRole("combobox", { name: "Repository" });
    expect(trigger).toHaveAttribute("aria-invalid", "true");
    expect(trigger).toHaveAccessibleDescription("Choose a repository first.");
  });

  it("moves_focus_to_the_title_after_choosing_a_repository", async () => {
    connectFakeHost({});
    renderDialog({ repositoryId: null }, [api, repository({ id: "repo-2", name: "web", taskPrefix: "WEB" })]);

    await userEvent.click(screen.getByRole("combobox", { name: "Repository" }));
    await userEvent.click(await screen.findByRole("option", { name: "web" }));

    await waitFor(() => expect(screen.getByRole("textbox", { name: "Title" })).toHaveFocus());
  });

  it("preselects_the_repository_used_for_the_last_created_task", async () => {
    const web = repository({ id: "repo-2", name: "web", taskPrefix: "WEB" });
    const fetcher = connectFakeHost({ "POST /api/tasks": { status: 201, body: task({ repositoryId: "repo-2", key: "WEB-1" }) } });
    renderDialog({ repositoryId: "repo-2" }, [api, web]);

    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "Ship it");
    await userEvent.click(screen.getByRole("button", { name: /Create task/ }));
    await waitFor(() => expect(postedBody(fetcher)).toMatchObject({ repositoryId: "repo-2" }));
    cleanup();

    renderDialog({ repositoryId: null }, [api, web]);

    expect(screen.getByRole("combobox", { name: "Repository" })).toHaveTextContent("web");
  });

  it("opens_the_prefix_picker_with_a_suggestion_from_the_missing_prefix_notice", async () => {
    connectFakeHost({});
    renderDialog({ repositoryId: "repo-3" }, [api, repository({ id: "repo-3", name: "website", taskPrefix: null })]);
    expect(screen.getByRole("button", { name: /Create task/ })).toBeDisabled();
    expect(screen.getByText("Tasks in website need a prefix, like WEB-1.")).toBeInTheDocument();
    expect(screen.getByRole("combobox", { name: "Repository" })).toHaveAccessibleDescription(/need a prefix/);

    await userEvent.click(screen.getByRole("button", { name: "Set prefix" }));

    expect(await screen.findByRole("textbox", { name: "Task prefix" })).toHaveValue("WEB");
    expect(screen.getByRole("dialog", { name: "Task prefix for website" })).toBeInTheDocument();
  });

  it("shows_no_prefix_select_for_a_single_prefix_and_sends_no_prefix", async () => {
    const fetcher = connectFakeHost({ "POST /api/tasks": { status: 201, body: task() } });
    renderDialog({}, [repository({ id: "repo-1", name: "api", taskPrefix: "API", taskPrefixes: ["API"] })]);

    expect(screen.queryByRole("combobox", { name: "Task prefix" })).not.toBeInTheDocument();
    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "One");
    await userEvent.click(screen.getByRole("button", { name: /Create task/ }));

    await waitFor(() => expect(postedBody(fetcher)).toBeDefined());
    expect(postedBody(fetcher)).not.toHaveProperty("prefix");
  });

  it("preselects_the_default_prefix_and_sends_the_chosen_one", async () => {
    const fetcher = connectFakeHost({ "POST /api/tasks": { status: 201, body: task({ key: "UI-1" }) } });
    renderDialog({}, [repository({ id: "repo-1", name: "web", taskPrefix: "WEB", taskPrefixes: ["WEB", "UI"] })]);

    const select = screen.getByRole("combobox", { name: "Task prefix" });
    expect(select).toHaveTextContent("WEB");
    select.focus();
    await userEvent.keyboard("{Enter}");
    await userEvent.click(await screen.findByRole("option", { name: "UI" }));
    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "Polish");
    await userEvent.click(screen.getByRole("button", { name: /Create task/ }));

    await waitFor(() => expect(postedBody(fetcher)).toMatchObject({ title: "Polish", prefix: "UI" }));
  });

  it("puts_repository_prefix_and_title_in_the_header_and_the_properties_in_one_row_without_field_headings", () => {
    connectFakeHost({});
    renderDialog({}, [repository({ id: "repo-1", name: "web", taskPrefix: "WEB", taskPrefixes: ["WEB", "UI"] })]);

    const repositoryChip = screen.getByRole("combobox", { name: "Repository" });
    const prefix = screen.getByRole("combobox", { name: "Task prefix" });
    const title = screen.getByRole("heading", { name: "New task" });
    expect(repositoryChip.compareDocumentPosition(prefix) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(prefix.compareDocumentPosition(title) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(title.compareDocumentPosition(screen.getByRole("textbox", { name: "Title" })) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.queryByText("Title")).not.toBeInTheDocument();
    const row = screen.getByTestId("new-task-properties");
    expect(within(row).getByRole("combobox", { name: "Status" })).toBeInTheDocument();
    expect(within(row).getByRole("combobox", { name: "Priority" })).toBeInTheDocument();
    expect(within(row).getByRole("button", { name: /^Labels/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Create task" })).toHaveTextContent(/^Create task$/);
    expect(screen.getByRole("button", { name: "Create task" })).toHaveAttribute("aria-keyshortcuts", "Meta+Enter");
  });

  it("announces_a_task_created_outside_its_task_list_with_an_open_action", async () => {
    window.location.hash = "#/repositories/repo-1/lanes/lane-1";
    connectFakeHost({ "POST /api/tasks": { status: 201, body: task({ id: "task-new", key: "API-20", title: "Add retry metrics" }) } });
    renderDialog();

    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "Add retry metrics");
    await userEvent.click(screen.getByRole("button", { name: "Create task" }));

    await waitFor(() => expect(toast.success).toHaveBeenCalledTimes(1));
    const [message, options] = toast.success.mock.calls[0] as unknown as [unknown, { action: { label: string; onClick: () => void } }];
    render(<>{message}</>);
    expect(screen.getByText("API-20")).toHaveClass("font-mono");
    expect(screen.getByText("Add retry metrics")).toBeInTheDocument();
    expect(options.action.label).toBe("Open");
    options.action.onClick();
    expect(window.location.hash).toBe("#/tasks/task-new");
  });

  it("does_not_announce_a_task_created_on_the_task_list", async () => {
    window.location.hash = "#/tasks";
    const fetcher = connectFakeHost({ "POST /api/tasks": { status: 201, body: task({ id: "task-new", key: "API-20", title: "Add retry metrics" }) } });
    const onClose = renderDialog();

    await userEvent.type(screen.getByRole("textbox", { name: "Title" }), "Add retry metrics");
    await userEvent.click(screen.getByRole("button", { name: "Create task" }));

    await waitFor(() => expect(onClose).toHaveBeenCalled());
    expect(postedBody(fetcher)).toBeDefined();
    expect(toast.success).not.toHaveBeenCalled();
  });
});
