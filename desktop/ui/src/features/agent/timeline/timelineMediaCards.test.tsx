import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { AgentEvent } from "../../../api/types/agents";
import { dateTimeFormat } from "@/i18n";
import { connectFakeHost } from "../../../test/fakeHost";
import { event } from "../../../test/fixtures";
import { EventStream } from "../EventStream";
import { mediaReference } from "../media/mediaFixtures";
import { MediaViewerContext } from "../media/MediaViewerContext";

const toast = vi.hoisted(() => Object.assign(vi.fn(), { error: vi.fn(), success: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const open = vi.fn();

function renderEvents(events: AgentEvent[]) {
  return render(
    <MediaViewerContext.Provider value={{ sessionId: "agent-1", open }}>
      <EventStream loading={false} context={null} events={events} />
    </MediaViewerContext.Provider>
  );
}

function generation(data: unknown, media = [mediaReference({ id: "g1", name: "fox.png", sources: ["Generated"] })]): AgentEvent[] {
  return [
    event(1, { kind: "ToolUse", toolName: "imageGeneration", toolUseId: "ig" }),
    ...(data === null ? [] : [event(2, { kind: "ToolResult", toolUseId: "ig", toolResultData: JSON.stringify(data), media })])
  ];
}

describe("timeline media", () => {
  const original = URL.createObjectURL;

  beforeEach(() => {
    open.mockReset();
    toast.error.mockReset();
    URL.createObjectURL = vi.fn(() => "blob:media");
  });

  afterEach(() => {
    URL.createObjectURL = original;
  });

  it("tool_card_should_show_lazy_loaded_thumbnails_that_open_the_dialog", async () => {
    const fetcher = connectFakeHost({ "GET /api/agents/agent-1/media/i1/content": { body: {} } });
    renderEvents([
      event(1, { kind: "ToolUse", toolName: "Read", toolUseId: "t1", toolInput: JSON.stringify({ file_path: "/w/shot.png" }) }),
      event(2, { kind: "ToolResult", toolUseId: "t1", text: "ok", media: [mediaReference({ id: "i1", name: "shot.png" })] })
    ]);

    const strip = await screen.findByRole("list", { name: "Tool images" });
    expect(await screen.findByRole("img", { name: "shot.png" })).toHaveAttribute("src", "blob:media");
    expect(fetcher).toHaveBeenCalledWith("http://127.0.0.1:4000/api/agents/agent-1/media/i1/content", expect.anything());
    await userEvent.click(strip.querySelector("button")!);

    expect(open).toHaveBeenCalledWith("i1");
  });

  it("generated_image_should_show_progress_then_image_with_collapsible_prompt", async () => {
    connectFakeHost({ "GET /api/agents/agent-1/media/g1/content": { body: {} } });
    const { rerender } = renderEvents(generation(null));
    expect(screen.getByRole("status")).toHaveTextContent("Generating image…");

    rerender(
      <MediaViewerContext.Provider value={{ sessionId: "agent-1", open }}>
        <EventStream loading={false} context={null} events={generation({ status: "completed", revisedPrompt: "A red fox", failure: null })} />
      </MediaViewerContext.Provider>
    );

    expect(await screen.findByRole("img", { name: "fox.png" })).toBeInTheDocument();
    expect(screen.queryByText("A red fox")).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Show prompt" }));
    expect(screen.getByText("A red fox")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Open fox.png" }));
    expect(open).toHaveBeenCalledWith("g1");
  });

  it("generated_image_should_explain_failures", () => {
    connectFakeHost({});
    const resetsAt = Date.UTC(2099, 0, 1, 12, 30) / 1000;
    const expected = dateTimeFormat({ month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" }).format(new Date(resetsAt * 1000));

    const { unmount } = renderEvents(generation({ status: "failed", revisedPrompt: null, failure: null }));
    expect(screen.getByText("Image generation failed")).toBeInTheDocument();
    unmount();

    const second = renderEvents(generation({ status: "failed", revisedPrompt: null, failure: { type: "usageLimitExceeded", resetsAt } }));
    expect(screen.getByText(`Usage limit reached, resets at ${expected}`)).toBeInTheDocument();
    second.unmount();

    renderEvents(generation({ status: "completed", revisedPrompt: null, failure: null }, []));
    expect(screen.getByText("No image saved")).toBeInTheDocument();
  });

  it("share_file_should_render_a_large_card_with_caption_instead_of_the_tool_card", async () => {
    connectFakeHost({ "GET /api/agents/agent-1/media/s1/content": { body: {} } });
    renderEvents([
      event(1, { kind: "ToolUse", toolName: "mcp__laneforge__share_file", toolUseId: "sf" }),
      event(2, {
        kind: "ToolResult",
        toolUseId: "sf",
        media: [
          mediaReference({ id: "s1", name: "chart.png", sources: ["Sent"], caption: "Weekly chart" }),
          mediaReference({ id: "s2", kind: "File", name: "report.pdf", mediaType: "application/pdf", sources: ["Sent"], path: "C:\\out\\report.pdf", caption: "Report" })
        ]
      })
    ]);

    expect(await screen.findByRole("img", { name: "chart.png" })).toBeInTheDocument();
    expect(screen.getByText("Weekly chart")).toBeInTheDocument();
    await userEvent.hover(screen.getByRole("button", { name: "Open report.pdf" }));
    expect((await screen.findAllByText("C:\\out\\report.pdf")).length).toBeGreaterThan(0);
    expect(screen.getByText("Report")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /share_file/ })).not.toBeInTheDocument();
  });

  it("mentioned_paths_should_become_chips_that_open_in_the_system_app", async () => {
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/media/n1/open": { status: 204 } });
    const media = [
      mediaReference({ id: "n1", kind: "File", sources: ["Mentioned"], name: "notes.md", mediaType: "text/markdown", path: "/tmp/out/notes.md", line: 12 }),
      mediaReference({ id: "n2", kind: "File", sources: ["Mentioned"], name: "log.txt", mediaType: "text/plain", path: "/var/log.txt" })
    ];
    renderEvents([event(1, { kind: "Text", text: "See `/tmp/out/notes.md:12` and also /var/log.txt for details.", media })]);

    expect(screen.getByRole("button", { name: "Open /tmp/out/notes.md:12" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Open /var/log.txt" })).toBeInTheDocument();
    expect(screen.getByText(/for details\./)).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Open /tmp/out/notes.md:12" }));

    await waitFor(() =>
      expect(fetcher).toHaveBeenCalledWith("http://127.0.0.1:4000/api/agents/agent-1/media/n1/open", expect.objectContaining({ method: "POST" }))
    );
  });

  it("file_chip_should_report_missing_files_and_offer_menu_actions", async () => {
    const fetcher = connectFakeHost({
      "POST /api/agents/agent-1/media/w1/open": { status: 410, body: { title: "File no longer exists", errorCode: "Media.FileMissing" } },
      "POST /api/agents/agent-1/media/w1/reveal": { status: 204 }
    });
    renderEvents([
      event(1, { kind: "ToolUse", toolName: "Write", toolUseId: "w", toolInput: JSON.stringify({ file_path: "/tmp/x.txt", content: "x" }) }),
      event(2, { kind: "ToolResult", toolUseId: "w", media: [mediaReference({ id: "w1", kind: "File", sources: ["Written"], name: "x.txt", path: "/tmp/x.txt" })] })
    ]);

    await userEvent.click(screen.getByRole("button", { name: "Open x.txt" }));
    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("File no longer exists"));

    await userEvent.click(screen.getByRole("button", { name: "More actions for x.txt" }));
    expect(screen.getByRole("menuitem", { name: "Open" })).toBeInTheDocument();
    expect(screen.getByRole("menuitem", { name: "Copy path" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("menuitem", { name: "Show in folder" }));
    await waitFor(() =>
      expect(fetcher).toHaveBeenCalledWith("http://127.0.0.1:4000/api/agents/agent-1/media/w1/reveal", expect.objectContaining({ method: "POST" }))
    );
  });
});
