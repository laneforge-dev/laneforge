import { createEvent, fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { Route } from "../../router/route";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, repositoriesStore } from "../../state/stores";
import { session } from "../../test/fixtures";
import { AppRail } from "./AppRail";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", registeredAt: "2026-11-01T00:00:00Z" };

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
    canAllowForSession: true,
    isSubagent: false,
    createdAt: "2026-11-23T10:00:00Z",
    resolvedAt: null,
    decision: null
  };
}

function renderRail(route: Route = { name: "cockpit" }) {
  render(
    <TooltipProvider>
      <AppRail route={route} />
    </TooltipProvider>
  );
}

describe("AppRail", () => {
  beforeEach(() => {
    window.localStorage.clear();
    repositoriesStore.set([repository]);
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", status: "Running" })
    });
    pendingInputsStore.set([pendingInput("agent-1")]);
  });

  afterEach(() => {
    agentsStore.set({});
    repositoriesStore.set([]);
    pendingInputsStore.set([]);
  });

  it("shows_main_navigation_and_needs_you_count", () => {
    renderRail();

    expect(screen.getByRole("button", { name: "Cockpit" })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("button", { name: /Needs you\s*1\s*waiting/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Radar" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Optimization" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Settings" })).toBeInTheDocument();
  });

  it("counts_unread_responses_in_needs_you_badge", () => {
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", lastResponseSequence: 5 }),
      "agent-3": session({ id: "agent-3", title: "Docs", cwd: "/code/api", lastResponseSequence: 5, reviewedSequence: 5 })
    });

    renderRail();

    expect(screen.getByRole("button", { name: /Needs you\s*2\s*waiting/ })).toBeInTheDocument();
  });

  it("groups_sessions_by_repository_and_marks_waiting_repos", () => {
    renderRail();

    expect(screen.getByRole("button", { name: /^api\s*2\s*sessions, 1 need you/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Refactor login" })).toBeInTheDocument();
  });

  it("navigates_and_marks_the_active_session", () => {
    renderRail({ name: "agent", id: "agent-2" });

    expect(screen.getByRole("button", { name: "Fix retries" })).toHaveAttribute("aria-current", "page");
    fireEvent.click(screen.getByRole("button", { name: "Refactor login" }));
    expect(window.location.hash).toBe("#/agent/agent-1");
  });

  it("collapses_a_group_and_remembers_it", () => {
    renderRail({ name: "settings" });

    const usage = screen.getByRole("button", { name: "Usage section" });
    fireEvent.click(usage);

    expect(usage).toHaveAttribute("aria-expanded", "false");
    expect(window.localStorage.getItem("laneforge.rail.collapsed")).toContain("usage");
  });

  it("collapses_a_group_that_contains_the_active_route", () => {
    renderRail({ name: "agents" });

    const agents = screen.getByRole("button", { name: "Agents section" });
    fireEvent.click(agents);

    expect(agents).toHaveAttribute("aria-expanded", "false");
  });

  it("collapses_a_repository_that_contains_the_active_session", () => {
    renderRail({ name: "agent", id: "agent-2" });

    const repo = screen.getByRole("button", { name: /^api\s*2\s*sessions/ });
    fireEvent.click(repo);

    expect(repo).toHaveAttribute("aria-expanded", "false");
  });

  it("expands_a_collapsed_group_when_starting_inside_it", () => {
    window.localStorage.setItem("laneforge.rail.collapsed", JSON.stringify(["usage"]));

    renderRail({ name: "costs" });

    expect(screen.getByRole("button", { name: "Usage section" })).toHaveAttribute("aria-expanded", "true");
    expect(window.localStorage.getItem("laneforge.rail.collapsed")).not.toContain("usage");
  });

  it("opens_limits_from_the_usage_group", async () => {
    window.localStorage.setItem("laneforge.rail.collapsed", JSON.stringify(["usage"]));
    renderRail({ name: "limits" });

    expect(screen.getByRole("button", { name: "Usage section" })).toHaveAttribute("aria-expanded", "true");
    await userEvent.click(screen.getByRole("button", { name: "Limits" }));

    expect(window.location.hash).toBe("#/limits");
  });

  it("expands_a_collapsed_group_when_navigating_into_it", () => {
    const { rerender } = render(
      <TooltipProvider>
        <AppRail route={{ name: "settings" }} />
      </TooltipProvider>
    );
    fireEvent.click(screen.getByRole("button", { name: "Usage section" }));

    rerender(
      <TooltipProvider>
        <AppRail route={{ name: "costs" }} />
      </TooltipProvider>
    );

    expect(screen.getByRole("button", { name: "Usage section" })).toHaveAttribute("aria-expanded", "true");
  });

  it("moves_focus_with_arrow_keys", () => {
    renderRail();

    const cockpit = screen.getByRole("button", { name: "Cockpit" });
    cockpit.focus();
    fireEvent.keyDown(cockpit, { key: "ArrowDown" });

    expect(screen.getByRole("button", { name: "Agents section" })).toHaveFocus();
  });

  it("keeps_the_repository_arrow_without_an_actions_button_on_hover", async () => {
    renderRail();
    const repo = screen.getByRole("button", { name: /^api\s*2\s*sessions/ });

    await userEvent.hover(repo);

    expect(repo.querySelector("svg")).toBeInTheDocument();
    expect(screen.queryAllByRole("button", { name: /More actions/ })).toHaveLength(0);
  });

  it("opens_repository_actions_when_right_clicking_a_repository", () => {
    renderRail();

    fireEvent.contextMenu(screen.getByRole("button", { name: /^api\s*2\s*sessions/ }));

    expect(screen.getByRole("menuitem", { name: "Remove repository…" })).toBeInTheDocument();
  });

  it("opens_repository_actions_from_the_keyboard_and_restores_focus_on_escape", async () => {
    const user = userEvent.setup();
    renderRail();
    const repo = screen.getByRole("button", { name: /^api\s*2\s*sessions/ });
    repo.focus();

    await user.keyboard("{Shift>}{F10}{/Shift}");

    expect(screen.getByRole("menuitem", { name: "Remove repository…" })).toHaveFocus();

    await user.keyboard("{Escape}");

    expect(screen.queryByRole("menu")).not.toBeInTheDocument();
    expect(repo).toHaveFocus();
  });

  it("opens_session_actions_with_the_context_menu_key", async () => {
    const user = userEvent.setup();
    renderRail();
    screen.getByRole("button", { name: "Refactor login" }).focus();

    await user.keyboard("{ContextMenu}");

    expect(screen.getByRole("menu")).toBeInTheDocument();
  });

  it("opens_archive_action_when_right_clicking_an_observed_session", () => {
    agentsStore.set({
      observed: session({ id: "observed", kind: "Observed", title: "Terminal work", laneId: null, isLive: true })
    });
    renderRail();

    fireEvent.contextMenu(screen.getByRole("button", { name: "Terminal work" }));

    expect(screen.getByRole("menuitem", { name: "Archive session" })).toBeInTheDocument();
  });

  it("suppresses_the_native_menu_when_a_session_has_no_safe_action", () => {
    agentsStore.set({
      managed: session({ id: "managed", title: "Busy agent", repositoryId: null, laneId: null, status: "Running", isLive: true })
    });
    renderRail();
    const event = createEvent.contextMenu(screen.getByRole("button", { name: "Busy agent" }));

    fireEvent(screen.getByRole("button", { name: "Busy agent" }), event);

    expect(event.defaultPrevented).toBe(true);
  });
});
