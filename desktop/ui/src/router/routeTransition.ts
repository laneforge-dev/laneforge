import { sharedElementAttribute, type TransitionDirection, type ViewTransitionPlan } from "../lib/motion";
import type { Route } from "./route";

type RouteSection = "home" | "tasks" | "repositories" | "settings";

export function routeSection(route: Route): RouteSection {
  switch (route.name) {
    case "home":
    case "settings":
    case "tasks":
      return route.name;
    case "task":
      return "tasks";
    case "session":
    case "repositories":
    case "lane":
    case "revision":
      return "repositories";
  }
}

export function routeDepth(route: Route): number {
  switch (route.name) {
    case "home":
    case "settings":
      return 0;
    case "tasks":
      return route.removed ? 1 : 0;
    case "task":
      return 1;
    case "repositories":
      return route.repositoryId ? 1 : 0;
    case "session":
    case "lane":
      return 2;
    case "revision":
      return 3;
  }
}

function routePageKey(route: Route): string {
  switch (route.name) {
    case "home":
    case "settings":
      return route.name;
    case "tasks":
      return `tasks:${route.removed ?? ""}`;
    case "task":
      return `task:${route.taskId}`;
    case "session":
      return `session:${route.id}`;
    case "repositories":
      return `repositories:${route.repositoryId ?? ""}`;
    case "lane":
      return `lane:${route.repositoryId}/${route.laneId}`;
    case "revision":
      return `revision:${route.repositoryId}/${route.laneId}/${route.kind}/${route.sha}`;
  }
}

function sharedElementKey(route: Route): string | null {
  switch (route.name) {
    case "lane":
      return `lane:${route.repositoryId}/${route.laneId}`;
    case "task":
      return `task:${route.taskId}`;
    default:
      return null;
  }
}

export function sharedElementProps(route: Route): Record<string, string> {
  const key = sharedElementKey(route);
  return key === null ? {} : { [sharedElementAttribute]: key };
}

function depthDirection(from: Route, to: Route): TransitionDirection {
  const change = routeDepth(to) - routeDepth(from);
  return change > 0 ? "forward" : change < 0 ? "back" : "none";
}

function direction(from: Route, to: Route, traversal: boolean): TransitionDirection {
  const byDepth = depthDirection(from, to);
  const sameSection = routeSection(from) === routeSection(to);
  return byDepth === "back" && !sameSection && !traversal ? "none" : byDepth;
}

export function routeTransitionPlan(from: Route, to: Route, traversal = false): ViewTransitionPlan | null {
  if (routePageKey(from) === routePageKey(to)) {
    return null;
  }

  const movement = direction(from, to, traversal);
  const deeper = movement === "back" ? from : movement === "forward" ? to : null;
  return {
    direction: movement,
    region: routeSection(from) === routeSection(to) ? "inner" : "outer",
    sharedElement: deeper === null ? null : sharedElementKey(deeper)
  };
}
