import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../state/stores";
import { lane, session, snapshot } from "../test/fixtures";
import { CommandMenu } from "./CommandMenu";

describe("CommandMenu", () => {
  beforeEach(() => {
    vi.stubGlobal("ResizeObserver", class {
      observe() {}
      unobserve() {}
      disconnect() {}
    });
    Element.prototype.scrollIntoView = vi.fn();
    window.location.hash = "#/cockpit";
    repositoriesStore.set([{ id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" }]);
    agentsStore.set({ "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/lanes/api/login", laneId: "lane-login" }) });
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-login", name: "lf/login", worktreePath: "/lanes/api/login" })] }) });
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: null, commandMenuOpen: true, sidebarHidden: false });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    repositoriesStore.set([]);
    agentsStore.set({});
    radarStore.set({});
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: null, commandMenuOpen: false, sidebarHidden: false });
  });

  it("finds_repositories_when_searching_for_radar", async () => {
    render(<CommandMenu />);

    await userEvent.type(screen.getByPlaceholderText("Search commands and pages…"), "radar");

    expect(screen.getByRole("option", { name: /Open repositories/ })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: "api" })).toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /Show sessions/ })).not.toBeInTheDocument();
  });

  it("lists_repositories_and_lanes_but_no_sessions", () => {
    render(<CommandMenu />);

    expect(screen.getByRole("option", { name: "api" })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /^lf\/login\s*api · Idle/ })).toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /Refactor login/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("group", { name: "Sessions" })).not.toBeInTheDocument();
  });

  it("opens_a_repository_and_a_lane", async () => {
    render(<CommandMenu />);

    await userEvent.click(screen.getByRole("option", { name: "api" }));
    expect(window.location.hash).toBe("#/repositories/repo-1");

    uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
    await userEvent.click(await screen.findByRole("option", { name: /^lf\/login/ }));
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-login");
  });

  it("finds_a_lane_by_name", async () => {
    render(<CommandMenu />);

    await userEvent.type(screen.getByPlaceholderText("Search commands and pages…"), "lf/login");

    expect(screen.getByRole("option", { name: /^lf\/login/ })).toBeInTheDocument();
  });
});
