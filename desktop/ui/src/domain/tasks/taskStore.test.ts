import { beforeEach, describe, expect, it, vi } from "vitest";
import { toast } from "sonner";
import { ServerEventTypes } from "../../api/types/serverEvents";
import { handleServerEvent } from "../../app/serverEvents/handleServerEvent";
import { repositoriesStore } from "../../state/stores";
import { pendingInputsStore, refreshPendingInputs } from "../pendingInputs/pendingInputs";
import { connectFakeHost } from "../../test/fakeHost";
import { repository } from "../../test/fixtures";
import { task } from "./taskFixtures";
import {
  archiveTask,
  checkTaskItem,
  initialTasksState,
  loadTasks,
  mergeLoaded,
  moveTask,
  addTaskPrefix,
  makeDefaultTaskPrefix,
  removeTaskPrefix,
  taskPrefixesOf,
  storeTask,
  tasksStore,
  trashArchivedTask,
  restoreTask,
  forgetRepositoryTasks,
  linksAnyLane,
  issueRepositoriesStore,
  loadIssueRepositories,
  trashTask,
  undoToastDuration,
  updateTask
} from "./taskStore";

const warning = vi.spyOn(toast, "warning");
const error = vi.spyOn(toast, "error");
const message = vi.spyOn(toast, "message");
const success = vi.spyOn(toast, "success");

function seed(...tasks: ReturnType<typeof task>[]) {
  tasksStore.set({ ...initialTasksState, loaded: true, byId: Object.fromEntries(tasks.map((candidate) => [candidate.id, candidate])) });
}

function body(init: RequestInit | undefined): Record<string, unknown> {
  return JSON.parse(String(init?.body ?? "{}")) as Record<string, unknown>;
}

async function connectHeldHost() {
  const answers = new Map<string, (response: Response) => void>();
  const fetcher = vi.fn(
    (input: string | URL | Request, init?: RequestInit) =>
      new Promise<Response>((resolve) => {
        answers.set(`${init?.method ?? "GET"} ${new URL(String(input)).pathname}`, resolve);
      })
  );
  const { ApiClient } = await import("../../api/apiClient");
  const { hostStore } = await import("../../state/stores");
  hostStore.set({ kind: "connected", client: new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch), streamConnected: true });
  return async (key: string, status: number, payload: unknown) => {
    await vi.waitFor(() => expect(answers.has(key)).toBe(true));
    answers.get(key)?.(new Response(JSON.stringify(payload), { status, headers: { "Content-Type": "application/json" } }));
    answers.delete(key);
  };
}

function updatedEvent(updated: ReturnType<typeof task>) {
  handleServerEvent({ id: null, type: ServerEventTypes.taskUpdated, data: JSON.stringify({ task: updated }) });
}

describe("taskStore", () => {
  beforeEach(() => {
    tasksStore.set(initialTasksState);
    warning.mockClear();
    error.mockClear();
    message.mockClear();
    success.mockClear();
  });

  it("load_should_store_active_tasks", async () => {
    const active = task({ id: "a" });
    const archived = task({ id: "b", archivedAt: "2026-12-18T10:00:00Z" });
    connectFakeHost({ "GET /api/tasks": { body: [active, archived] } });

    await loadTasks();

    expect(tasksStore.get()).toMatchObject({ loaded: true, loading: false, error: null, byId: { a: active } });
    expect(tasksStore.get().byId.b).toBeUndefined();
  });

  it("load_should_keep_an_error", async () => {
    connectFakeHost({ "GET /api/tasks": { status: 503, body: { title: "Host unavailable" } } });

    await loadTasks();

    expect(tasksStore.get()).toMatchObject({ loaded: false, error: "Host unavailable" });
  });

  it("load_should_not_resurrect_a_task_removed_while_it_ran", async () => {
    const stale = task({ id: "a" });
    let answer: (response: Response) => void = () => undefined;
    connectFakeHost({});
    const fetcher = vi.fn(() => new Promise<Response>((resolve) => (answer = resolve)));
    const { ApiClient } = await import("../../api/apiClient");
    const { hostStore } = await import("../../state/stores");
    hostStore.set({ kind: "connected", client: new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch), streamConnected: true });

    const loading = loadTasks();
    handleServerEvent({ id: null, type: ServerEventTypes.taskRemoved, data: JSON.stringify({ taskId: "a", repositoryId: "repo-1" }) });
    answer(new Response(JSON.stringify([stale]), { status: 200 }));
    await loading;

    expect(tasksStore.get().byId.a).toBeUndefined();
  });

  it("store_should_ignore_an_older_revision", () => {
    seed(task({ id: "a", revision: 5, title: "New" }));

    storeTask(task({ id: "a", revision: 4, title: "Old" }));

    expect(tasksStore.get().byId.a.title).toBe("New");
  });

  it("updated_event_should_replace_the_task_and_removed_event_should_drop_it", () => {
    seed(task({ id: "a", revision: 1 }));

    handleServerEvent({ id: null, type: ServerEventTypes.taskUpdated, data: JSON.stringify({ task: task({ id: "a", revision: 2, status: "review" }) }) });
    expect(tasksStore.get().byId.a.status).toBe("review");

    handleServerEvent({ id: null, type: ServerEventTypes.taskRemoved, data: JSON.stringify({ taskId: "a", repositoryId: "repo-1" }) });
    expect(tasksStore.get().byId.a).toBeUndefined();
  });

  it("updated_event_for_a_deleted_task_should_drop_it", () => {
    seed(task({ id: "a", revision: 1 }));

    handleServerEvent({ id: null, type: ServerEventTypes.taskUpdated, data: JSON.stringify({ task: task({ id: "a", revision: 2, deletedAt: "2026-12-18T10:00:00Z" }) }) });

    expect(tasksStore.get().byId.a).toBeUndefined();
  });

  it("resync_should_reload_loaded_tasks", async () => {
    seed(task({ id: "a" }));
    const reloaded = task({ id: "b" });
    connectFakeHost({ "GET /api/tasks": { body: [reloaded] } });

    handleServerEvent({ id: null, type: ServerEventTypes.resync, data: "{}" });
    await vi.waitFor(() => expect(Object.keys(tasksStore.get().byId)).toEqual(["b"]));
  });

  it("pending_input_change_should_reload_tasks_for_needs_you", async () => {
    seed(task({ id: "a", needsYou: false }));
    connectFakeHost({ "GET /api/tasks": { body: [task({ id: "a", needsYou: true })] } });

    pendingInputsStore.set([...pendingInputsStore.get()]);

    await vi.waitFor(() => expect(tasksStore.get().byId.a.needsYou).toBe(true));
  });

  it("pending_input_snapshot_should_not_reload_tasks_when_a_load_started_after_its_request", async () => {
    seed(task({ id: "a" }));
    let taskLoads = 0;
    connectFakeHost({
      "GET /api/pending-inputs": { body: [] },
      "GET /api/tasks": () => {
        taskLoads += 1;
        return { body: [task({ id: "a" })] };
      }
    });

    const refreshed = refreshPendingInputs();
    await loadTasks();
    await refreshed;
    await new Promise((resolve) => setTimeout(resolve, 400));

    expect(taskLoads).toBe(1);
  });

  it("pending_input_snapshot_should_reload_tasks_when_the_last_load_started_before_its_request", async () => {
    seed(task({ id: "a", needsYou: false }));
    connectFakeHost({
      "GET /api/pending-inputs": { body: [] },
      "GET /api/tasks": { body: [task({ id: "a", needsYou: true })] }
    });

    await refreshPendingInputs();

    await vi.waitFor(() => expect(tasksStore.get().byId.a.needsYou).toBe(true));
  });

  it("move_should_apply_optimistically_and_send_revision_and_neighbours", async () => {
    const moving = task({ id: "m", status: "backlog", rank: "a", revision: 3 });
    const above = task({ id: "x", status: "todo", rank: "a" });
    const below = task({ id: "y", status: "todo", rank: "c" });
    seed(moving, above, below);
    let sent: Record<string, unknown> = {};
    connectFakeHost({
      "POST /api/tasks/m/move": (init) => {
        sent = body(init);
        return { body: { ...moving, status: "todo", rank: "b", revision: 4 } };
      }
    });

    const moved = moveTask("m", "todo", { afterTaskId: "x", beforeTaskId: "y" });
    const optimistic = tasksStore.get().byId.m;
    expect(optimistic.status).toBe("todo");
    expect(optimistic.rank > "a" && optimistic.rank < "c").toBe(true);
    await moved;

    expect(sent).toEqual({ revision: 3, status: "todo", afterTaskId: "x", beforeTaskId: "y" });
    expect(tasksStore.get().byId.m).toMatchObject({ status: "todo", rank: "b", revision: 4 });
  });

  it("move_conflict_should_take_the_current_task_and_warn", async () => {
    const moving = task({ id: "m", status: "backlog", revision: 3 });
    const current = task({ id: "m", status: "review", revision: 7, title: "Changed by Codex" });
    seed(moving);
    connectFakeHost({ "POST /api/tasks/m/move": { status: 409, body: { title: "Conflict", errorCode: "Task.RevisionConflict", current } } });

    expect(await moveTask("m", "done", {})).toBeNull();

    expect(tasksStore.get().byId.m).toEqual(current);
    expect(warning).toHaveBeenCalledWith("API-1 changed in the meantime", expect.anything());
  });

  it("conflict_should_read_current_from_problem_extensions_too", async () => {
    const current = task({ id: "m", revision: 9, title: "From extensions" });
    seed(task({ id: "m", revision: 1 }));
    connectFakeHost({ "PATCH /api/tasks/m": { status: 409, body: { title: "Conflict", extensions: { current } } } });

    expect(await updateTask("m", { title: "Mine" })).toBeNull();

    expect(tasksStore.get().byId.m.title).toBe("From extensions");
  });

  it("move_failure_should_revert_and_offer_a_retry", async () => {
    const moving = task({ id: "m", status: "backlog", rank: "a", revision: 3 });
    seed(moving);
    connectFakeHost({ "POST /api/tasks/m/move": { status: 500, body: { title: "Host exploded" } } });

    await moveTask("m", "todo", {});

    expect(tasksStore.get().byId.m).toEqual(moving);
    expect(error).toHaveBeenCalledWith("Couldn't move API-1", expect.objectContaining({ description: "Host exploded It is back in Backlog." }));
  });

  it("move_should_ignore_an_equal_revision_snapshot_while_the_move_is_in_flight", async () => {
    const moving = task({ id: "m", status: "in-progress", rank: "a", revision: 3 });
    seed(moving);
    const answer = await connectHeldHost();

    const moved = moveTask("m", "todo", {});
    updatedEvent({ ...moving });
    expect(tasksStore.get().byId.m.status).toBe("todo");

    await answer("POST /api/tasks/m/move", 200, { ...moving, status: "todo", rank: "b", revision: 4 });
    await moved;

    expect(tasksStore.get().byId.m).toMatchObject({ status: "todo", rank: "b", revision: 4 });
  });

  it("move_should_keep_its_optimistic_task_when_a_load_answers_with_the_old_snapshot", async () => {
    const moving = task({ id: "m", status: "in-progress", rank: "a", revision: 3 });
    seed(moving);
    const answer = await connectHeldHost();

    const loading = loadTasks();
    const moved = moveTask("m", "todo", {});
    await answer("GET /api/tasks", 200, [moving]);
    await loading;
    expect(tasksStore.get().byId.m.status).toBe("todo");

    await answer("POST /api/tasks/m/move", 200, { ...moving, status: "todo", revision: 4 });
    await moved;
    expect(tasksStore.get().byId.m).toMatchObject({ status: "todo", revision: 4 });
  });

  it("move_should_take_a_newer_revision_that_arrives_while_it_is_in_flight", async () => {
    const moving = task({ id: "m", status: "in-progress", revision: 3 });
    seed(moving);
    const answer = await connectHeldHost();

    const moved = moveTask("m", "todo", {});
    updatedEvent({ ...moving, status: "todo", title: "Renamed", revision: 4 });
    expect(tasksStore.get().byId.m).toMatchObject({ status: "todo", title: "Renamed", revision: 4 });

    await answer("POST /api/tasks/m/move", 200, { ...moving, status: "todo", title: "Renamed", revision: 5 });
    await moved;
    expect(tasksStore.get().byId.m.revision).toBe(5);
  });

  it("move_failure_should_restore_the_task_after_ignoring_an_equal_revision_snapshot", async () => {
    const moving = task({ id: "m", status: "in-progress", rank: "a", revision: 3 });
    seed(moving);
    const answer = await connectHeldHost();

    const moved = moveTask("m", "todo", {});
    updatedEvent({ ...moving });
    await answer("POST /api/tasks/m/move", 500, { title: "Host exploded" });
    await moved;

    expect(tasksStore.get().byId.m).toEqual(moving);
    updatedEvent({ ...moving, status: "review" });
    expect(tasksStore.get().byId.m.status).toBe("review");
  });

  it("check_item_should_ignore_an_equal_revision_snapshot_while_it_is_in_flight", async () => {
    const checking = task({ id: "a", revision: 1, description: "- [ ] one", checklist: { done: 0, total: 1 } });
    seed(checking);
    const answer = await connectHeldHost();

    const checked = checkTaskItem("a", 0, true);
    updatedEvent({ ...checking });
    expect(tasksStore.get().byId.a.checklist).toEqual({ done: 1, total: 1 });

    await answer("POST /api/tasks/a/check-item", 200, { ...checking, revision: 2, description: "- [x] one", checklist: { done: 1, total: 1 } });
    await checked;
    expect(tasksStore.get().byId.a).toMatchObject({ revision: 2, checklist: { done: 1, total: 1 } });
  });

  it("update_should_send_the_expected_revision", async () => {
    seed(task({ id: "a", revision: 2 }));
    let sent: Record<string, unknown> = {};
    connectFakeHost({
      "PATCH /api/tasks/a": (init) => {
        sent = body(init);
        return { body: task({ id: "a", revision: 3, priority: "high" }) };
      }
    });

    await updateTask("a", { priority: "high" });

    expect(sent).toEqual({ priority: "high", revision: 2 });
    expect(tasksStore.get().byId.a.priority).toBe("high");
  });

  it("rapid_updates_should_each_send_the_revision_the_previous_one_returned", async () => {
    seed(task({ id: "a", revision: 2 }));
    const sent: unknown[] = [];
    let revision = 2;
    connectFakeHost({
      "PATCH /api/tasks/a": (init) => {
        sent.push(body(init).revision);
        revision += 1;
        return { body: task({ id: "a", revision }) };
      }
    });

    await Promise.all([updateTask("a", { priority: "high" }), updateTask("a", { title: "Second" }), updateTask("a", { title: "Third" })]);

    expect(sent).toEqual([2, 3, 4]);
    expect(tasksStore.get().byId.a.revision).toBe(5);
  });

  it("merge_loaded_should_keep_a_task_stored_while_the_load_ran", () => {
    const created = task({ id: "new", revision: 1 });
    const loaded = [task({ id: "a", revision: 1 })];

    const byId = mergeLoaded({ new: created }, loaded, new Set(), new Set(["new"]));

    expect(Object.keys(byId).sort()).toEqual(["a", "new"]);
  });

  it("merge_loaded_should_drop_a_removed_task", () => {
    const byId = mergeLoaded({}, [task({ id: "a" })], new Set(["a"]));

    expect(byId).toEqual({});
  });

  it("check_item_failure_should_revert_only_that_item", async () => {
    seed(task({ id: "a", description: "- [ ] one\n- [ ] two", checklist: { done: 0, total: 2 } }));
    connectFakeHost({
      "POST /api/tasks/a/check-item": { status: 500, body: { title: "Host exploded" } },
      "GET /api/tasks/a": { status: 500, body: { title: "Host exploded" } }
    });

    await checkTaskItem("a", 1, true);

    expect(tasksStore.get().byId.a.description).toBe("- [ ] one\n- [ ] two");
    expect(error).toHaveBeenCalled();
  });

  it("archive_and_trash_should_remove_the_task_and_offer_undo_in_a_lasting_success_toast", async () => {
    seed(task({ id: "a", revision: 1 }), task({ id: "b", revision: 1, key: "API-2" }));
    connectFakeHost({
      "POST /api/tasks/a/archive": { body: task({ id: "a", revision: 2, archivedAt: "2026-12-18T10:00:00Z" }) },
      "POST /api/tasks/b/delete": { body: task({ id: "b", key: "API-2", revision: 2, deletedAt: "2026-12-18T10:00:00Z" }) }
    });

    await archiveTask("a");
    await trashTask("b");

    expect(tasksStore.get().byId).toEqual({});
    expect(success).toHaveBeenCalledWith("API-1 archived", expect.objectContaining({ duration: undoToastDuration, action: expect.objectContaining({ label: "Undo" }) }));
    expect(success).toHaveBeenCalledWith("API-2 moved to trash", expect.objectContaining({ duration: undoToastDuration, action: expect.objectContaining({ label: "Undo" }) }));
    expect(undoToastDuration).toBeGreaterThanOrEqual(8000);
  });

  it("trash_archived_should_move_the_archived_task_to_the_trash", async () => {
    const archived = task({ id: "a", revision: 3, archivedAt: "2026-12-18T10:00:00Z" });
    connectFakeHost({ "POST /api/tasks/a/delete": { body: { ...archived, revision: 4, deletedAt: "2026-12-18T11:00:00Z" } } });

    const deleted = await trashArchivedTask(archived);

    expect(deleted.deletedAt).toBe("2026-12-18T11:00:00Z");
    expect(success).toHaveBeenCalledWith("API-1 moved to trash", expect.objectContaining({ duration: undoToastDuration, action: expect.objectContaining({ label: "Undo" }) }));
  });

  it("trash_archived_should_dismiss_the_archived_toast_and_undo_back_to_the_archive", async () => {
    const dismiss = vi.spyOn(toast, "dismiss");
    const archived = task({ id: "a", revision: 3, archivedAt: "2026-12-18T10:00:00Z" });
    const fetcher = connectFakeHost({
      "POST /api/tasks/a/delete": { body: { ...archived, revision: 4, deletedAt: "2026-12-18T11:00:00Z" } },
      "POST /api/tasks/a/restore": { body: { ...archived, revision: 5 } }
    });
    const undone = vi.fn();

    await trashArchivedTask(archived, undone);
    const options = success.mock.calls.find(([title]) => title === "API-1 moved to trash")?.[1] as unknown as { action: { onClick: () => void } };
    options.action.onClick();

    expect(dismiss).toHaveBeenCalledWith("task-archived-a");
    await vi.waitFor(() => expect(undone).toHaveBeenCalledWith(expect.objectContaining({ revision: 5 })));
    expect(body(fetcher.mock.calls.find(([input]) => String(input).endsWith("/restore"))?.[1])).toEqual({ revision: 4 });
  });

  it("restore_should_close_the_undo_toasts_and_return_the_restored_task", async () => {
    const dismiss = vi.spyOn(toast, "dismiss");
    connectFakeHost({
      "POST /api/tasks/a/restore": { body: task({ id: "a", key: "WEB-1", revision: 5, archivedAt: "2026-12-18T10:00:00Z" }) },
      "POST /api/tasks/b/unarchive": { body: task({ id: "b", key: "WEB-2", revision: 2 }) }
    });

    const fromTrash = await restoreTask(task({ id: "a", key: "WEB-1", revision: 4, archivedAt: "2026-12-18T10:00:00Z", deletedAt: "2026-12-18T11:00:00Z" }));
    const fromArchive = await restoreTask(task({ id: "b", key: "WEB-2", revision: 1, archivedAt: "2026-12-18T10:00:00Z" }));

    expect(fromTrash).toMatchObject({ id: "a", revision: 5 });
    expect(fromArchive).toMatchObject({ id: "b", revision: 2 });
    expect(dismiss).toHaveBeenCalledWith("task-trashed-a");
    expect(dismiss).toHaveBeenCalledWith("task-archived-b");
    expect(success).not.toHaveBeenCalled();
  });

  it("forget_repository_tasks_should_drop_its_tasks_only", () => {
    seed(task({ id: "a", repositoryId: "repo-1" }), task({ id: "b", repositoryId: "repo-2" }));

    forgetRepositoryTasks("repo-1");

    expect(Object.keys(tasksStore.get().byId)).toEqual(["b"]);
  });

  it("links_any_lane_should_tell_whether_a_task_links_one_of_the_lanes", () => {
    seed(task({ id: "a", laneIds: ["lane-1"] }));

    expect(linksAnyLane(new Set(["lane-1", "lane-9"]))).toBe(true);
    expect(linksAnyLane(new Set(["lane-9"]))).toBe(false);
  });

  it("load_issue_repositories_should_keep_the_repositories_with_a_remote", async () => {
    issueRepositoriesStore.set(null);
    connectFakeHost({ "GET /api/tasks/issue-repositories": { body: ["repo-1"] } });

    await loadIssueRepositories();

    expect(issueRepositoriesStore.get()).toEqual(new Set(["repo-1"]));
  });

  it("check_item_should_toggle_locally_and_post_the_index", async () => {
    seed(task({ id: "a", description: "- [ ] one\n- [ ] two", checklist: { done: 0, total: 2 } }));
    let sent: Record<string, unknown> = {};
    connectFakeHost({
      "POST /api/tasks/a/check-item": (init) => {
        sent = body(init);
        return { body: task({ id: "a", revision: 2, description: "- [ ] one\n- [x] two", checklist: { done: 1, total: 2 } }) };
      }
    });

    const checking = checkTaskItem("a", 1, true);
    expect(tasksStore.get().byId.a.checklist).toEqual({ done: 1, total: 2 });
    await checking;

    expect(sent).toEqual({ index: 1, checked: true });
    expect(tasksStore.get().byId.a.revision).toBe(2);
  });

  it("add_prefix_should_update_the_repository", async () => {
    repositoriesStore.set([repository()]);
    connectFakeHost({ "POST /api/repos/repo-1/task-prefixes": { body: repository({ taskPrefix: "API", taskPrefixes: ["API"] }) } });

    await addTaskPrefix("repo-1", "API");

    expect(repositoriesStore.get()[0].taskPrefixes).toEqual(["API"]);
  });

  it("make_default_should_store_the_new_default", async () => {
    repositoriesStore.set([repository({ taskPrefix: "API", taskPrefixes: ["API", "UI"] })]);
    connectFakeHost({ "PUT /api/repos/repo-1/task-prefixes/default": { body: repository({ taskPrefix: "UI", taskPrefixes: ["API", "UI"] }) } });

    await makeDefaultTaskPrefix("repo-1", "UI");

    expect(repositoriesStore.get()[0].taskPrefix).toBe("UI");
  });

  it("remove_prefix_should_store_the_remaining_prefixes", async () => {
    repositoriesStore.set([repository({ taskPrefix: "API", taskPrefixes: ["API", "UI"] })]);
    connectFakeHost({ "DELETE /api/repos/repo-1/task-prefixes/UI": { body: repository({ taskPrefix: "API", taskPrefixes: ["API"] }) } });

    await removeTaskPrefix("repo-1", "UI");

    expect(repositoriesStore.get()[0].taskPrefixes).toEqual(["API"]);
  });

  it("prefixes_of_a_repository_fall_back_to_its_default", () => {
    expect(taskPrefixesOf(repository({ taskPrefix: "API" }))).toEqual(["API"]);
    expect(taskPrefixesOf(repository({ taskPrefix: null }))).toEqual([]);
    expect(taskPrefixesOf(repository({ taskPrefix: "API", taskPrefixes: ["API", "UI"] }))).toEqual(["API", "UI"]);
  });
});
