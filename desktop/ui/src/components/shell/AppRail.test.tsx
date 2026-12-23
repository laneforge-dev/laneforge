import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { Route } from "../../router/route";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import type { ApiClient } from "../../api/apiClient";
import { agentsStore, hostStore, radarStore, repositoriesStore } from "../../state/stores";
import { lane, session, snapshot } from "../../test/fixtures";
import { limitsPanelStore } from "../../state/limitsPanel";
import { AppRail } from "./AppRail";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "2026-11-01T00:00:00Z" };

function pendingInput(sessionId: string): PendingInput {
  return {
    id: "input-1",
    sessionId,
    kind: "Approval",
    source: "Managed",
    status: "Open",
    title: "Run tests?",
    detail: null,
    reason: null,
    toolName: "Bash",
    toolUseId: null,
    toolInput: null,
    questions: [],
    laneId: "lane-1",
    action: "RunCommand",
    workingDirectory: null,
    canAllowForSession: true,
    isSubagent: false,
    createdAt: "2026-11-23T10:00:00Z",
    resolvedAt: null,
    decision: null
  };
}

function rail(route: Route) {
  return (
    <TooltipProvider>
      <AppRail route={route} />
    </TooltipProvider>
  );
}

function renderRail(route: Route = { name: "home" }) {
  return render(rail(route));
}

describe("AppRail", () => {
  beforeEach(() => {
    window.localStorage.clear();
    repositoriesStore.set([repository]);
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1" }) });
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api", laneId: "main-repo-1" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", laneId: "main-repo-1", status: "Running" })
    });
    pendingInputsStore.set([pendingInput("agent-1")]);
  });

  afterEach(() => {
    agentsStore.set({});
    repositoriesStore.set([]);
    radarStore.set({});
    pendingInputsStore.set([]);
    limitsPanelStore.set(false);
  });

  it("shows_only_links_in_order", () => {
    renderRail();

    const labels = within(screen.getByRole("navigation", { name: "Main" }))
      .getAllByRole("button")
      .map((button) => button.textContent?.replace(/\d+\s*needs? you$/, "").trim());

    expect(labels).toEqual(["Home", "Tasks", "Repositories", "Limits", "Settings"]);
    expect(screen.queryByRole("button", { name: "Usage" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^Home/ })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("button", { name: /Home\s*1\s*needs you/ })).toBeInTheDocument();
  });

  it("leaves_reconnecting_to_the_window_overlay", () => {
    hostStore.set({ kind: "connected", client: {} as ApiClient, streamConnected: false });

    renderRail();

    expect(screen.queryByText(/Reconnecting/)).not.toBeInTheDocument();
    hostStore.set({ kind: "starting" });
  });

  it("lists_no_sessions_or_repositories", () => {
    renderRail({ name: "session", id: "agent-2" });

    expect(screen.queryByRole("button", { name: "Fix retries" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^api/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Sessions" })).not.toBeInTheDocument();
  });

  it("leaves_unread_responses_out_of_the_home_badge", () => {
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api", laneId: "main-repo-1" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", laneId: "main-repo-1", lastResponseSequence: 5 }),
      "agent-3": session({ id: "agent-3", title: "Docs", cwd: "/code/api", laneId: "main-repo-1", lastResponseSequence: 5, reviewedSequence: 5 }),
      "agent-4": session({ id: "agent-4", title: "Elsewhere", cwd: "/elsewhere", repositoryId: "repo-gone", laneId: "lane-gone", lastResponseSequence: 5 })
    });

    renderRail();

    expect(screen.getByRole("button", { name: /Home\s*1\s*needs you/ })).toBeInTheDocument();
  });

  it("keeps_a_dot_for_the_home_count_while_collapsed", () => {
    render(
      <TooltipProvider>
        <AppRail route={{ name: "home" }} collapsed />
      </TooltipProvider>
    );

    const home = screen.getByRole("button", { name: /^Home\s*1\s*needs? you/ });
    expect(home.querySelector("[data-slot=rail-count-dot]")).toHaveClass("group-data-[collapsed=true]/rail:block");
    expect(screen.getByRole("navigation", { name: "Main" })).toHaveAttribute("data-collapsed", "true");
  });

  it("breaks_the_home_count_down_in_its_tooltip", async () => {
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api", laneId: "main-repo-1" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", laneId: "main-repo-1", lastResponseSequence: 5 })
    });
    pendingInputsStore.set([pendingInput("agent-1")]);

    renderRail();
    await userEvent.hover(screen.getByRole("button", { name: /Home\s*1\s*needs you/ }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent(/^Home · 1 needs you \(1 decision\)GthenH$/);
  });

  it("counts_conflicts_but_not_overlaps_in_the_home_badge", async () => {
    agentsStore.set({});
    pendingInputsStore.set([]);
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "lane-dark", name: "Dark mode", baseConflictFiles: ["src/theme.ts"] }),
          lane({ id: "lane-checkout", name: "Checkout redesign" }),
          lane({ id: "lane-header", name: "Fix header overlap" })
        ],
        overlaps: [
          {
            path: "src/header.tsx",
            risk: "Low",
            summary: { code: "Overlap.Low", text: "Both lanes edit the header.", values: {} },
            lanes: [
              { laneId: "lane-checkout", laneName: "Checkout redesign", changeKind: "Modified", committed: true, uncommitted: false },
              { laneId: "lane-header", laneName: "Fix header overlap", changeKind: "Modified", committed: true, uncommitted: false }
            ]
          }
        ]
      })
    });

    renderRail();
    await userEvent.hover(screen.getByRole("button", { name: /Home\s*1\s*needs you/ }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent(/^Home · 1 needs you \(1 conflict\)GthenH$/);
  });

  it.each<[Route, string, "page" | "true"]>([
    [{ name: "session", id: "agent-1" }, "Repositories", "true"],
    [{ name: "repositories", repositoryId: null }, "Repositories", "page"],
    [{ name: "repositories", repositoryId: "repo-1" }, "Repositories", "true"],
    [{ name: "repositories", repositoryId: "repo-1", tab: "overlap" }, "Repositories", "true"],
    [{ name: "tasks" }, "Tasks", "page"],
    [{ name: "task", taskId: "task-1" }, "Tasks", "true"],
    [{ name: "settings" }, "Settings", "page"],
    [{ name: "lane", repositoryId: "repo-1", laneId: "lane-1", view: "chat", path: null }, "Repositories", "true"],
    [{ name: "revision", repositoryId: "repo-1", laneId: "lane-1", kind: "commit", sha: "a".repeat(40), path: null }, "Repositories", "true"]
  ])("marks_the_section_of_%o", (route, label, current) => {
    renderRail(route);

    const link = screen.getByRole("button", { name: label });
    expect(link.getAttribute("aria-current")).toBe(current);
    expect(link).toHaveClass("text-text");
    expect(document.querySelector('[data-slot="sliding-indicator"][data-variant="pill"]')).toHaveClass("bg-raised");
    expect(document.querySelector('[data-slot="sliding-indicator"][data-variant="edge-bar"]')).toHaveClass("bg-brand");
  });

  it("opens_repositories", async () => {
    renderRail();

    await userEvent.click(screen.getByRole("button", { name: "Repositories" }));
    expect(window.location.hash).toBe("#/repositories");
  });

  it("shows_label_and_shortcut_in_tooltips", async () => {
    renderRail();

    await userEvent.hover(screen.getByRole("button", { name: "Repositories" }));

    const tooltip = await screen.findByRole("tooltip");
    expect(tooltip).toHaveTextContent(/^RepositoriesGthenR$/);
    expect([...tooltip.querySelectorAll("kbd")].map((key) => key.textContent)).toEqual(["G", "R"]);
  });

  it("opens_tasks", async () => {
    renderRail();

    await userEvent.click(screen.getByRole("button", { name: "Tasks" }));
    expect(window.location.hash).toBe("#/tasks");
  });

  it("opens_the_limits_panel_from_the_meter", async () => {
    renderRail();

    await userEvent.click(screen.getByRole("button", { name: "Limits" }));

    expect(await screen.findByRole("dialog", { name: "Limits" })).toBeInTheDocument();
    expect(limitsPanelStore.get()).toBe(true);
    await userEvent.keyboard("{Escape}");
    expect(limitsPanelStore.get()).toBe(false);
    expect(screen.getByRole("button", { name: "Limits" })).toHaveFocus();
  });

  it("moves_focus_from_a_stale_item_to_the_current_page_when_the_route_changes_elsewhere", () => {
    const view = renderRail({ name: "settings" });
    const usage = screen.getByRole("button", { name: /^Settings/ });
    usage.focus();

    view.rerender(rail({ name: "tasks" }));

    const tasks = screen.getByRole("button", { name: /^Tasks/ });
    expect(tasks).toHaveAttribute("aria-current", "page");
    expect(usage).not.toHaveAttribute("aria-current");
    expect(tasks).toHaveFocus();

    view.rerender(rail({ name: "task", taskId: "task-1" }));
    expect(tasks).toHaveFocus();
    expect(tasks).toHaveAttribute("aria-current", "true");
  });

  it("leaves_focus_outside_the_rail_alone_when_the_route_changes", () => {
    const view = render(
      <>
        <button type="button">Elsewhere</button>
        {rail({ name: "home" })}
      </>
    );
    const elsewhere = screen.getByRole("button", { name: "Elsewhere" });
    elsewhere.focus();

    view.rerender(
      <>
        <button type="button">Elsewhere</button>
        {rail({ name: "tasks" })}
      </>
    );

    expect(elsewhere).toHaveFocus();
  });

  it("moves_focus_with_arrow_keys", () => {
    renderRail();

    const home = screen.getByRole("button", { name: /^Home/ });
    home.focus();
    fireEvent.keyDown(home, { key: "ArrowDown" });
    expect(screen.getByRole("button", { name: "Tasks" })).toHaveFocus();

    fireEvent.keyDown(document.activeElement!, { key: "End" });
    expect(screen.getByRole("button", { name: "Settings" })).toHaveFocus();
  });

  it("counts_lanes_instead_of_requests_in_the_home_badge", async () => {
    pendingInputsStore.set([pendingInput("agent-1"), { ...pendingInput("agent-1"), id: "input-2" }]);

    renderRail();
    await userEvent.hover(screen.getByRole("button", { name: /Home\s*1\s*needs you/ }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent(/^Home · 1 needs you \(2 decisions\)GthenH$/);
  });
});
