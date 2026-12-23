import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { toast } from "sonner";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { PendingInput } from "../../api/types/pendingInputs";
import { settleMs } from "../../lib/useSettled";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import { agentEventsStore, agentsLoadedStore, agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { changedFile, event, lane, session, snapshot } from "../../test/fixtures";
import { normaliseHash } from "../../router/useRoute";
import { HomePage } from "./HomePage";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "2026-11-01T00:00:00Z" };

function approval(sessionId: string, overrides: Partial<PendingInput> = {}): PendingInput {
  return {
    id: "input-1",
    sessionId,
    kind: "Approval",
    source: "Managed",
    status: "Open",
    title: "Run integration tests?",
    detail: null,
    reason: null,
    toolName: "Bash",
    toolUseId: null,
    toolInput: JSON.stringify({ command: "dotnet test --filter OAuth" }),
    questions: [],
    laneId: "lane-oauth",
    action: "RunCommand",
    workingDirectory: null,
    canAllowForSession: true,
    isSubagent: false,
    createdAt: new Date().toISOString(),
    resolvedAt: null,
    decision: null,
    ...overrides
  };
}

function rowNames(): string[] {
  return screen.getAllByRole("listitem").filter((item) => item.hasAttribute("data-lane-row")).map((item) => item.querySelector("[data-lane-name]")?.textContent ?? "");
}

async function settle() {
  await act(() => new Promise((resolve) => setTimeout(resolve, settleMs + 50)));
}

describe("HomePage", () => {
  let sent: unknown[] = [];
  let answers: unknown[] = [];

  beforeEach(() => {
    sent = [];
    answers = [];
    window.localStorage.clear();
    window.location.hash = "";
    repositoriesStore.set([repository]);
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "lane-oauth", name: "oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("src/auth.ts"), changedFile("src/token.ts")] }),
          lane({ id: "lane-latency", name: "latency", branch: "lf/latency", worktreePath: "/lanes/api/latency", changedFiles: [changedFile("src/auth.ts")] }),
          lane({ id: "lane-ready", name: "ready", branch: "lf/ready", worktreePath: "/lanes/api/ready" }),
          lane({ id: "lane-archived", name: "archived", branch: "lf/archived", worktreePath: "/lanes/api/archived", archivedAt: "2026-11-02T00:00:00Z" })
        ],
        overlaps: [
          {
            path: "src/auth.ts",
            risk: "Low",
            summary: { code: "Overlap.Low", text: "Both lanes edit auth.", values: {} },
            lanes: [
              { laneId: "lane-oauth", laneName: "oauth", changeKind: "Modified", committed: true, uncommitted: false },
              { laneId: "lane-latency", laneName: "latency", changeKind: "Modified", committed: true, uncommitted: false }
            ]
          }
        ]
      })
    });
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "OAuth refresh", cwd: "/lanes/api/oauth", laneId: "lane-oauth", status: "Idle" }),
      "agent-2": session({ id: "agent-2", title: "Startup latency", cwd: "/lanes/api/latency", laneId: "lane-latency", status: "Running" }),
      "agent-5": session({ id: "agent-5", title: "Ready", cwd: "/lanes/api/ready", laneId: "lane-ready", status: "Idle", reviewedSequence: 2, lastResponseSequence: 9 })
    });
    agentsLoadedStore.set(true);
    pendingInputsStore.set([approval("agent-1")]);
    agentEventsStore.set({});
    connectFakeHost({
      "GET /api/agents/agent-1/events": { body: [event(1, { sessionId: "agent-1", kind: "Text", text: "The fix is ready." })] },
      "GET /api/agents/agent-2/events": { body: [event(1, { sessionId: "agent-2", kind: "Text", text: "Measuring startup." })] },
      "GET /api/agents/agent-5/events": { body: [] },
      "POST /api/agents/agent-2/messages": (init) => {
        sent.push(JSON.parse(String(init?.body)));
        return { body: session({ id: "agent-2", title: "Startup latency", cwd: "/lanes/api/latency", laneId: "lane-latency", status: "Running" }) };
      },
      "POST /api/pending-inputs/input-1/answer": (init) => {
        answers.push(JSON.parse(String(init?.body)));
        return { body: { ...approval("agent-1"), status: "Answered" } };
      }
    });
  });

  afterEach(() => {
    agentsStore.set({});
    agentsLoadedStore.set(false);
    repositoriesStore.set([]);
    radarStore.set({});
    pendingInputsStore.set([]);
    uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
  });

  it("explains_changed_files_last_activity_and_waiting_time_in_tooltips", async () => {
    radarStore.set((current) => ({
      "repo-1": {
        ...current["repo-1"],
        lanes: current["repo-1"].lanes.map((candidate) =>
          candidate.id === "lane-oauth" ? { ...candidate, changedFiles: [{ ...changedFile("src/auth.ts"), additions: 12, deletions: 4 }] } : candidate
        )
      }
    }));
    render(<HomePage />);
    const oauth = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-oauth"]')!;

    await userEvent.hover(oauth.querySelector<HTMLElement>("[data-row-files]")!);
    expect(await screen.findByRole("tooltip")).toHaveTextContent("1 changed file · +12 −4");

    await userEvent.unhover(oauth.querySelector<HTMLElement>("[data-row-files]")!);
    await userEvent.hover(oauth.querySelector<HTMLElement>("[data-row-age]")!);
    await waitFor(() => expect(screen.getByRole("tooltip")).toHaveTextContent(/^Last activity .+ · .+\d{1,2}:\d{2}/));

    await userEvent.unhover(oauth.querySelector<HTMLElement>("[data-row-age]")!);
    await userEvent.hover(oauth.querySelector<HTMLElement>("[data-waiting-badge]")!);
    await waitFor(() => expect(screen.getByRole("tooltip")).toHaveTextContent(/^Waiting since \d{1,2}:\d{2}/));
  });

  it("lists_a_lane_stuck_in_a_merge_in_needs_you_and_shows_the_merge_on_its_row", () => {
    radarStore.set((current) => ({
      "repo-1": {
        ...current["repo-1"],
        lanes: [
          ...current["repo-1"].lanes,
          lane({ id: "lane-tokens", name: "Auth tokens", branch: "lf/tokens", worktreePath: "/lanes/api/tokens", operation: "Merge", conflictCount: 1 })
        ]
      }
    }));

    render(<HomePage />);

    expect(screen.getByText("4 lanes · 2 need you")).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: "Needs you" })).not.toBeInTheDocument();
    const row = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-tokens"]')!;
    expect(within(row).getByRole("button", { name: "1 thing needs you: Conflict: Merge conflict · 1 file" })).toHaveAttribute("data-lane-attention");
    expect(row.querySelector("[data-row-conflict]")).toHaveTextContent(/^Merge conflict$/);
    expect(row.querySelector("[data-lane-conflict]")).toBeInTheDocument();
    expect(row).not.toHaveTextContent("Idle");
  });

  it("shows_no_counts_until_every_repository_and_session_is_loaded", async () => {
    repositoriesStore.set([repository, { ...repository, id: "repo-2", name: "web", path: "/code/web", mainLaneId: "main-repo-2" }]);
    render(<HomePage />);

    expect(rowNames()).toEqual(["oauth", "latency", "ready"]);
    expect(screen.queryByText(/lanes · .*needs? you/)).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: /^Filter/ }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    expect(await screen.findByRole("menuitemcheckbox", { name: "Running" })).toBeInTheDocument();

    act(() => radarStore.set((current) => ({ ...current, "repo-2": snapshot({ repositoryId: "repo-2" }) })));
    expect(screen.getByText("3 lanes · 1 needs you")).toBeInTheDocument();

    act(() => agentsLoadedStore.set(false));
    expect(screen.queryByText(/nothing needs you|needs you$/)).not.toBeInTheDocument();
  });

  it("does_not_warn_about_an_overlap_with_an_archived_lane", () => {
    radarStore.set((current) => ({
      "repo-1": {
        ...current["repo-1"],
        lanes: current["repo-1"].lanes.map((candidate) => (candidate.id === "lane-latency" ? { ...candidate, archivedAt: "2026-12-01T00:00:00Z" } : candidate))
      }
    }));
    render(<HomePage />);

    const oauth = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-oauth"]')!;
    expect(within(oauth).queryByLabelText(/^Overlaps with/)).not.toBeInTheDocument();
    expect(document.querySelector('[data-lane-row="repo-1:lane-latency"]')).not.toBeInTheDocument();
  });

  it("offers_no_overlap_to_open_when_the_other_lane_is_archived", () => {
    radarStore.set((current) => ({
      "repo-1": {
        ...current["repo-1"],
        lanes: current["repo-1"].lanes.map((candidate) => (candidate.id === "lane-oauth" ? { ...candidate, archivedAt: "2026-12-01T00:00:00Z" } : candidate))
      }
    }));
    render(<HomePage />);

    const latency = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-latency"]')!;
    expect(latency.querySelector("[data-lane-attention]")).not.toBeInTheDocument();
    fireEvent.click(within(latency).getByRole("button", { name: /^latency/ }));
    expect(screen.getByRole("complementary", { name: "Lane latency" }).querySelector("[data-overlap-card]")).not.toBeInTheDocument();
  });

  it("keeps_loading_while_the_agents_are_not_loaded_and_no_lane_is_known", () => {
    agentsLoadedStore.set(false);
    agentsStore.set({});
    pendingInputsStore.set([]);
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [] }) });
    render(<HomePage />);

    expect(screen.getByRole("status", { name: "Loading lanes" })).toBeInTheDocument();
    act(() => agentsLoadedStore.set(true));
    expect(screen.getByText("No lanes yet")).toBeInTheDocument();
  });

  it("shows_the_age_only_once_in_a_row", () => {
    render(<HomePage />);

    const oauth = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-oauth"]')!;
    expect(oauth.querySelector("[data-lane-attention] > [aria-hidden=true]:not(svg)")).toBeNull();
    expect(oauth.querySelectorAll("[data-row-age]")).toHaveLength(1);
  });

  it("lists_lanes_grouped_by_repository_with_waiting_first", () => {
    render(<HomePage />);

    expect(screen.getByRole("heading", { name: "Home" })).toBeInTheDocument();
    expect(screen.getByText("3 lanes · 1 needs you")).toBeInTheDocument();
    expect(screen.getByRole("list", { name: "Lanes in api" })).toBeInTheDocument();
    expect(rowNames()).toEqual(["oauth", "latency", "ready"]);
    const oauth = screen.getByRole("button", { name: /^oauth.*Approve a command/ });
    expect(oauth).toHaveTextContent("2 files");
    expect(within(oauth).getByLabelText("Overlaps with latency")).toBeInTheDocument();
  });

  it("keeps_the_row_order_while_the_pointer_is_over_the_list_and_sorts_after_it_leaves", async () => {
    const user = userEvent.setup();
    render(<HomePage />);
    const before = rowNames();
    expect(before).toEqual(["oauth", "latency", "ready"]);

    await user.hover(document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-ready"]')!);
    act(() => {
      pendingInputsStore.set([]);
      radarStore.set((current) => ({
        "repo-1": { ...current["repo-1"], lanes: [...current["repo-1"].lanes, lane({ id: "lane-added", name: "added", branch: "lf/added", worktreePath: "/lanes/api/added" })] }
      }));
    });
    expect(rowNames()).toEqual([...before, "added"]);
    fireEvent.keyDown(document.body, { key: "j" });
    expect(screen.getByRole("button", { name: /^oauth/ })).toHaveAttribute("aria-current", "true");

    await user.hover(screen.getByRole("heading", { name: "Home" }));
    expect(rowNames()).toEqual(["latency", "ready", "added", "oauth"]);
  });

  it("shows_what_needs_you_on_each_lane_row_and_opens_it_from_there", async () => {
    render(<HomePage />);

    const oauth = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-oauth"]')!;
    const latency = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-latency"]')!;
    const ready = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-ready"]')!;
    expect(within(oauth).getByRole("button", { name: /^1 thing needs you: Approval: / })).toBeInTheDocument();
    expect(ready.querySelector("[data-lane-attention]")).not.toBeInTheDocument();
    fireEvent.click(within(latency).getByRole("button", { name: "1 thing needs you: Overlap: 1 shared file" }));

    expect(screen.getByRole("complementary", { name: "Lane latency" })).toBeInTheDocument();
    await waitFor(() => expect(screen.getByRole("button", { name: /^latency.*Running/ })).toHaveFocus());
  });

  it("counts_the_same_lanes_as_needing_you_in_the_header_the_scope_filter_and_n", async () => {
    const current = radarStore.get()["repo-1"];
    radarStore.set({
      "repo-1": { ...current, lanes: current.lanes.map((item) => (item.id === "lane-ready" ? { ...item, baseConflictFiles: ["src/app.ts"] } : item)) }
    });
    render(<HomePage />);

    expect(screen.getByText("3 lanes · 2 need you")).toBeInTheDocument();
    fireEvent.keyDown(document.body, { key: "n" });
    expect(screen.getByRole("button", { name: /^oauth/ })).toHaveAttribute("aria-current", "true");
    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: /^Needs you\s*2$/ }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(rowNames()).toEqual(["oauth", "ready"]));
  });

  it("counts_a_lane_with_several_requests_once_in_the_header", () => {
    pendingInputsStore.set([approval("agent-1"), approval("agent-1", { id: "input-2" })]);
    render(<HomePage />);

    expect(screen.getByText("3 lanes · 1 needs you")).toBeInTheDocument();
  });

  it("tells_when_the_selected_lane_has_no_agent_and_shows_no_back_arrow", () => {
    agentsStore.set({});
    pendingInputsStore.set([]);
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^latency/ }));

    const panel = screen.getByRole("complementary", { name: "Lane latency" });
    expect(within(panel).queryByText("No agent in this lane yet")).not.toBeInTheDocument();
    expect(panel).not.toHaveTextContent("Send a message");
    expect(screen.queryByRole("button", { name: /^Back/ })).not.toBeInTheDocument();
  });

  it("shows_one_open_diff_on_the_overlap_card_that_opens_the_shared_file_of_the_selected_lane", () => {
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));

    const panel = screen.getByRole("complementary", { name: "Lane oauth" });
    const card = panel.querySelector<HTMLElement>("[data-overlap-card]")!;
    expect(within(card).getByText("Overlap")).not.toHaveClass("uppercase");
    expect(within(card).queryByText(/↔/)).not.toBeInTheDocument();
    expect(within(panel).getAllByRole("button", { name: "Open diff" })).toHaveLength(1);
    fireEvent.click(within(card).getByRole("button", { name: "Open diff" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-oauth?view=diff&path=src%2Fauth.ts");
  });

  it("keeps_a_lane_that_would_conflict_with_its_base_in_needs_you_until_it_is_resolved", async () => {
    const current = radarStore.get()["repo-1"];
    radarStore.set({
      "repo-1": {
        ...current,
        lanes: current.lanes.map((item) => (item.id === "lane-ready" ? { ...item, behindBy: 1, baseConflictFiles: ["src/app.ts"] } : item))
      }
    });
    render(<HomePage />);

    const row = document.querySelector<HTMLElement>('[data-lane-row="repo-1:lane-ready"]')!;
    fireEvent.click(within(row).getByRole("button", { name: "1 thing needs you: Conflict: Conflicts with main · 1 file" }));

    const panel = screen.getByRole("complementary", { name: "Lane ready" });
    expect(within(panel).getByRole("heading", { name: "Conflicts with main" })).toBeInTheDocument();
    expect(within(within(panel).getByRole("list", { name: "Conflicting files" })).getByText("src/app.ts")).toBeInTheDocument();
    expect(within(panel).getByRole("button", { name: "Resolve with agent" })).toBeInTheDocument();
    expect(within(panel).getByText(/^The agent is .+ with .+\.$/)).toBeInTheDocument();
  });

  it("shows_session_titles_and_chat_previews_as_plain_text", async () => {
    agentsStore.set({
      ...agentsStore.get(),
      "agent-1": session({ id: "agent-1", title: "## Fix **OAuth** `refresh`", cwd: "/lanes/api/oauth", laneId: "lane-oauth", status: "Idle" }),
      "agent-5": session({ id: "agent-5", title: "**Ready** for `review`", cwd: "/lanes/api/ready", laneId: "lane-ready", status: "Idle", reviewedSequence: 2, lastResponseSequence: 9 })
    });
    connectFakeHost({
      "GET /api/agents/agent-1/events": { body: [event(1, { sessionId: "agent-1", kind: "Text", text: "## Done\n\nThe **fix** is in `auth.ts`." })] },
      "GET /api/agents/agent-2/events": { body: [] },
      "GET /api/agents/agent-5/events": { body: [] }
    });
    render(<HomePage />);

    expect(screen.getByRole("button", { name: /^oauth\s*Fix OAuth refresh/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^ready\s*Ready for review/ })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /^oauth\s*Fix OAuth refresh/ }));
    const panel = screen.getByRole("complementary", { name: "Lane oauth" });
    await waitFor(() => expect(within(panel).getByText(/^Done\s+The fix is in auth\.ts\.$/)).toBeInTheDocument());
    expect(document.body).not.toHaveTextContent(/\*\*|`|##/);
  });

  it("shows_the_selected_lane_with_its_chat_and_approval", async () => {
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));

    const panel = screen.getByRole("complementary", { name: "Lane oauth" });
    expect(within(panel).getByRole("heading", { name: "Run integration tests?" })).toBeInTheDocument();
    await waitFor(() => expect(within(screen.getByRole("complementary", { name: "Lane oauth" })).getByText("The fix is ready.")).toBeInTheDocument());
    expect(within(panel).getByText("latency and oauth change the same file")).toBeInTheDocument();
  });

  it("answers_the_selected_approval_with_the_keyboard", async () => {
    const success = vi.spyOn(toast, "success");
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));
    await settle();
    fireEvent.keyDown(document.body, { key: "A", shiftKey: true });

    await waitFor(() => expect(answers).toEqual([{ decision: "AllowForSession" }]));
    await waitFor(() => expect(pendingInputsStore.get()).toHaveLength(0));
    expect(success).not.toHaveBeenCalled();
    success.mockRestore();
  });

  it("ignores_an_approval_key_right_after_a_new_request_appeared", async () => {
    pendingInputsStore.set([approval("agent-1", { id: "input-0", createdAt: "2026-11-01T00:00:00Z" })]);
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));
    await settle();

    act(() => pendingInputsStore.set([approval("agent-1")]));
    fireEvent.keyDown(document.body, { key: "a" });
    await new Promise((resolve) => setTimeout(resolve, 50));
    expect(answers).toEqual([]);

    await settle();
    fireEvent.keyDown(document.body, { key: "a" });
    await waitFor(() => expect(answers).toEqual([{ decision: "Allow" }]));
  });

  it.each(["button", "menu"])("stops_the_working_agent_of_the_selected_lane_from_the_%s", async (source) => {
    let interrupts = 0;
    connectFakeHost({
      "GET /api/agents/agent-2/events": { body: [] },
      "POST /api/agents/agent-2/interrupt": () => {
        interrupts += 1;
        return { body: session({ id: "agent-2", title: "Startup latency", cwd: "/lanes/api/latency", laneId: "lane-latency", status: "Idle", revision: 99 }) };
      }
    });
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^latency.*Running/ }));
    const stop = screen.getByRole("button", { name: "Stop" });

    if (source === "button") {
      fireEvent.click(stop);
    } else {
      act(() => void window.dispatchEvent(new CustomEvent("laneforge:menu", { detail: "stop-agent" })));
    }

    await waitFor(() => expect(interrupts).toBe(1));
    await waitFor(() => expect(screen.queryByRole("button", { name: "Stop" })).not.toBeInTheDocument());
  });

  it("ignores_approval_keys_until_a_lane_is_selected", async () => {
    render(<HomePage />);

    fireEvent.keyDown(document.body, { key: "a" });

    await new Promise((resolve) => setTimeout(resolve, 50));
    expect(answers).toEqual([]);
  });

  it("denies_the_selected_approval_with_d", async () => {
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));
    expect(screen.queryByRole("textbox", { name: /reason/i })).not.toBeInTheDocument();
    await settle();
    fireEvent.keyDown(document.body, { key: "d" });

    await waitFor(() => expect(answers).toEqual([{ decision: "Deny" }]));
  });

  it("opens_the_panel_on_a_row_click_and_closes_it_with_escape", () => {
    render(<HomePage />);

    expect(screen.queryByRole("complementary")).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /^latency.*Running/ }));
    expect(screen.getByRole("complementary", { name: "Lane latency" })).toBeInTheDocument();
    fireEvent.keyDown(document.body, { key: "Escape" });

    expect(screen.queryByRole("complementary")).not.toBeInTheDocument();
  });

  it("closes_the_panel_with_escape_when_focus_is_on_another_rows_open_button", async () => {
    render(<HomePage />);
    await userEvent.click(screen.getByRole("button", { name: /^latency.*Running/ }));
    const openReady = screen.getByRole("button", { name: "Open ready" });
    for (let step = 0; step < 20 && document.activeElement !== openReady; step++) {
      await userEvent.tab();
    }
    expect(openReady).toHaveFocus();
    const panel = screen.getByRole("complementary");
    const origin = panel.getAttribute("aria-label")!.replace(/^Lane /, "");

    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("complementary")).not.toBeInTheDocument());
    await waitFor(() => expect(screen.getByRole("button", { name: new RegExp(`^${origin}`) })).toHaveFocus());
  });

  it("closes_the_panel_with_one_escape_while_another_rows_attention_chip_shows_its_tooltip", async () => {
    render(<HomePage />);
    await userEvent.click(screen.getByRole("button", { name: /^ready/ }));
    const chip = screen.getByRole("button", { name: "1 thing needs you: Overlap: 1 shared file" });
    for (let step = 0; step < 20 && document.activeElement !== chip; step++) {
      await userEvent.tab();
    }
    expect(chip).toHaveFocus();
    await waitFor(() => expect(document.querySelector("[data-slot=tooltip-content]:not([data-state=closed])")).toHaveTextContent("1 shared file"));
    const origin = screen.getByRole("complementary").getAttribute("aria-label")!.replace(/^Lane /, "");

    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("complementary")).not.toBeInTheDocument());
    expect(document.querySelector("[data-slot=tooltip-content]:not([data-state=closed])")).toBeNull();
    await waitFor(() => expect(screen.getByRole("button", { name: new RegExp(`^${origin}`) })).toHaveFocus());
  });

  it("keeps_the_panel_and_jumps_when_every_group_is_collapsed", async () => {
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));

    fireEvent.click(screen.getByRole("button", { name: /^api/ }));
    expect(screen.queryByRole("list", { name: "Lanes in api" })).not.toBeInTheDocument();
    expect(screen.getByRole("complementary", { name: "Lane oauth" })).toBeInTheDocument();

    fireEvent.keyDown(window, { key: "2", metaKey: true });

    expect(screen.getByRole("list", { name: "Lanes in api" })).toBeInTheDocument();
    await waitFor(() => expect(screen.getByRole("button", { name: /^latency/ })).toHaveFocus());
  });

  it("moves_with_j_and_k_and_opens_with_enter", async () => {
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^oauth.*Approve a command/ }));

    fireEvent.keyDown(document.body, { key: "j" });
    expect(screen.getByRole("complementary", { name: "Lane latency" })).toBeInTheDocument();
    fireEvent.keyDown(document.body, { key: "k" });
    await waitFor(() => expect(screen.getByRole("button", { name: /^oauth.*Approve a command/ })).toHaveFocus());
    expect(screen.getByRole("complementary", { name: "Lane oauth" })).toBeInTheDocument();
    fireEvent.keyDown(document.body, { key: "Enter" });

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-oauth");
  });

  it("jumps_with_command_number_and_to_the_next_waiting_lane_with_n", async () => {
    render(<HomePage />);

    fireEvent.keyDown(window, { key: "3", metaKey: true });
    expect(screen.getByRole("button", { name: /^ready.*Response ready/ })).toHaveAttribute("aria-current", "true");
    await waitFor(() => expect(screen.getByRole("button", { name: /^ready.*Response ready/ })).toHaveFocus());
    fireEvent.keyDown(document.body, { key: "n" });

    expect(screen.getByRole("button", { name: /^oauth.*Approve a command/ })).toHaveAttribute("aria-current", "true");
    await waitFor(() => expect(screen.getByRole("button", { name: /^oauth.*Approve a command/ })).toHaveFocus());
    expect(screen.queryByRole("complementary")).not.toBeInTheDocument();
  });

  it("sends_a_message_to_the_selected_lane", async () => {
    render(<HomePage />);

    fireEvent.click(screen.getByRole("button", { name: /^latency.*Running/ }));
    const input = screen.getByLabelText("Message latency");
    fireEvent.change(input, { target: { value: "Keep going" } });
    fireEvent.keyDown(input, { key: "Enter", ctrlKey: true });

    await waitFor(() => expect(sent).toEqual([{ prompt: "Keep going" }]));
  });

  it("filters_by_state_and_text_and_focuses_the_filter_with_slash", async () => {
    render(<HomePage />);

    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: /^Running\s*1$/ }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: /^Response ready\s*1$/ }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(rowNames()).toEqual(["latency", "ready"]));
    expect(screen.getByRole("button", { name: "Filter, 2 filters active" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Remove filter Status: Running, Response ready" }));
    expect(rowNames()).toEqual(["oauth", "latency", "ready"]);
    fireEvent.keyDown(document.body, { key: "/" });
    const search = screen.getByRole("searchbox", { name: "Filter lanes" });
    expect(search).toHaveFocus();
    fireEvent.change(search, { target: { value: "nothing" } });
    expect(screen.getByText("No lanes match “nothing”")).toBeInTheDocument();
    expect(screen.queryByRole("complementary")).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Clear search" }));
    expect(search).toHaveValue("");
    fireEvent.change(search, { target: { value: "nothing" } });
    fireEvent.click(screen.getByRole("button", { name: "Show all lanes" }));

    expect(rowNames()).toHaveLength(3);
  });

  async function openHash(hash: string) {
    await act(async () => {
      window.location.hash = hash;
      normaliseHash();
      await new Promise((resolve) => setTimeout(resolve, 0));
    });
  }

  it("opens_the_old_needs_you_route_with_the_needs_you_filter", async () => {
    await openHash("#/needs-you");
    render(<HomePage />);

    expect(rowNames()).toEqual(["oauth"]);
    expect(screen.getByRole("button", { name: "Remove filter Status: Needs you" })).toBeInTheDocument();
  });

  it("opens_the_old_cockpit_route_without_a_filter", async () => {
    await openHash("#/cockpit");
    render(<HomePage />);

    expect(rowNames()).toEqual(["oauth", "latency", "ready"]);
  });

  it("follows_the_old_routes_while_home_is_open", async () => {
    render(<HomePage />);

    await openHash("#/needs-you");
    expect(rowNames()).toEqual(["oauth"]);

    await openHash("#/cockpit");
    expect(rowNames()).toEqual(["oauth", "latency", "ready"]);
  });

  it("applies_the_needs_you_route_again_after_the_filter_was_cleared", async () => {
    await openHash("#/needs-you");
    render(<HomePage />);

    await act(async () => {
      fireEvent.click(screen.getByRole("button", { name: "Remove filter Status: Needs you" }));
      await new Promise((resolve) => setTimeout(resolve, 0));
    });
    expect(rowNames()).toEqual(["oauth", "latency", "ready"]);
    expect(window.location.hash).toBe("#/home");

    await openHash("#/needs-you");
    expect(rowNames()).toEqual(["oauth"]);
  });

  it("shows_a_loading_state_until_the_radar_arrives", () => {
    radarStore.set({});

    render(<HomePage />);

    expect(screen.getByRole("status", { name: "Loading lanes" })).toBeInTheDocument();
  });

  it("shows_an_empty_state_without_lanes", () => {
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1" }) });
    agentsStore.set({});
    pendingInputsStore.set([]);

    render(<HomePage />);

    expect(screen.getByText("No lanes yet")).toBeInTheDocument();
    expect(screen.getAllByRole("button", { name: "New lane…" })).toHaveLength(1);
  });

  it("asks_for_a_repository_when_none_is_registered", () => {
    repositoriesStore.set([]);

    render(<HomePage />);

    expect(screen.getByText("No repositories yet")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Add repository…" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Import sessions…" })).toBeInTheDocument();
  });
});
