import { afterEach, describe, expect, it } from "vitest";
import { agentsStore, radarStore } from "../../state/stores";
import { lane, mainLane, session, snapshot } from "../../test/fixtures";
import { canStartIn, laneNameOfBranch, routeRepositoryId, takenLaneNames, uniqueLaneName } from "./newLane";

describe("newLane", () => {
  afterEach(() => {
    radarStore.set({});
    agentsStore.set({});
  });

  it("uniqueLaneName_should_keep_a_free_name", () => {
    expect(uniqueLaneName("fix-login", new Set(["other"]))).toBe("fix-login");
  });

  it("uniqueLaneName_should_add_the_next_free_number_when_taken", () => {
    expect(uniqueLaneName("fix-login", new Set(["fix-login", "fix-login-2"]))).toBe("fix-login-3");
  });

  it("uniqueLaneName_should_stay_within_64_characters", () => {
    const long = "a".repeat(64);

    expect(uniqueLaneName(long, new Set([long]))).toBe(`${"a".repeat(62)}-2`);
  });

  it("uniqueLaneName_should_fall_back_to_lane_when_the_prompt_has_no_letters", () => {
    expect(uniqueLaneName("", new Set())).toBe("lane");
  });

  it("takenLaneNames_should_read_lf_branches_from_the_radar", () => {
    radarStore.set({
      "repo-1": snapshot({ lanes: [lane({ branch: "lf/login" }), lane({ id: "main", branch: "main", kind: "Main" }), lane({ branch: null })] })
    });

    expect([...takenLaneNames("repo-1")]).toEqual(["login"]);
  });

  it("lane_names_should_follow_the_lf_branch", () => {
    expect(laneNameOfBranch("lf/login")).toBe("login");
    expect(laneNameOfBranch("feature/x")).toBeNull();
  });

  it("routeRepositoryId_should_find_the_repository_of_the_current_page", () => {
    agentsStore.set({ s1: session({ id: "s1", repositoryId: "repo-9" }) });

    expect(routeRepositoryId({ name: "repositories", repositoryId: "repo-1" })).toBe("repo-1");
    expect(routeRepositoryId({ name: "lane", repositoryId: "repo-2", laneId: "x", view: "chat", path: null })).toBe("repo-2");
    expect(routeRepositoryId({ name: "session", id: "s1" })).toBe("repo-9");
    expect(routeRepositoryId({ name: "cockpit" })).toBeNull();
  });

  it("canStartIn_should_allow_branch_lanes_only", () => {
    const entry = { repositoryId: "repo-1", repositoryName: "repo", id: "lane-1", name: "login", branch: "lf/login", isMain: false, radarLane: lane(), runs: [], status: "idle" as const, archived: false };

    expect(canStartIn(entry)).toBe(true);
    expect(canStartIn({ ...entry, id: "main-1", isMain: true, radarLane: mainLane() })).toBe(false);
    expect(canStartIn({ ...entry, radarLane: null })).toBe(false);
  });
});
