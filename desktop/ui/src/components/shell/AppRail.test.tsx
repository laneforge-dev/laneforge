import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { Route } from "../../router/route";
import { pendingInputsStore } from "../../state/pendingInputs";
import type { ApiClient } from "../../api/apiClient";
import { agentsStore, hostStore, radarStore, repositoriesStore } from "../../state/stores";
import { session, snapshot } from "../../test/fixtures";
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

function renderRail(route: Route = { name: "cockpit" }) {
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
  });

  it("shows_only_links_in_order", () => {
    renderRail();

    const labels = within(screen.getByRole("navigation", { name: "Main" }))
      .getAllByRole("button")
      .map((button) => button.textContent?.replace(/\d+\s*waiting$/, "").trim());

    expect(labels).toEqual(["Cockpit", "Needs you", "Repositories", "Costs", "Optimization", "Limits", "Settings"]);
    expect(screen.getByRole("button", { name: "Cockpit" })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("button", { name: /Needs you\s*1\s*waiting/ })).toBeInTheDocument();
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

  it("counts_unread_responses_in_needs_you_badge", () => {
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api", laneId: "main-repo-1" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", laneId: "main-repo-1", lastResponseSequence: 5 }),
      "agent-3": session({ id: "agent-3", title: "Docs", cwd: "/code/api", laneId: "main-repo-1", lastResponseSequence: 5, reviewedSequence: 5 }),
      "agent-4": session({ id: "agent-4", title: "Elsewhere", cwd: "/elsewhere", repositoryId: "repo-gone", laneId: "lane-gone", lastResponseSequence: 5 })
    });

    renderRail();

    expect(screen.getByRole("button", { name: /Needs you\s*2\s*waiting/ })).toBeInTheDocument();
  });

  it.each<[Route, string, "page" | null]>([
    [{ name: "session", id: "agent-1" }, "Repositories", null],
    [{ name: "repositories", repositoryId: null }, "Repositories", "page"],
    [{ name: "repositories", repositoryId: "repo-1" }, "Repositories", null],
    [{ name: "lane", repositoryId: "repo-1", laneId: "lane-1", view: "chat", path: null }, "Repositories", null],
    [{ name: "revision", repositoryId: "repo-1", laneId: "lane-1", kind: "commit", sha: "a".repeat(40), path: null }, "Repositories", null]
  ])("marks_the_page_link_for_%o", (route, label, current) => {
    renderRail(route);

    const link = screen.getByRole("button", { name: label });
    expect(link.getAttribute("aria-current")).toBe(current);
    expect(link).toHaveClass("text-text");
  });

  it("opens_repositories", async () => {
    renderRail();

    await userEvent.click(screen.getByRole("button", { name: "Repositories" }));
    expect(window.location.hash).toBe("#/repositories");
  });

  it("shows_label_and_shortcut_in_tooltips", async () => {
    renderRail();

    await userEvent.hover(screen.getByRole("button", { name: "Repositories" }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent(/Repositories\s*(⌘R|Ctrl\+R)/);
  });

  it("shows_usage_links_without_a_group_header", async () => {
    renderRail({ name: "limits" });

    expect(screen.queryByRole("button", { name: "Usage section" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Limits" })).toHaveAttribute("aria-current", "page");
    await userEvent.click(screen.getByRole("button", { name: "Costs" }));

    expect(window.location.hash).toBe("#/costs");
  });

  it("moves_focus_with_arrow_keys", () => {
    renderRail();

    const cockpit = screen.getByRole("button", { name: "Cockpit" });
    cockpit.focus();
    fireEvent.keyDown(cockpit, { key: "ArrowDown" });
    expect(screen.getByRole("button", { name: /^Needs you/ })).toHaveFocus();

    fireEvent.keyDown(document.activeElement!, { key: "End" });
    expect(screen.getByRole("button", { name: "Settings" })).toHaveFocus();
  });
});
