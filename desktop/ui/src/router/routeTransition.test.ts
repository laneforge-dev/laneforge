import { describe, expect, it } from "vitest";
import { laneRoute, type Route } from "./route";
import { routeDepth, routeTransitionPlan, sharedElementProps } from "./routeTransition";

const repositories: Route = { name: "repositories", repositoryId: null };
const repository: Route = { name: "repositories", repositoryId: "repo-1" };
const lane = laneRoute("repo-1", "lane-1");
const tasks: Route = { name: "tasks" };
const task: Route = { name: "task", taskId: "task-1" };

describe("routeTransitionPlan", () => {
  it("skips_a_transition_inside_the_same_page", () => {
    expect(routeTransitionPlan(lane, laneRoute("repo-1", "lane-1", "diff"))).toBeNull();
    expect(routeTransitionPlan(repository, { ...repository, tab: "usage" })).toBeNull();
    expect(routeTransitionPlan({ name: "settings" }, { name: "settings", page: "appearance" })).toBeNull();
  });

  it("slides_forward_into_a_deeper_page_and_shares_its_title", () => {
    expect(routeTransitionPlan(repository, lane)).toEqual({ direction: "forward", region: "inner", sharedElement: "lane:repo-1/lane-1" });
    expect(routeTransitionPlan(tasks, task)).toEqual({ direction: "forward", region: "inner", sharedElement: "task:task-1" });
  });

  it("mirrors_the_slide_when_going_back", () => {
    expect(routeTransitionPlan(lane, repositories)).toEqual({ direction: "back", region: "inner", sharedElement: "lane:repo-1/lane-1" });
    expect(routeTransitionPlan(task, tasks)).toEqual({ direction: "back", region: "inner", sharedElement: "task:task-1" });
  });

  it("fades_the_whole_page_between_sections", () => {
    expect(routeTransitionPlan({ name: "home" }, tasks)).toEqual({ direction: "none", region: "outer", sharedElement: null });
    expect(routeTransitionPlan({ name: "home" }, lane)).toEqual({ direction: "forward", region: "outer", sharedElement: "lane:repo-1/lane-1" });
  });

  it("only_slides_back_across_sections_when_walking_history", () => {
    expect(routeTransitionPlan(lane, tasks)).toEqual({ direction: "none", region: "outer", sharedElement: null });
    expect(routeTransitionPlan(lane, { name: "home" }, true)).toEqual({ direction: "back", region: "outer", sharedElement: "lane:repo-1/lane-1" });
  });
});

describe("routeDepth", () => {
  it("grows_from_lists_to_details", () => {
    expect([repositories, repository, lane].map(routeDepth)).toEqual([0, 1, 2]);
    expect([tasks, task].map(routeDepth)).toEqual([0, 1]);
  });
});

describe("sharedElementProps", () => {
  it("marks_only_detail_routes", () => {
    expect(sharedElementProps(task)).toEqual({ "data-shared-element": "task:task-1" });
    expect(sharedElementProps(tasks)).toEqual({});
  });
});
