import { act, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { handleServerEvent } from "../../../app/serverEvents/handleServerEvent";
import { agentEventsStore, agentsStore, radarStore } from "../../../state/stores";
import { connectFakeHost } from "../../../test/fakeHost";
import { event, session } from "../../../test/fixtures";
import { AgentView } from "../AgentView";
import { agentMedia, mediaReference } from "./mediaFixtures";

describe("AgentView media", () => {
  const original = URL.createObjectURL;

  beforeEach(() => {
    agentsStore.set({});
    agentEventsStore.set({});
    radarStore.set({});
    URL.createObjectURL = vi.fn(() => "blob:media");
  });

  afterEach(() => {
    URL.createObjectURL = original;
  });

  function connect() {
    let total = 2;
    const queries: URLSearchParams[] = [];
    const items = [agentMedia({ id: "i1", name: "shot.png", sources: ["Tool"], eventSequence: 2 })];
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session() },
      "GET /api/agents/agent-1/events": {
        body: [
          event(1, { kind: "ToolUse", toolName: "Read", toolUseId: "t1", toolInput: JSON.stringify({ file_path: "/w/shot.png" }) }),
          event(2, { kind: "ToolResult", toolUseId: "t1", text: "ok", media: [mediaReference({ id: "i1" })] })
        ]
      },
      "GET /api/agents/agent-1/media": (_, url) => {
        queries.push(url.searchParams);
        return { body: url.searchParams.get("limit") === "1" ? { items: [], nextCursor: null, total } : { items, nextCursor: null, total: 1 } };
      },
      "GET /api/agents/agent-1/media/i1/content": { body: {} }
    });
    return { queries, setTotal: (value: number) => (total = value) };
  }

  it("outputs_button_should_show_the_count_and_follow_live_updates", async () => {
    const host = connect();
    render(<AgentView id="agent-1" />);

    expect(await screen.findByRole("button", { name: "Outputs (2)" })).toBeInTheDocument();
    host.setTotal(3);
    act(() => handleServerEvent({ id: null, type: "agent.media-updated", data: JSON.stringify({ sessionId: "agent-1", laneId: "lane-1", media: agentMedia({ id: "n", sources: ["Generated"] }) }) }));

    expect(await screen.findByRole("button", { name: "Outputs (3)" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Outputs (3)" }));
    expect(await screen.findByRole("dialog", { name: "Outputs" })).toBeInTheDocument();
    expect(host.queries.at(-1)?.getAll("source")).toEqual(["Generated", "Sent", "Written", "Mentioned"]);
  });

  it("thumbnail_should_open_the_dialog_at_that_item_without_filter_and_jump_back", async () => {
    const host = connect();
    render(<AgentView id="agent-1" />);

    await userEvent.click(await within(await screen.findByRole("list", { name: "Tool images" })).findByRole("button", { name: "Open shot.png" }));

    const dialog = await screen.findByRole("dialog", { name: "Outputs" });
    await waitFor(() => expect(host.queries.at(-1)?.get("around")).toBe("i1"));
    expect(host.queries.at(-1)?.getAll("source")).toEqual([]);
    expect(await within(dialog).findByText("1 / 1")).toBeInTheDocument();

    await userEvent.click(within(dialog).getByRole("button", { name: "Show in timeline" }));
    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
  });
});
