import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { AgentMedia } from "../../../api/types/media";
import { outputMediaSources } from "../../../api/types/media";
import { handleServerEvent } from "../../../app/serverEvents/handleServerEvent";
import { connectFakeHost } from "../../../test/fakeHost";
import { agentMedia } from "./mediaFixtures";
import { MediaDialog } from "./MediaDialog";

const toast = vi.hoisted(() => Object.assign(vi.fn(), { error: vi.fn(), success: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const all: AgentMedia[] = [
  agentMedia({ id: "a", name: "alpha.png", eventSequence: 9, sizeBytes: 2048 }),
  agentMedia({ id: "b", name: "beta.pdf", kind: "File", mediaType: "application/pdf", sources: ["Written"], path: "/out/beta.pdf", eventSequence: 7 }),
  agentMedia({ id: "c", name: "gamma.png", sources: ["Tool"], eventSequence: 5 }),
  agentMedia({ id: "d", name: "delta.txt", kind: "File", mediaType: "text/plain", sources: ["Mentioned"], path: "C:\\work\\delta.txt", eventSequence: 3 })
];

function host(pageSize = 2) {
  const queries: URLSearchParams[] = [];
  const fetcher = connectFakeHost({
    "GET /api/agents/agent-1/media": (_, url) => {
      queries.push(url.searchParams);
      const sources = url.searchParams.getAll("source");
      const kind = url.searchParams.get("kind");
      const q = url.searchParams.get("q")?.toLowerCase();
      const matching = all.filter(
        (item) =>
          (sources.length === 0 || item.sources.some((source) => sources.includes(source))) &&
          (!kind || item.kind === kind) &&
          (!q || item.name.includes(q))
      );
      const before = url.searchParams.get("before");
      const start = before ? Number(before) : 0;
      const around = url.searchParams.get("around");
      const end = around ? Math.max(start + pageSize, matching.findIndex((item) => item.id === around) + 1) : start + pageSize;
      return { body: { items: matching.slice(start, end), nextCursor: end < matching.length ? String(end) : null, total: matching.length } };
    },
    "GET /api/agents/agent-1/media/a/content": { body: {} },
    "GET /api/agents/agent-1/media/c/content": { body: {} },
    "POST /api/agents/agent-1/media/b/open": { status: 204 }
  });
  return { fetcher, queries };
}

function renderDialog(props: Partial<Parameters<typeof MediaDialog>[0]> = {}) {
  const onJump = vi.fn();
  render(<MediaDialog sessionId="agent-1" around={null} sources={[]} title="Media" onClose={vi.fn()} onJump={onJump} {...props} />);
  return { onJump };
}

function list() {
  return screen.getByRole("list", { name: "Outputs", hidden: true });
}

describe("MediaDialog", () => {
  const original = URL.createObjectURL;

  beforeEach(() => {
    URL.createObjectURL = vi.fn(() => "blob:media");
  });

  afterEach(() => {
    URL.createObjectURL = original;
  });

  it("outputs_filter_should_request_output_sources_and_show_position", async () => {
    const { queries } = host();
    renderDialog({ sources: outputMediaSources, title: "Outputs" });

    expect(await within(list()).findByText("alpha.png")).toBeInTheDocument();
    expect(queries[0].getAll("source")).toEqual(outputMediaSources);
    expect(screen.getByText("1 / 3")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Filter (active)" }));
    expect(screen.getByRole("menuitemcheckbox", { name: "Generated" })).toHaveAttribute("aria-checked", "true");
    expect(screen.getByRole("menuitemcheckbox", { name: "Tool" })).toHaveAttribute("aria-checked", "false");
    expect(screen.getByRole("menuitemradio", { name: "All" })).toHaveAttribute("aria-checked", "true");
  });

  it("arrows_and_keys_should_move_across_the_list_and_load_the_next_page_at_the_edge", async () => {
    const { queries } = host();
    renderDialog();
    await within(list()).findByText("alpha.png");
    const dialog = screen.getByRole("dialog");

    expect(screen.getByRole("button", { name: "Previous item" })).toBeDisabled();
    await userEvent.click(screen.getByRole("button", { name: "Next item" }));
    expect(screen.getByText("2 / 4")).toBeInTheDocument();
    expect(within(screen.getByRole("region", { name: "Preview" })).getByText(/\/out\/beta\.pdf/)).toBeInTheDocument();

    fireEvent.keyDown(dialog, { key: "ArrowRight" });
    expect(await screen.findByText("3 / 4")).toBeInTheDocument();
    expect(queries.at(-1)?.get("before")).toBe("2");

    fireEvent.keyDown(dialog, { key: "ArrowDown" });
    expect(screen.getByText("4 / 4")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Next item" })).toBeDisabled();
    fireEvent.keyDown(dialog, { key: "ArrowLeft" });
    fireEvent.keyDown(dialog, { key: "ArrowUp" });
    expect(screen.getByText("2 / 4")).toBeInTheDocument();
  });

  it("around_should_open_at_the_requested_item", async () => {
    const { queries } = host();
    renderDialog({ around: "c" });

    expect(await screen.findByText("3 / 4")).toBeInTheDocument();
    expect(queries[0].get("around")).toBe("c");
    expect(within(list()).getByRole("button", { name: /gamma.png/ })).toHaveAttribute("aria-current", "true");
  });

  it("type_and_source_filters_should_reload_from_the_server", async () => {
    const { queries } = host(10);
    renderDialog();
    await within(list()).findByText("alpha.png");

    expect(screen.getByRole("button", { name: "Filter" })).toHaveAttribute("data-variant", "ghost");
    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    expect(screen.getByRole("menuitem", { name: "Clear filters" })).toHaveAttribute("aria-disabled", "true");
    await userEvent.click(screen.getByRole("menuitemradio", { name: "Files" }));
    await waitFor(() => expect(within(list()).queryByText("alpha.png")).not.toBeInTheDocument());
    expect(queries.at(-1)?.get("kind")).toBe("File");
    expect(within(list()).getByText("beta.pdf")).toBeInTheDocument();

    await userEvent.click(screen.getByRole("menuitemcheckbox", { name: "Mentioned" }));
    await waitFor(() => expect(within(list()).queryByText("beta.pdf")).not.toBeInTheDocument());
    expect(queries.at(-1)?.getAll("source")).toEqual(["Mentioned"]);
    expect(screen.getByText("1 / 1")).toBeInTheDocument();

    await userEvent.click(screen.getByRole("menuitem", { name: "Clear filters" }));
    await within(list()).findByText("alpha.png");
    expect(queries.at(-1)?.get("kind")).toBeNull();
    expect(queries.at(-1)?.getAll("source")).toEqual([]);
    expect(screen.getByRole("button", { name: "Filter" })).toHaveAttribute("data-variant", "ghost");
  });

  it("search_should_be_debounced_and_sent_as_q", async () => {
    const { queries } = host(10);
    renderDialog();
    await within(list()).findByText("alpha.png");

    await userEvent.type(screen.getByRole("searchbox", { name: "Search outputs" }), "gam");

    await waitFor(() => expect(within(list()).queryByText("alpha.png")).not.toBeInTheDocument());
    expect(queries.filter((query) => query.has("q")).map((query) => query.get("q"))).toEqual(["gam"]);
    expect(within(list()).getByText("gamma.png")).toBeInTheDocument();
  });

  it("load_more_should_append_the_next_page", async () => {
    host();
    renderDialog();
    await within(list()).findByText("alpha.png");

    await userEvent.click(screen.getByRole("button", { name: "Load more" }));

    expect(await within(list()).findByText("gamma.png")).toBeInTheDocument();
    expect(within(list()).getAllByRole("button")).toHaveLength(4);
    expect(screen.queryByRole("button", { name: "Load more" })).not.toBeInTheDocument();
  });

  it("live_updates_should_add_matching_media_only", async () => {
    host(10);
    renderDialog({ sources: outputMediaSources });
    await within(list()).findByText("alpha.png");

    act(() => handleServerEvent({ id: null, type: "agent.media-updated", data: JSON.stringify({ sessionId: "agent-1", laneId: "lane-1", media: agentMedia({ id: "t", name: "tool.png", sources: ["Tool"] }) }) }));
    act(() => handleServerEvent({ id: null, type: "agent.media-updated", data: JSON.stringify({ sessionId: "agent-1", laneId: "lane-1", media: agentMedia({ id: "n", name: "new.png", eventSequence: 20 }) }) }));
    act(() => handleServerEvent({ id: null, type: "agent.media-updated", data: JSON.stringify({ sessionId: "agent-2", laneId: "lane-1", media: agentMedia({ id: "x", sessionId: "agent-2", name: "other.png" }) }) }));

    expect(within(list()).getAllByRole("button")[0]).toHaveTextContent("new.png");
    expect(within(list()).queryByText("tool.png")).not.toBeInTheDocument();
    expect(within(list()).queryByText("other.png")).not.toBeInTheDocument();
    expect(screen.getByText("2 / 4")).toBeInTheDocument();
  });

  it("file_preview_should_offer_actions_and_jump_to_the_timeline", async () => {
    const { fetcher } = host(10);
    const { onJump } = renderDialog({ laneContext: { repositoryId: "repo-1", lane: { worktreePath: "/out" } as never, overlapping: new Map() } });
    await userEvent.click(await within(list()).findByRole("button", { name: /beta.pdf/ }));
    const preview = screen.getByRole("region", { name: "Preview" });

    expect(within(preview).getByText("application/pdf · 2 KB · beta.pdf")).toBeInTheDocument();
    await userEvent.click(within(preview).getByRole("button", { name: "Open" }));
    await waitFor(() =>
      expect(fetcher).toHaveBeenCalledWith("http://127.0.0.1:4000/api/agents/agent-1/media/b/open", expect.objectContaining({ method: "POST" }))
    );
    expect(within(preview).getByRole("button", { name: "Show in folder" })).toBeInTheDocument();
    expect(within(preview).getByRole("button", { name: "Copy path" })).toBeInTheDocument();

    await userEvent.click(within(preview).getByRole("button", { name: "Show in timeline" }));
    expect(onJump).toHaveBeenCalledWith(7);
  });

  it("missing_file_should_say_so", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1/media": { body: { items: [agentMedia({ id: "z", kind: "File", name: "gone.txt", missing: true })], nextCursor: null, total: 1 } }
    });
    renderDialog();

    expect(await screen.findByText("The file no longer exists.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Open" })).toBeEnabled();
  });

  it("shortcuts_should_open_and_copy_the_selected_file", async () => {
    const { fetcher } = host(10);
    renderDialog();
    await userEvent.click(await within(list()).findByRole("button", { name: /beta.pdf/ }));
    const dialog = screen.getByRole("dialog");
    const writeText = vi.fn(async () => undefined);
    Object.defineProperty(navigator, "clipboard", { value: { writeText }, configurable: true });

    fireEvent.keyDown(dialog, { key: "o", code: "KeyO", metaKey: true });
    await waitFor(() =>
      expect(fetcher).toHaveBeenCalledWith("http://127.0.0.1:4000/api/agents/agent-1/media/b/open", expect.objectContaining({ method: "POST" }))
    );
    fireEvent.keyDown(dialog, { key: "ç", code: "KeyC", metaKey: true, altKey: true });
    await waitFor(() => expect(writeText).toHaveBeenCalledWith("/out/beta.pdf"));
    fireEvent.keyDown(dialog, { key: "C", code: "KeyC", metaKey: true, shiftKey: true });
    expect(writeText).toHaveBeenCalledTimes(1);
  });

  it("escape_in_the_search_field_should_clear_it_then_leave_it_before_closing", async () => {
    host();
    const onClose = vi.fn();
    renderDialog({ onClose });
    await within(list()).findByText("alpha.png");
    const search = screen.getByRole("searchbox");
    await userEvent.type(search, "beta");

    await userEvent.keyboard("{Escape}");
    expect(search).toHaveValue("");
    expect(search).toHaveFocus();
    expect(onClose).not.toHaveBeenCalled();

    await userEvent.keyboard("{Escape}");
    expect(search).not.toHaveFocus();
    expect(onClose).not.toHaveBeenCalled();

    await userEvent.keyboard("{Escape}");
    expect(onClose).toHaveBeenCalledOnce();
  });
});
