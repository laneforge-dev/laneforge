import { afterEach, describe, expect, it } from "vitest";
import { agentsStore, radarStore, uiStore } from "../../state/stores";
import { lane, mainLane, session, snapshot } from "../../test/fixtures";
import { task } from "../tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../tasks/taskStore";
import { canStartIn, closeNewLane, openNewLane, routeNewLaneRequest, routeRepositoryId, takenBranches } from "./newLane";

describe("newLane", () => {
  afterEach(() => {
    radarStore.set({});
    agentsStore.set({});
    tasksStore.set(initialTasksState);
    closeNewLane();
    window.location.hash = "";
  });

  it("routeNewLaneRequest_should_take_the_task_and_its_repository_from_a_task_route", () => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ id: "task-1", repositoryId: "repo-9" }) } });

    expect(routeNewLaneRequest({ name: "task", taskId: "task-1" })).toEqual({ repositoryId: "repo-9", taskId: "task-1" });
    expect(routeNewLaneRequest({ name: "task", taskId: "missing" })).toEqual({ repositoryId: null });
    expect(routeNewLaneRequest({ name: "repositories", repositoryId: "repo-2" })).toEqual({ repositoryId: "repo-2" });
  });

  it("openNewLane_should_preselect_the_task_of_the_current_task_route", () => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ id: "task-1", repositoryId: "repo-9" }) } });
    window.location.hash = "#/tasks/task-1";

    openNewLane();

    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-9", taskId: "task-1" });
  });

  it("takenBranches_should_read_lane_branches_from_the_radar_and_add_known_branches", () => {
    radarStore.set({
      "repo-1": snapshot({ lanes: [lane({ branch: "lf/login" }), lane({ id: "main", branch: null, kind: "Main" }), lane({ branch: "feature/x" })] })
    });

    expect([...takenBranches("repo-1", ["main"])]).toEqual(["lf/login", "feature/x", "main"]);
  });

  it("routeRepositoryId_should_find_the_repository_of_the_current_page", () => {
    agentsStore.set({ s1: session({ id: "s1", repositoryId: "repo-9" }) });

    expect(routeRepositoryId({ name: "repositories", repositoryId: "repo-1" })).toBe("repo-1");
    expect(routeRepositoryId({ name: "lane", repositoryId: "repo-2", laneId: "x", view: "chat", path: null })).toBe("repo-2");
    expect(routeRepositoryId({ name: "session", id: "s1" })).toBe("repo-9");
    expect(routeRepositoryId({ name: "home" })).toBeNull();
  });

  it("canStartIn_should_allow_branch_lanes_only", () => {
    const entry = { repositoryId: "repo-1", repositoryName: "repo", id: "lane-1", name: "login", branch: "lf/login", isMain: false, radarLane: lane(), runs: [], status: "idle" as const, archived: false };

    expect(canStartIn(entry)).toBe(true);
    expect(canStartIn({ ...entry, id: "main-1", isMain: true, radarLane: mainLane() })).toBe(false);
    expect(canStartIn({ ...entry, radarLane: null })).toBe(false);
  });
});
