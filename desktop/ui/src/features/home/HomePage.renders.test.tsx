import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { PendingInput } from "../../api/types/pendingInputs";
import { pendingInputsStore, storePendingInput } from "../../domain/pendingInputs/pendingInputs";
import { storeAgent, storeRadarUpdate } from "../../state/actions";
import { agentEventsStore, agentsLoadedStore, agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { changedFile, event, lane, repository, session, snapshot } from "../../test/fixtures";
import { HomePage } from "./HomePage";

const renders = vi.hoisted(() => [] as string[]);

vi.mock("../../components/lanes/LaneName", () => ({
  LaneName: ({ name, as }: { name: string; as?: string }) => {
    renders.push(`${as === "h3" ? "panel" : "row"} ${name}`);
    return <span data-lane-name="">{name}</span>;
  }
}));

const names = ["alpha", "beta", "gamma", "delta"];

function run(name: string, revision = 0) {
  return session({ id: `agent-${name}`, laneId: `lane-${name}`, cwd: `/lanes/${name}`, title: `Work on ${name}`, status: "Running", revision });
}

function radar(changed?: string) {
  return snapshot({
    analyzedAt: changed ? "2026-11-23T11:00:00Z" : "2026-11-23T10:00:00Z",
    lanes: names.map((name) =>
      lane({ id: `lane-${name}`, name, branch: `lf/${name}`, worktreePath: `/lanes/${name}`, changedFiles: name === changed ? [changedFile("a.ts"), changedFile("b.ts")] : [changedFile("a.ts")] })
    ),
    overlaps: [
      {
        path: "a.ts",
        risk: "Low",
        summary: { code: "Overlap.Low", text: "Both lanes edit a.ts.", values: {} },
        lanes: ["alpha", "beta"].map((name) => ({ laneId: `lane-${name}`, laneName: name, changeKind: "Modified" as const, committed: true, uncommitted: false }))
      }
    ]
  });
}

function rendersDuring(change: () => void): string[] {
  renders.length = 0;
  act(change);
  return [...new Set(renders)].sort();
}

describe("HomePage renders", () => {
  beforeEach(async () => {
    window.localStorage.clear();
    window.location.hash = "#/home";
    connectFakeHost(Object.fromEntries(names.map((name) => [`GET /api/agents/agent-${name}/events`, { body: [] }])));
    repositoriesStore.set([repository()]);
    radarStore.set({ "repo-1": radar() });
    agentsStore.set(Object.fromEntries(names.map((name) => [`agent-${name}`, run(name)])));
    agentsLoadedStore.set(true);
    agentEventsStore.set({ "agent-alpha": [] });
    pendingInputsStore.set([]);
    render(<HomePage />);
    fireEvent.click(screen.getByRole("button", { name: /^alpha.*Running/ }));
    await screen.findByRole("complementary", { name: "Lane alpha" });
    await act(async () => undefined);
  });

  afterEach(() => {
    agentsStore.set({});
    agentsLoadedStore.set(false);
    agentEventsStore.set({});
    repositoriesStore.set([]);
    radarStore.set({});
    pendingInputsStore.set([]);
  });

  it("renders_only_the_row_of_the_lane_whose_session_changed", () => {
    expect(rendersDuring(() => storeAgent({ ...run("beta", 1), title: "Next step" }))).toEqual(["row beta"]);
  });

  it("renders_the_row_and_the_panel_once_when_the_session_of_the_open_lane_changed", () => {
    expect(rendersDuring(() => storeAgent({ ...run("alpha", 1), title: "Next step" }))).toEqual(["panel alpha", "row alpha"]);
    expect(renders).toHaveLength(2);
  });

  it("renders_only_the_panel_for_agent_output_in_the_open_lane", () => {
    const output = event(1, { sessionId: "agent-alpha", text: "Done." });

    expect(rendersDuring(() => agentEventsStore.set((current) => ({ ...current, "agent-alpha": [output] })))).toEqual(["panel alpha"]);
  });

  it("renders_only_the_changed_lane_of_a_rebuilt_radar_snapshot", () => {
    expect(rendersDuring(() => storeRadarUpdate(radar("gamma")))).toEqual(["row gamma"]);
  });

  it("renders_nothing_for_a_rebuilt_radar_snapshot_without_changes", () => {
    expect(rendersDuring(() => storeRadarUpdate({ ...radar(), analyzedAt: "2026-11-23T12:00:00Z" }))).toEqual([]);
  });

  it("renders_no_row_when_the_pointer_enters_and_leaves_the_list", () => {
    const list = screen.getByRole("list", { name: /^Lanes in/ });

    expect(rendersDuring(() => void fireEvent.pointerEnter(list.closest(".overflow-y-auto")!))).toEqual([]);
    expect(rendersDuring(() => storeAgent({ ...run("beta", 1), status: "Idle" }))).toEqual(["row beta"]);
    expect(rendersDuring(() => void fireEvent.pointerLeave(list.closest(".overflow-y-auto")!))).not.toContain("panel alpha");
  });

  it("renders_only_the_open_lane_when_it_starts_and_stops_needing_you", () => {
    const input = {
      id: "input-1",
      sessionId: "agent-alpha",
      kind: "Approval",
      source: "Managed",
      status: "Open",
      title: "Run the tests?",
      detail: null,
      reason: null,
      toolName: "Bash",
      toolUseId: null,
      toolInput: null,
      questions: [],
      laneId: "lane-alpha",
      action: "RunCommand",
      workingDirectory: null,
      canAllowForSession: true,
      isSubagent: false,
      createdAt: "2026-11-23T10:10:00Z",
      resolvedAt: null,
      decision: null
    } satisfies PendingInput;

    expect(rendersDuring(() => void storePendingInput(input))).toEqual(["panel alpha", "row alpha"]);
    expect(screen.getByText("4 lanes · 1 needs you")).toBeInTheDocument();
    expect(rendersDuring(() => void storePendingInput({ ...input, status: "Answered" }))).toEqual(["panel alpha", "row alpha"]);
  });
});
