import { StrictMode } from "react";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { toast } from "sonner";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Repository } from "../../api/types/repositories";
import { task } from "../../domain/tasks/taskFixtures";
import { taskKey } from "../../domain/tasks/taskLabels";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { forgetDescriptionDrafts } from "./descriptionDrafts";
import { TaskDetail } from "./TaskDetail";

const repository: Repository = { id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "", taskPrefix: "API" };
const original = "Original text";

function renderDetail() {
  render(<TaskDetail taskId="task-1" onBack={() => undefined} onStartLane={() => undefined} />);
}

async function startEditing() {
  await userEvent.click(screen.getByRole("button", { name: "Edit description" }));
  return screen.getByRole("textbox", { name: "Description" });
}

describe("TaskDetail description editor", () => {
  beforeEach(() => {
    forgetDescriptionDrafts();
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ description: original }) } });
    repositoriesStore.set([repository]);
  });

  it("closes_on_escape_when_unchanged", async () => {
    renderDetail();
    await startEditing();

    await userEvent.keyboard("{Escape}");

    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    expect(screen.getByText(original)).toBeInTheDocument();
  });

  it("asks_before_discarding_changes_on_escape_and_keeps_editing", async () => {
    renderDetail();
    const editor = await startEditing();
    await userEvent.type(editor, " more");

    await userEvent.keyboard("{Escape}");

    const confirm = await screen.findByRole("alertdialog");
    expect(confirm).toHaveTextContent("Discard changes?");
    expect(confirm).toHaveTextContent("Your edits to the description will be lost.");
    const keep = screen.getByRole("button", { name: "Keep editing" });
    expect(keep).toHaveFocus();

    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    const kept = screen.getByRole("textbox", { name: "Description" });
    expect(kept).toHaveValue(`${original} more`);
    await waitFor(() => expect(kept).toHaveFocus());
  });

  it("keeps_editing_from_the_button", async () => {
    renderDetail();
    const editor = await startEditing();
    await userEvent.type(editor, " more");
    await userEvent.keyboard("{Escape}");

    await userEvent.click(await screen.findByRole("button", { name: "Keep editing" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(screen.getByRole("textbox", { name: "Description" })).toHaveValue(`${original} more`);
  });

  it("discards_changes_and_closes", async () => {
    renderDetail();
    const editor = await startEditing();
    await userEvent.type(editor, " more");
    await userEvent.keyboard("{Escape}");

    await userEvent.click(await screen.findByRole("button", { name: "Discard" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();
    expect(screen.getByText(original)).toBeInTheDocument();

    const reopened = await startEditing();
    expect(reopened).toHaveValue(original);
  });

  it("checks_for_changes_on_cancel", async () => {
    renderDetail();
    const editor = await startEditing();
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();

    await userEvent.type(await startEditing(), "!");
    expect(editor).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));

    expect(await screen.findByRole("alertdialog")).toHaveTextContent("Discard changes?");
  });

  it("closes_the_maximized_editor_on_escape_when_unchanged", async () => {
    renderDetail();
    await startEditing();
    await userEvent.click(screen.getByRole("button", { name: "Full screen" }));
    await screen.findByRole("dialog");

    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();
  });

  it("asks_before_discarding_from_the_maximized_editor", async () => {
    renderDetail();
    await startEditing();
    await userEvent.click(screen.getByRole("button", { name: "Full screen" }));
    const dialog = await screen.findByRole("dialog");
    await userEvent.type(screen.getByRole("textbox", { name: "Description" }), " more");

    await userEvent.keyboard("{Escape}");
    await screen.findByRole("alertdialog");
    expect(dialog).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(screen.getByRole("dialog")).toBeInTheDocument();
    const kept = screen.getByRole("textbox", { name: "Description" });
    expect(kept).toHaveValue(`${original} more`);
    await waitFor(() => expect(kept).toHaveFocus());

    await userEvent.keyboard("{Escape}");
    await userEvent.click(await screen.findByRole("button", { name: "Discard" }));

    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();
    expect(screen.getByText(original)).toBeInTheDocument();
  });
});

describe("TaskDetail description draft", () => {
  beforeEach(() => {
    forgetDescriptionDrafts();
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ description: original }), "task-2": task({ id: "task-2", number: 2, key: "API-2", description: "Second" }) } });
    repositoriesStore.set([repository]);
  });

  function detail(taskId: string) {
    return <TaskDetail taskId={taskId} onBack={() => undefined} onStartLane={() => undefined} />;
  }

  it("keeps_the_draft_after_the_page_was_left", async () => {
    const page = render(detail("task-1"));
    await userEvent.type(await startEditing(), " more");
    page.unmount();

    render(detail("task-1"));

    expect(screen.getByRole("textbox", { name: "Description" })).toHaveValue(`${original} more`);
  });

  it("keeps_the_draft_with_its_own_task", async () => {
    const page = render(detail("task-1"));
    await userEvent.type(await startEditing(), " more");

    page.rerender(detail("task-2"));
    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();

    page.rerender(detail("task-1"));
    expect(screen.getByRole("textbox", { name: "Description" })).toHaveValue(`${original} more`);
  });

  it("does_not_reopen_an_unchanged_editor", async () => {
    const page = render(detail("task-1"));
    await startEditing();
    page.unmount();

    render(detail("task-1"));

    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();
  });

  it("forgets_the_draft_once_saved", async () => {
    connectFakeHost({ "PATCH /api/tasks/task-1": { body: task({ description: `${original} more`, revision: 2 }) } });
    const page = render(detail("task-1"));
    await userEvent.type(await startEditing(), " more");
    await userEvent.click(screen.getByRole("button", { name: "Save" }));
    await waitFor(() => expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument());
    page.unmount();

    render(detail("task-1"));

    expect(screen.queryByRole("textbox", { name: "Description" })).not.toBeInTheDocument();
    expect(screen.getByText(`${original} more`)).toBeInTheDocument();
  });

  it("warns_when_the_description_changed_since_the_draft_started", async () => {
    const page = render(detail("task-1"));
    await userEvent.type(await startEditing(), " more");
    expect(screen.queryByText(/changed since you started editing/)).not.toBeInTheDocument();
    page.unmount();
    tasksStore.set((state) => ({ ...state, byId: { ...state.byId, "task-1": task({ description: "Newer text", revision: 2 }) } }));

    render(detail("task-1"));

    expect(screen.getByText(/changed since you started editing/)).toBeInTheDocument();
  });

  it("names_the_editor_shortcut_like_the_save_button", async () => {
    render(detail("task-1"));
    await startEditing();

    expect(screen.getByText(/^Markdown · .+ to save$/)).toBeInTheDocument();
  });
});

describe("TaskDetail attachments", () => {
  it("confirms_that_a_download_started", async () => {
    const success = vi.spyOn(toast, "success").mockReturnValue("toast");
    const createObjectURL = URL.createObjectURL;
    const revokeObjectURL = URL.revokeObjectURL;
    URL.createObjectURL = vi.fn(() => "#blob");
    URL.revokeObjectURL = vi.fn();
    const attachment = { id: "file-1", name: "notes.txt", mediaType: "text/plain", sizeBytes: 4, createdAt: "2026-12-18T09:00:00Z" };
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ attachments: [attachment] }) } });
    repositoriesStore.set([repository]);
    connectFakeHost({ "GET /api/tasks/task-1/attachments/file-1/content": { body: "text" } });
    renderDetail();

    await userEvent.click(screen.getByRole("button", { name: "Download notes.txt" }));

    await waitFor(() => expect(success).toHaveBeenCalledWith("Downloading notes.txt", expect.anything()));
    URL.createObjectURL = createObjectURL;
    URL.revokeObjectURL = revokeObjectURL;
    success.mockRestore();
  });
});

describe("TaskDetail copy action", () => {
  beforeEach(() => {
    connectFakeHost({});
    repositoriesStore.set([{ id: "repo-1", name: "api" } as Repository]);
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ id: "task-1", title: "Rotate the signing keys" }) } });
  });

  async function copyWith(act: (user: ReturnType<typeof userEvent.setup>) => Promise<void>) {
    const user = userEvent.setup();
    const message = vi.spyOn(toast, "message");
    render(<TaskDetail taskId="task-1" onBack={() => undefined} onStartLane={() => undefined} />);
    await act(user);
    const key = taskKey(tasksStore.get().byId["task-1"]);
    await waitFor(() => expect(message).toHaveBeenCalledWith(`Copied ${key} and its title`));
    expect(await navigator.clipboard.readText()).toBe(`${key} Rotate the signing keys`);
  }

  it("copies_the_key_and_title_from_the_button", async () => {
    await copyWith((user) => user.click(screen.getByRole("button", { name: "Copy key and title" })));
  });

  it("copies_the_key_and_title_from_the_shortcut", async () => {
    await copyWith((user) => user.keyboard("y"));
  });

  it("names_the_key_and_title_when_copying_fails", async () => {
    const user = userEvent.setup();
    const error = vi.spyOn(toast, "error");
    vi.spyOn(navigator.clipboard, "writeText").mockRejectedValueOnce(new Error("denied"));
    render(<TaskDetail taskId="task-1" onBack={() => undefined} onStartLane={() => undefined} />);
    await user.click(screen.getByRole("button", { name: "Copy key and title" }));
    await waitFor(() => expect(error).toHaveBeenCalledWith(`Couldn't copy ${taskKey(tasksStore.get().byId["task-1"])} and its title`));
  });
});

describe("TaskDetail landmarks", () => {
  beforeEach(() => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ description: original }) } });
    repositoriesStore.set([repository]);
  });

  it("leaves_the_main_landmark_to_the_app_shell", () => {
    renderDetail();

    expect(screen.queryByRole("main")).not.toBeInTheDocument();
    expect(screen.getByRole("complementary", { name: "Properties" })).toBeInTheDocument();
  });
});

describe("TaskDetail for an unknown task", () => {
  beforeEach(() => {
    tasksStore.set({ ...initialTasksState, loaded: true });
    repositoriesStore.set([repository]);
  });

  it.each([404, 400])("shows_task_not_found_with_a_way_back_when_the_host_answers_%i", async (status) => {
    const fetcher = connectFakeHost({ "GET /api/tasks/doesnotexist": { status, body: { title: "Not found" } } });
    const onBack = vi.fn();
    render(
      <StrictMode>
        <TaskDetail taskId="doesnotexist" onBack={onBack} onStartLane={() => undefined} />
      </StrictMode>
    );

    expect(await screen.findByText("Task not found")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Try again" })).not.toBeInTheDocument();
    expect(screen.queryByText(/Request failed/)).not.toBeInTheDocument();
    expect(fetcher.mock.calls.filter(([input]) => String(input).endsWith("/api/tasks/doesnotexist"))).toHaveLength(1);

    await userEvent.click(screen.getAllByRole("button", { name: "Back to tasks" }).at(-1)!);
    expect(onBack).toHaveBeenCalled();
  });
});
