import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { TaskLabel } from "../../api/types/tasks";
import { task, taskLabel } from "../../domain/tasks/taskFixtures";
import { initialTasksState, labelsStore, tasksStore } from "../../domain/tasks/taskStore";
import { connectFakeHost, type FakeRoutes } from "../../test/fakeHost";
import { LabelPicker } from "./LabelPicker";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const listRoute = "GET /api/repos/repo-1/labels";
const createRoute = "POST /api/repos/repo-1/labels";
const backend = taskLabel();
const auth = taskLabel({ id: "label-auth", name: "auth", color: "#9b7be0" });

let selected: string[] = [];

function Harness({ initial }: { initial: string[] }) {
  const [value, setValue] = useState(initial);
  selected = value;
  return <LabelPicker repository={{ id: "repo-1", name: "api-gateway" }} value={value} onChange={setValue} />;
}

function setup(labels: TaskLabel[], routes: FakeRoutes = {}, initial: string[] = [], tasksLoaded = true) {
  labelsStore.set({});
  tasksStore.set({
    ...initialTasksState,
    loaded: tasksLoaded,
    byId: { "task-1": task({ labels: [backend] }), "task-2": task({ id: "task-2", labels: [backend, auth] }) }
  });
  const fetcher = connectFakeHost({ [listRoute]: { body: labels }, ...routes });
  render(<Harness initial={initial} />);
  return fetcher;
}

function sent(fetcher: ReturnType<typeof connectFakeHost>, method: string): unknown {
  const call = fetcher.mock.calls.find(([, init]) => init?.method === method);
  return JSON.parse(String(call?.[1]?.body));
}

async function openPicker() {
  await userEvent.click(screen.getByRole("button", { name: /^Labels:/ }));
  const popover = await screen.findByRole("dialog", { name: "Labels for api-gateway" });
  return { popover: within(popover), input: within(popover).getByRole("textbox", { name: "Search or create a label" }) };
}

describe("LabelPicker", () => {
  beforeEach(() => {
    toast.success.mockClear();
    toast.error.mockClear();
  });

  it("shows_the_selection_on_the_trigger", async () => {
    setup([backend, auth], {}, ["backend", "auth"]);

    expect(screen.getByRole("button", { name: "Labels: backend, auth" })).toHaveTextContent("2 labels");
  });

  it("selects_and_deselects_labels", async () => {
    setup([backend, auth]);
    expect(screen.getByRole("button", { name: /^Labels:/ })).toHaveTextContent("No labels");

    const { popover } = await openPicker();
    const row = await popover.findByRole("checkbox", { name: "backend" });
    await userEvent.click(row);

    expect(selected).toEqual(["backend"]);
    expect(row).toHaveAttribute("aria-checked", "true");
    expect(popover.getByText("1 selected")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Labels: backend" })).toHaveTextContent("backend");

    await userEvent.click(row);
    expect(selected).toEqual([]);
  });

  it("creates_a_label_with_enter_and_selects_it", async () => {
    const fetcher = setup([backend], { [createRoute]: { body: taskLabel({ id: "label-docs", name: "docs", color: "#3fa37a" }) } });

    const { popover, input } = await openPicker();
    await popover.findByRole("checkbox", { name: "backend" });
    expect(popover.getByRole("button", { name: "Create label" })).toHaveAttribute("data-variant", "outline");
    await userEvent.type(input, "docs");
    expect(popover.getByText("Create “docs” with Enter")).toBeInTheDocument();
    expect(popover.getByRole("button", { name: "Create label" })).toHaveAttribute("data-variant", "default");
    await userEvent.type(input, "{Enter}");

    await waitFor(() => expect(selected).toEqual(["docs"]));
    expect(sent(fetcher, "POST")).toEqual({ name: "docs", color: "#8b8d98" });
    expect(input).toHaveValue("");
    expect(await popover.findByRole("checkbox", { name: "docs" })).toHaveAttribute("aria-checked", "true");
  });

  it("creates_the_first_label_in_an_empty_repository", async () => {
    const fetcher = setup([], { [createRoute]: { body: taskLabel({ id: "label-first", name: "first", color: "#8b8d98" }) } });

    const { popover, input } = await openPicker();
    expect(await popover.findByText("Type a name to create your first label")).toBeInTheDocument();
    await userEvent.type(input, "first");
    await userEvent.click(popover.getByRole("button", { name: "Create label" }));

    await waitFor(() => expect(selected).toEqual(["first"]));
    expect(sent(fetcher, "POST")).toEqual({ name: "first", color: "#8b8d98" });
  });

  it("toggles_an_existing_label_when_enter_matches_its_name", async () => {
    const fetcher = setup([backend, auth]);

    const { popover, input } = await openPicker();
    await popover.findByRole("checkbox", { name: "auth" });
    expect(popover.getByRole("button", { name: "Create label" })).toBeDisabled();
    await userEvent.type(input, "auth");
    expect(popover.getByRole("button", { name: "Create label" })).toBeDisabled();
    await userEvent.type(input, "{Enter}");

    expect(selected).toEqual(["auth"]);
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("offers_creating_a_label_that_differs_only_in_case", async () => {
    const fetcher = setup([backend, auth], { [createRoute]: { body: taskLabel({ id: "label-auth-upper", name: "Auth", color: "#3fa37a" }) } }, ["auth"]);

    const { popover, input } = await openPicker();
    await popover.findByRole("checkbox", { name: "auth" });
    await userEvent.type(input, "Auth");
    expect(popover.getByText("Create “Auth” with Enter")).toBeInTheDocument();
    await userEvent.type(input, "{Enter}");

    await waitFor(() => expect(selected).toEqual(["auth", "Auth"]));
    expect((sent(fetcher, "POST") as { name: string }).name).toBe("Auth");
  });

  it("clears_the_labels_of_this_task_only", async () => {
    const fetcher = setup([backend, auth], {}, ["backend", "auth"]);

    const { popover } = await openPicker();
    await userEvent.click(popover.getByRole("button", { name: "Clear labels" }));

    expect(selected).toEqual([]);
    expect(popover.queryByRole("button", { name: "Clear labels" })).not.toBeInTheDocument();
    expect(fetcher.mock.calls.every(([, init]) => (init?.method ?? "GET") === "GET")).toBe(true);
  });

  it("shows_the_field_error_when_creating_fails", async () => {
    setup([backend], { [createRoute]: { status: 400, body: { title: "Validation failed", errors: { Name: ["A label with this name exists."] } } } });

    const { popover, input } = await openPicker();
    await userEvent.type(input, "dup{Enter}");

    expect(await popover.findByRole("alert")).toHaveTextContent("A label with this name exists.");
    expect(selected).toEqual([]);
  });

  it("renames_and_recolors_a_label_in_the_edit_view", async () => {
    const fetcher = setup([backend, auth], { "PATCH /api/labels/label-backend": { body: taskLabel({ name: "server", color: "#c0569a" }) } }, ["backend"]);

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));
    expect(popover.getByText("Edit label")).toBeInTheDocument();
    expect(popover.getByText("Used by 2 tasks. Renaming updates all of them.")).toBeInTheDocument();
    const name = popover.getByRole("textbox", { name: "Label name" });
    await userEvent.clear(name);
    await userEvent.type(name, "server");
    await userEvent.click(popover.getByRole("radio", { name: "Pink" }));
    expect(popover.getByRole("radio", { name: "Pink" })).toHaveAttribute("aria-checked", "true");
    await userEvent.click(popover.getByRole("button", { name: "Save" }));

    await waitFor(() => expect(selected).toEqual(["server"]));
    expect(sent(fetcher, "PATCH")).toEqual({ name: "server", color: "#c0569a" });
    expect(await popover.findByRole("checkbox", { name: "server" })).toBeInTheDocument();
    expect(tasksStore.get().byId["task-1"].labels[0].name).toBe("server");
  });

  it("omits_the_usage_count_when_the_tasks_are_not_loaded", async () => {
    setup([backend], {}, [], false);

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));

    expect(popover.getByText("Renaming updates every task that uses this label.")).toBeInTheDocument();
  });

  it("shows_the_problem_when_saving_fails", async () => {
    setup([backend], { "PATCH /api/labels/label-backend": { status: 409, body: { title: "Conflict", detail: "The name is taken." } } });

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));
    await userEvent.type(popover.getByRole("textbox", { name: "Label name" }), "2");
    await userEvent.click(popover.getByRole("button", { name: "Save" }));

    expect(await popover.findByRole("alert")).toHaveTextContent("The name is taken.");
    expect(popover.getByRole("textbox", { name: "Label name" })).toHaveValue("backend2");
  });

  it("requires_a_name_when_saving", async () => {
    setup([backend]);

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));
    await userEvent.clear(popover.getByRole("textbox", { name: "Label name" }));
    await userEvent.click(popover.getByRole("button", { name: "Save" }));

    expect(popover.getByRole("alert")).toHaveTextContent("Enter a name for the label.");
  });

  it("goes_back_to_the_list_without_saving", async () => {
    const fetcher = setup([backend]);

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));
    await userEvent.click(popover.getByRole("button", { name: "Back" }));

    expect(popover.getByRole("checkbox", { name: "backend" })).toBeInTheDocument();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "PATCH")).toBe(false);
  });

  it("goes_back_to_the_list_on_escape_in_the_edit_view", async () => {
    setup([backend]);

    await openPicker();
    await userEvent.click(await screen.findByRole("button", { name: "Edit backend" }));
    await userEvent.keyboard("{Escape}");

    expect(await screen.findByRole("checkbox", { name: "backend" })).toBeInTheDocument();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("checkbox", { name: "backend" })).not.toBeInTheDocument());
  });

  it("lists_every_label_name_when_names_are_shown", () => {
    labelsStore.set({});
    connectFakeHost({ [listRoute]: { body: [backend, auth] } });
    render(<LabelPicker repository={{ id: "repo-1", name: "api-gateway" }} value={["backend", "auth"]} onChange={() => undefined} showNames />);

    expect(screen.getByText("backend")).toBeInTheDocument();
    expect(screen.getByText("auth")).toBeInTheDocument();
  });

  it("deletes_a_label_after_confirming", async () => {
    const fetcher = setup([backend, auth], { "DELETE /api/labels/label-backend": { status: 204 } }, ["backend", "auth"]);

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));
    await userEvent.click(popover.getByRole("button", { name: "Delete label" }));
    const confirm = within(await screen.findByRole("alertdialog", { name: "Delete the label backend?" }));
    expect(confirm.getByText("It is removed from every task in this repository.")).toBeInTheDocument();
    await userEvent.click(confirm.getByRole("button", { name: "Delete label" }));

    await waitFor(() => expect(selected).toEqual(["auth"]));
    expect(fetcher.mock.calls.some(([input, init]) => init?.method === "DELETE" && String(input).endsWith("/api/labels/label-backend"))).toBe(true);
    expect(labelsStore.get()["repo-1"]).toEqual([auth]);
  });

  it("keeps_the_label_when_deleting_is_cancelled", async () => {
    const fetcher = setup([backend]);

    const { popover } = await openPicker();
    await userEvent.click(await popover.findByRole("button", { name: "Edit backend" }));
    await userEvent.click(popover.getByRole("button", { name: "Delete label" }));
    await userEvent.click(within(await screen.findByRole("alertdialog")).getByRole("button", { name: "Cancel" }));

    expect(fetcher.mock.calls.some(([, init]) => init?.method === "DELETE")).toBe(false);
  });

  it("moves_toggles_and_edits_with_the_keyboard", async () => {
    setup([backend, auth]);

    const { popover, input } = await openPicker();
    await popover.findByRole("checkbox", { name: "auth" });
    expect(input).toHaveFocus();

    await userEvent.keyboard("{ArrowDown}");
    expect(popover.getByRole("checkbox", { name: "backend" })).toHaveFocus();
    await userEvent.keyboard("{ArrowDown}");
    expect(popover.getByRole("checkbox", { name: "auth" })).toHaveFocus();
    await userEvent.keyboard(" ");
    expect(selected).toEqual(["auth"]);
    await userEvent.keyboard("{ArrowUp}{Enter}");
    expect(selected).toEqual(["auth", "backend"]);
    await userEvent.keyboard("{ArrowUp}");
    expect(input).toHaveFocus();

    await userEvent.keyboard("{ArrowDown}{ArrowRight}");
    expect(popover.getByRole("textbox", { name: "Label name" })).toHaveValue("backend");

    await userEvent.click(popover.getByRole("button", { name: "Back" }));
    await userEvent.keyboard("{ArrowDown}e");
    expect(popover.getByRole("textbox", { name: "Label name" })).toHaveValue("backend");

    await userEvent.keyboard("{Escape}");
    expect(await popover.findByRole("checkbox", { name: "backend" })).toBeInTheDocument();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
  });
});
