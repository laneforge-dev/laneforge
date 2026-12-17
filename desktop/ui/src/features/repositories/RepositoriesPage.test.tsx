import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { isRepositoriesRoute } from "../../router/route";
import { resetNavigation, startNavigation } from "../../router/navigationService";
import { useRoute } from "../../router/useRoute";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentEventsStore, agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { connectFakeHost, type FakeRoutes } from "../../test/fakeHost";
import { changedFile, event, lane, session, snapshot } from "../../test/fixtures";
import { RepositoriesPage } from "./RepositoriesPage";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const api = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "2026-11-01T00:00:00Z" };
const web = { id: "repo-2", name: "web", path: "/code/web", baseBranch: "main", mainLaneId: "main-repo-2", registeredAt: "2026-11-01T00:00:00Z" };
const archivedAt = "2026-11-24T00:00:00Z";

function Harness() {
  const route = useRoute();
  return isRepositoriesRoute(route) ? <RepositoriesPage route={route} /> : null;
}

function agentRoutes(sessions: AgentSession[]): FakeRoutes {
  return Object.fromEntries(
    sessions.flatMap((entry) => [
      [`GET /api/agents/${entry.id}`, { body: entry }],
      [`GET /api/agents/${entry.id}/events`, { body: [event(1, { sessionId: entry.id, kind: "Prompt", text: `Prompt of ${entry.id}` })] }]
    ])
  );
}

function withSessions(sessions: AgentSession[], extra: FakeRoutes = {}) {
  agentsStore.set(Object.fromEntries(sessions.map((entry) => [entry.id, entry])));
  return connectFakeHost({ ...agentRoutes(sessions), ...extra });
}

function renderAt(hash: string) {
  window.location.hash = hash;
  resetNavigation();
  return render(
    <TooltipProvider>
      <Harness />
    </TooltipProvider>
  );
}

function tree() {
  return within(screen.getByRole("navigation", { name: "Repositories" }));
}

function pending(sessionId: string): PendingInput {
  return { id: `input-${sessionId}`, sessionId, kind: "Approval", createdAt: "2026-11-23T10:00:00Z" } as PendingInput;
}

describe("RepositoriesPage", () => {
  let stop: () => void = () => {};

  beforeEach(() => {
    window.localStorage.clear();
    connectFakeHost({});
    repositoriesStore.set([api, web]);
    agentsStore.set({});
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "main-repo-1", name: "main", branch: "main", kind: "Main", worktreePath: "/code/api", changedFiles: [changedFile("a.ts")] }),
          lane({ id: "lane-1", name: "lf/oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("a.ts"), changedFile("b.ts")] }),
          lane({ id: "lane-2", name: "lf/retry", branch: "lf/retry", worktreePath: "/lanes/api/retry", changedFiles: [] })
        ]
      }),
      "repo-2": snapshot({ repositoryId: "repo-2", lanes: [lane({ id: "lane-3", name: "lf/ui", branch: "lf/ui", worktreePath: "/lanes/web/ui" })] })
    });
    stop = startNavigation();
  });

  afterEach(() => {
    stop();
    agentsStore.set({});
    agentEventsStore.set({});
    radarStore.set({});
    repositoriesStore.set([]);
    pendingInputsStore.set([]);
    uiStore.set((current) => ({ ...current, newLane: null }));
  });

  it("lists_repositories_with_their_lanes_but_no_unregistered_folders", () => {
    withSessions([session({ id: "scratch", title: "Regex helper", repositoryId: "repo-gone", laneId: "lane-gone", cwd: "/tmp/regex" })]);

    renderAt("#/repositories");

    expect(tree().getByRole("button", { name: /^api\s*2\s*lanes/ })).toBeInTheDocument();
    expect(tree().getByRole("button", { name: /^web\s*1\s*lane/ })).toBeInTheDocument();
    const lanes = within(tree().getByRole("group", { name: "api" })).getAllByRole("button");
    expect(lanes.map((button) => button.textContent)).toEqual(["lf/oauth2 changed files, Idle", "lf/retry0 changed files, Idle", "New lane…"]);
    expect(tree().queryByRole("button", { name: /^main/ })).not.toBeInTheDocument();
    expect(tree().queryByText(/regex/i)).not.toBeInTheDocument();
    expect(tree().queryByRole("group", { name: "Active" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Add repository…" })).toBeInTheDocument();
  });

  it("offers_scanning_a_folder_from_add_repository", async () => {
    vi.spyOn(window, "prompt").mockReturnValue("/code");
    renderAt("#/repositories");

    await userEvent.click(screen.getByRole("button", { name: "Add repository…" }));
    expect(screen.getByRole("menuitem", { name: "Choose a repository…" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("menuitem", { name: "Scan a folder…" }));

    await waitFor(() => expect(uiStore.get().scanFolder).toEqual({ path: "/code" }));
    expect(window.prompt).toHaveBeenCalledWith("Absolute path of the folder to scan");
  });

  it("shows_the_all_repositories_radar_without_a_selection", () => {
    renderAt("#/repositories");

    expect(screen.getByRole("heading", { name: "Repositories" })).toBeInTheDocument();
    expect(tree().getByRole("button", { name: /^api/ })).not.toHaveAttribute("aria-current");
  });

  it("opens_the_radar_of_a_repository", async () => {
    renderAt("#/repositories");

    await userEvent.click(tree().getByRole("button", { name: /^web/ }));

    expect(window.location.hash).toBe("#/repositories/repo-2");
    expect(screen.getByRole("heading", { name: "web" })).toBeInTheDocument();
    expect(tree().getByRole("button", { name: /^web/ })).toHaveAttribute("aria-current", "page");
  });

  it("keeps_the_old_radar_route_working", () => {
    renderAt("#/radar/repo-2");

    expect(screen.getByRole("heading", { name: "web" })).toBeInTheDocument();
  });

  it("opens_an_empty_lane_with_its_header_and_marks_it", async () => {
    renderAt("#/repositories/repo-1");

    await userEvent.click(tree().getByRole("button", { name: /^lf\/oauth/ }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1");
    expect(tree().getByRole("button", { name: /^lf\/oauth/ })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("heading", { name: "lf/oauth" })).toBeInTheDocument();
    expect(screen.getByText("api · lf/oauth · from main · 2 changed files")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "No agent in this lane yet" })).toBeInTheDocument();
    expect(screen.getByRole("radio", { name: "Chat" })).toHaveAttribute("aria-checked", "true");
  });

  it("places_the_start_box_at_the_bottom_like_the_chat_composer", async () => {
    renderAt("#/repositories/repo-1");

    await userEvent.click(tree().getByRole("button", { name: /^lf\/oauth/ }));

    const composer = screen.getByLabelText("Start an agent in this lane").closest("form")!;
    const heading = screen.getByRole("heading", { name: "No agent in this lane yet" });
    expect(composer).toHaveClass("mx-[clamp(16px,2.5vw,32px)]", "mb-4", "flex-none");
    expect(composer).not.toContainElement(heading);
    expect(composer.previousElementSibling).toContainElement(heading);
    expect(within(composer).getByRole("button", { name: /^Start agent/ })).toBeDisabled();
    expect(within(composer).getByRole("button", { name: "Attach files" })).toBeInTheDocument();
    expect(within(composer).getByLabelText("Permission mode")).toBeInTheDocument();
  });

  it("switches_between_chat_and_diff", async () => {
    renderAt("#/repositories/repo-1/lanes/lane-1");

    await userEvent.click(screen.getByRole("radio", { name: "Diff" }));
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?view=diff");
    expect(screen.queryByRole("heading", { name: "No agent in this lane yet" })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole("radio", { name: "Chat" }));
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1");
  });

  it("shows_a_lane_with_one_run_as_its_chat_with_a_prompt_box", async () => {
    withSessions([session({ id: "a1", title: "OAuth flow", cwd: "/lanes/api/oauth", laneId: "lane-1" })]);

    renderAt("#/repositories/repo-1/lanes/lane-1");

    expect(await screen.findByText("Prompt of a1")).toBeInTheDocument();
    expect(screen.queryByRole("separator", { name: /^Run 1/ })).not.toBeInTheDocument();
    expect(screen.getByRole("textbox")).toBeInTheDocument();
  });

  it("shows_several_runs_as_one_chat_with_earlier_runs_collapsed_until_opened", async () => {
    const fetcher = withSessions([
      session({ id: "a1", title: "First try", cwd: "/lanes/api/oauth", laneId: "lane-1", createdAt: "2026-11-20T10:00:00Z" }),
      session({ id: "a2", title: "Second try", cwd: "/lanes/api/oauth", laneId: "lane-1", createdAt: "2026-11-21T10:00:00Z" }),
      session({ id: "a3", title: "Third try", cwd: "/lanes/api/oauth", laneId: "lane-1", createdAt: "2026-11-22T10:00:00Z" })
    ]);
    const eventCalls = (id: string) => fetcher.mock.calls.filter(([url]) => String(url).includes(`/api/agents/${id}/events`)).length;

    renderAt("#/repositories/repo-1/lanes/lane-1");

    expect(await screen.findByText("Prompt of a3")).toBeInTheDocument();
    expect(screen.queryByText("Prompt of a1")).not.toBeInTheDocument();
    expect(eventCalls("a1")).toBe(0);
    expect(eventCalls("a2")).toBe(0);
    const runs = screen.getAllByRole("button", { expanded: false }).filter((button) => /^Run \d/.test(button.textContent ?? ""));
    expect(runs.map((button) => button.textContent?.split(" · ")[0])).toEqual(["Run 1", "Run 2"]);
    expect(screen.getByRole("separator", { name: /^Run 3/ })).toBeInTheDocument();

    await userEvent.click(runs[0]);

    expect(await screen.findByText("Prompt of a1")).toBeInTheDocument();
    expect(runs[0]).toHaveAttribute("aria-expanded", "true");
    expect(eventCalls("a1")).toBe(1);
    expect(eventCalls("a2")).toBe(0);
    expect(screen.getByRole("heading", { name: "Third try" })).toBeInTheDocument();
  });

  it("shows_the_main_lane_only_with_imported_sessions_and_read_only", async () => {
    withSessions([session({ id: "imported", kind: "Observed", title: "Terminal work", cwd: "/code/api", laneId: "main-repo-1", isLive: false })]);

    renderAt("#/repositories");
    await userEvent.click(tree().getByRole("button", { name: /^main/ }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/main-repo-1");
    expect(await screen.findByText("Prompt of imported")).toBeInTheDocument();
    expect(screen.getByText(/^Read only\./)).toBeInTheDocument();
    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Continue/ })).not.toBeInTheDocument();
    expect(screen.getByText("api · main (main checkout) · 1 changed file")).toBeInTheDocument();
  });

  it("lists_active_lanes_across_repositories_waiting_then_running_then_unread", () => {
    withSessions([
      session({ id: "unread", cwd: "/lanes/api/retry", laneId: "lane-2", lastResponseSequence: 4, reviewedSequence: 1 }),
      session({ id: "running", repositoryId: "repo-2", cwd: "/lanes/web/ui", laneId: "lane-3", status: "Running" }),
      session({ id: "waiting", cwd: "/lanes/api/oauth", laneId: "lane-1" })
    ]);
    pendingInputsStore.set([pending("waiting")]);

    renderAt("#/repositories");

    const active = within(tree().getByRole("group", { name: "Active" })).getAllByRole("button");
    expect(active.map((button) => button.textContent)).toEqual([
      "lf/oauthapi, Waiting for you",
      "lf/uiweb, Running",
      "lf/retryapi, Response ready"
    ]);
  });

  it("hides_archived_lanes_until_show_archived_is_on", async () => {
    withSessions([session({ id: "old", cwd: "/lanes/api/retry", laneId: "lane-2", archivedAt })]);

    renderAt("#/repositories");
    expect(tree().queryByRole("button", { name: /^lf\/retry/ })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole("checkbox", { name: "Show archived" }));

    expect(tree().getByRole("button", { name: /^lf\/retry.*archived/ })).toBeInTheDocument();
  });

  it("archives_every_run_of_a_lane_from_the_context_menu", async () => {
    const runs = [
      session({ id: "a1", cwd: "/lanes/api/oauth", laneId: "lane-1", isLive: false }),
      session({ id: "a2", cwd: "/lanes/api/oauth", laneId: "lane-1", isLive: false })
    ];
    const fetcher = withSessions(runs, {
      "POST /api/agents/a1/archive": { body: { ...runs[0], archivedAt, revision: 1 } },
      "POST /api/agents/a2/archive": { body: { ...runs[1], archivedAt, revision: 1 } }
    });

    renderAt("#/repositories");
    fireEvent.contextMenu(tree().getByRole("button", { name: /^lf\/oauth/ }));
    await userEvent.click(screen.getByRole("menuitem", { name: "Archive lane" }));

    await waitFor(() => expect(tree().queryByRole("button", { name: /^lf\/oauth/ })).not.toBeInTheDocument());
    const archived = fetcher.mock.calls.map(([url, init]) => `${init?.method} ${new URL(String(url)).pathname}`).filter((call) => call.startsWith("POST"));
    expect(archived.sort()).toEqual(["POST /api/agents/a1/archive", "POST /api/agents/a2/archive"]);
  });

  it("archives_an_empty_lane_from_the_context_menu", async () => {
    const current = radarStore.get()["repo-1"];
    const archivedSnapshot = {
      ...current,
      lanes: current.lanes.map((candidate) => (candidate.id === "lane-2" ? { ...candidate, archivedAt } : candidate))
    };
    const fetcher = withSessions([], {
      "POST /api/repos/repo-1/lanes/lane-2/archive": { body: archivedSnapshot.lanes.find((candidate) => candidate.id === "lane-2") },
      "GET /api/repos/repo-1/radar": { body: archivedSnapshot }
    });

    renderAt("#/repositories");
    fireEvent.contextMenu(tree().getByRole("button", { name: /^lf\/retry/ }));
    await userEvent.click(screen.getByRole("menuitem", { name: "Archive lane" }));

    await waitFor(() => expect(tree().queryByRole("button", { name: /^lf\/retry/ })).not.toBeInTheDocument());
    expect(fetcher.mock.calls.some(([url, init]) => init?.method === "POST" && new URL(String(url)).pathname.endsWith("/lane-2/archive"))).toBe(true);
  });

  it("filters_repositories_and_lanes_by_search", async () => {
    renderAt("#/repositories");

    await userEvent.type(screen.getByRole("searchbox", { name: "Search repositories and lanes" }), "retry");

    expect(tree().getByRole("button", { name: /^lf\/retry/ })).toBeInTheDocument();
    expect(tree().queryByRole("button", { name: /^lf\/oauth/ })).not.toBeInTheDocument();
    expect(tree().queryByRole("button", { name: /^web/ })).not.toBeInTheDocument();

    await userEvent.clear(screen.getByRole("searchbox", { name: "Search repositories and lanes" }));
    await userEvent.type(screen.getByRole("searchbox", { name: "Search repositories and lanes" }), "web");
    expect(tree().getByRole("button", { name: /^lf\/ui/ })).toBeInTheDocument();
  });

  it("redirects_a_session_link_to_its_lane", async () => {
    withSessions([session({ id: "a1", cwd: "/lanes/api/oauth", laneId: "lane-1" })]);

    renderAt("#/sessions/a1?event=1");

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?run=a1&event=1"));
    expect(tree().getByRole("button", { name: /^lf\/oauth/ })).toHaveAttribute("aria-current", "page");
  });

  it("refreshes_the_radar_before_redirecting_to_a_lane_it_does_not_know_yet", async () => {
    const fresh = session({ id: "fresh", cwd: "/lanes/api/fresh", laneId: "lane-fresh" });
    withSessions([fresh], {
      "GET /api/repos/repo-1/radar": {
        body: snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-fresh", name: "lf/fresh", branch: "lf/fresh", worktreePath: "/lanes/api/fresh" })] })
      }
    });

    renderAt("#/sessions/fresh");

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-fresh?run=fresh"));
  });

  it("names_a_lane_by_its_folder_until_the_radar_knows_it", async () => {
    withSessions([session({ id: "fresh", cwd: "/lanes/api/fresh", laneId: "lane-fresh" })]);
    renderAt("#/repositories/repo-1/lanes/lane-fresh?event=1");
    expect(await screen.findByRole("heading", { name: "fresh" })).toBeInTheDocument();

    act(() =>
      radarStore.set((current) => ({
        ...current,
        "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-fresh", name: "lf/fresh", branch: "lf/fresh", worktreePath: "/lanes/api/fresh" })] })
      }))
    );

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-fresh?event=1"));
    expect(screen.getByRole("heading", { name: "lf/fresh" })).toBeInTheDocument();
  });

  it("redirects_an_old_agent_link_that_is_not_loaded_yet", async () => {
    connectFakeHost(agentRoutes([session({ id: "late", cwd: "/code/api", laneId: "main-repo-1" })]));

    renderAt("#/agent/late");

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/main-repo-1?run=late"));
  });

  it("offers_to_add_the_repository_of_an_unregistered_session", async () => {
    const scratch = session({ id: "scratch", repositoryId: "repo-gone", laneId: "lane-gone", cwd: "/tmp/regex" });
    const fetcher = withSessions([scratch], {
      "POST /api/repos": { body: { id: "repo-3", name: "regex", path: "/tmp/regex", baseBranch: "main", mainLaneId: "main-repo-3", registeredAt: "" } },
      "GET /api/repos/repo-3/radar": { body: snapshot({ repositoryId: "repo-3" }) }
    });

    renderAt("#/sessions/scratch");

    expect(screen.getByRole("heading", { name: "Add this repository to open it" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Add repository and import" }));

    await waitFor(() => expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(true));
    const call = fetcher.mock.calls.find(([, init]) => init?.method === "POST");
    expect(JSON.parse(String(call?.[1]?.body))).toMatchObject({ path: "/tmp/regex" });
  });

  it("offers_to_import_a_session_from_a_registered_repository_that_was_not_imported", async () => {
    const terminal = session({ id: "terminal", kind: "Observed", repositoryId: "repo-gone", laneId: "lane-gone", cwd: "/code/api", externalSessionId: "ext-1" });
    const fetcher = withSessions([terminal], {
      "POST /api/session-imports": { body: { imported: [{ ...terminal, repositoryId: "repo-1", laneId: "main-repo-1", revision: terminal.revision + 1 }], skipped: [] } }
    });

    renderAt("#/sessions/terminal");

    expect(screen.getByRole("heading", { name: "Import this session to open it" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Import session" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/main-repo-1?run=terminal"));
    const call = fetcher.mock.calls.find(([url, init]) => init?.method === "POST" && String(url).endsWith("/api/session-imports"));
    expect(JSON.parse(String(call?.[1]?.body))).toEqual({ sessions: [{ agentId: "claude-code", externalSessionId: "ext-1" }] });
  });

  it.each(["#/diff/repo-1/lane-1", `#/commit/repo-1/lane-1/${"a".repeat(40)}`, `#/stash/repo-1/lane-1/${"b".repeat(40)}`])("keeps_old_lane_route_%s_working_and_expands_its_repository", (hash) => {
    window.localStorage.setItem("laneforge.repositories.collapsed", JSON.stringify(["repo-1"]));

    renderAt(hash);

    expect(tree().getByRole("button", { name: /^lf\/oauth/ })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("radio", { name: "Diff" })).toHaveAttribute("aria-checked", "true");
  });

  it("toggles_lanes_and_remembers_it", async () => {
    renderAt("#/repositories");

    await userEvent.click(tree().getByRole("button", { name: "Collapse api" }));

    expect(tree().queryByRole("group", { name: "api" })).not.toBeInTheDocument();
    expect(window.localStorage.getItem("laneforge.repositories.collapsed")).toContain("repo-1");
  });

  it("expands_and_collapses_from_the_keyboard", () => {
    renderAt("#/repositories");
    const repository = tree().getByRole("button", { name: /^api/ });
    repository.focus();

    fireEvent.keyDown(repository, { key: "ArrowLeft" });
    expect(tree().queryByRole("group", { name: "api" })).not.toBeInTheDocument();

    fireEvent.keyDown(repository, { key: "ArrowRight" });
    expect(tree().getByRole("group", { name: "api" })).toBeInTheDocument();

    fireEvent.keyDown(repository, { key: "ArrowDown" });
    expect(tree().getByRole("button", { name: /^lf\/oauth/ })).toHaveFocus();

    fireEvent.keyDown(document.activeElement!, { key: "ArrowLeft" });
    expect(repository).toHaveFocus();
  });

  it("offers_remove_repository_and_delete_lane_on_right_click", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/deletion": {
        body: { laneId: "lane-1", isMain: false, worktreePath: "/lanes/api/oauth", branch: "lf/oauth", canRemoveWorktree: true, pending: false, runs: [] }
      }
    });
    renderAt("#/repositories");

    fireEvent.contextMenu(tree().getByRole("button", { name: /^lf\/oauth/ }));
    expect(screen.getByRole("menuitem", { name: "Archive lane" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("menuitem", { name: "Delete lane…" }));
    expect(screen.getByRole("alertdialog", { name: "Delete lf/oauth?" })).toBeInTheDocument();
    expect(await screen.findByRole("checkbox", { name: /Delete the worktree and branch lf\/oauth/ })).toBeChecked();
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));

    fireEvent.contextMenu(tree().getByRole("button", { name: /^api/ }));
    await userEvent.click(screen.getByRole("menuitem", { name: "Remove repository…" }));
    expect(screen.getByRole("alertdialog")).toHaveTextContent("api");
  });

  it("shows_a_deleting_lane_and_cancels_its_deletion", async () => {
    let cancelled = false;
    withSessions([session({ id: "s1", repositoryId: "repo-1", cwd: "/lanes/api/oauth", laneId: "lane-1", status: "Running", deletionPending: true })], {
      "DELETE /api/repos/repo-1/lanes/lane-1/deletion": () => {
        cancelled = true;
        return { status: 204 };
      },
      "GET /api/agents": { body: { sessions: [], next: null } }
    });
    renderAt("#/repositories");

    const row = tree().getByRole("button", { name: /^lf\/oauth.*Deleting/ });
    fireEvent.contextMenu(row);
    expect(screen.queryByRole("menuitem", { name: "Delete lane…" })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("menuitem", { name: "Cancel deletion" }));

    await waitFor(() => expect(cancelled).toBe(true));
  });

  it("deletes_all_lanes_of_a_repository_and_reports_partial_failures", async () => {
    const requests: string[] = [];
    withSessions([], {
      "POST /api/repos/repo-1/lanes/lane-1/deletion": (init) => {
        requests.push(`lane-1 ${String(init?.body)}`);
        return { body: { deletionId: "deletion-1", status: "Deleting" } };
      },
      "POST /api/repos/repo-1/lanes/lane-2/deletion": () => ({ status: 409, body: { title: "Conflict", detail: "Codex still has the thread open.", errorCode: "Lane.Busy" } }),
      "GET /api/agents": { body: { sessions: [], next: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot({ repositoryId: "repo-1", lanes: [] }) }
    });
    renderAt("#/repositories");

    fireEvent.contextMenu(tree().getByRole("button", { name: /^api/ }));
    await userEvent.click(screen.getByRole("menuitem", { name: "Delete all lanes…" }));
    const dialog = screen.getByRole("alertdialog", { name: "Delete all 2 lanes in api?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Delete 2 lanes" }));

    await waitFor(() => expect(requests).toEqual(['lane-1 {"mode":"WhenIdle","removeWorktree":true,"removeAgentFiles":false}']));
    await waitFor(() =>
      expect(toast.error).toHaveBeenCalledWith("Deleted 1 of 2 lanes", { description: "lf/retry: Codex still has the thread open." })
    );
  });

  it("offers_new_lane_under_each_repository_and_in_its_menu", async () => {
    renderAt("#/repositories");

    await userEvent.click(within(tree().getByRole("group", { name: "api" })).getByRole("button", { name: "New lane…" }));
    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-1" });

    fireEvent.contextMenu(tree().getByRole("button", { name: /^web/ }));
    await userEvent.click(screen.getByRole("menuitem", { name: "New lane…" }));
    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-2" });
  });

  it("starts_an_agent_in_an_empty_lane_without_a_new_worktree", async () => {
    const fresh = session({ id: "fresh", cwd: "/lanes/api/oauth", laneId: "lane-1" });
    const fetcher = connectFakeHost({ ...agentRoutes([fresh]), "POST /api/agents": { status: 201, body: fresh } });
    renderAt("#/repositories/repo-1/lanes/lane-1");

    await userEvent.type(screen.getByLabelText("Start an agent in this lane"), "Finish the OAuth flow");
    await userEvent.click(screen.getByRole("button", { name: /^Start agent/ }));

    const request = fetcher.mock.calls.find(([url, init]) => String(url).endsWith("/api/agents") && init?.method === "POST");
    expect(JSON.parse(String(request?.[1]?.body))).toEqual({ laneId: "lane-1", prompt: "Finish the OAuth flow", mode: "acceptEdits" });
    expect(await screen.findByText("Prompt of fresh")).toBeInTheDocument();
  });

  it("starts_an_agent_in_an_empty_lane_with_enter_like_the_chat", async () => {
    const fresh = session({ id: "fresh", cwd: "/lanes/api/oauth", laneId: "lane-1" });
    const fetcher = connectFakeHost({ ...agentRoutes([fresh]), "POST /api/agents": { status: 201, body: fresh } });
    renderAt("#/repositories/repo-1/lanes/lane-1");
    const box = screen.getByLabelText("Start an agent in this lane");

    await userEvent.type(box, "First line{Shift>}{Enter}{/Shift}second line");
    expect(box).toHaveValue("First line\nsecond line");
    await userEvent.selectOptions(screen.getByLabelText("Permission mode"), "plan");
    await userEvent.type(box, "{Enter}");

    const request = fetcher.mock.calls.find(([url, init]) => String(url).endsWith("/api/agents") && init?.method === "POST");
    expect(JSON.parse(String(request?.[1]?.body))).toEqual({ laneId: "lane-1", prompt: "First line\nsecond line", mode: "plan" });
  });

  it("shows_why_an_agent_could_not_start_in_a_lane", async () => {
    connectFakeHost({
      "POST /api/agents": { status: 409, body: { title: "Lane is busy", detail: "An agent is still running in lane 'oauth'.", errorCode: "Lane.Busy" } }
    });
    renderAt("#/repositories/repo-1/lanes/lane-1");

    await userEvent.type(screen.getByLabelText("Start an agent in this lane"), "Again");
    await userEvent.click(screen.getByRole("button", { name: /^Start agent/ }));

    expect(await screen.findByRole("alert")).toHaveTextContent("An agent is still running in lane 'oauth'.");
  });
});
