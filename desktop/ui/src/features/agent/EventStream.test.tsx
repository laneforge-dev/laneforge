import { act, fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { event, lane } from "../../test/fixtures";
import { EventStream } from "./EventStream";

describe("EventStream", () => {
  const context = {
    repositoryId: "repo-1",
    lane: lane(),
    overlapping: new Map([["src/session.ts", ["lf/rate"]]])
  };

  it("render_should_show_prompt_text_and_command_card_with_output_preview", async () => {
    render(
      <EventStream
        loading={false}
        context={context}
        events={[
          event(1, { kind: "Prompt", text: "Run the tests" }),
          event(2, { kind: "ToolUse", toolName: "Bash", toolUseId: "t1", toolInput: "{\"command\":\"pnpm test\"}" }),
          event(3, { kind: "ToolResult", toolUseId: "t1", text: "42 passed" }),
          event(4, { kind: "Text", text: "All green." })
        ]}
      />
    );

    expect(screen.getByText("Run the tests").closest("li")).toHaveAttribute("data-side", "user");
    expect(screen.getByText("All green.").closest("li")).toHaveAttribute("data-side", "agent");
    const toggle = screen.getByRole("button", { name: /Bash pnpm test/ });
    expect(toggle.closest("li")).toHaveAttribute("data-side", "agent");
    expect(toggle).toHaveAttribute("aria-expanded", "false");

    await userEvent.click(toggle);

    expect(toggle).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByLabelText("Command output")).toHaveTextContent("42 passed");

    await userEvent.click(toggle);

    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(screen.queryByText("42 passed")).not.toBeInTheDocument();
  });

  it("edit_card_should_show_inline_diff_and_link_to_lane_diff", async () => {
    render(
      <EventStream
        loading={false}
        context={context}
        events={[
          event(1, {
            kind: "ToolUse",
            toolName: "Edit",
            toolUseId: "t1",
            toolInput: JSON.stringify({ file_path: "/lanes/repo/login/src/session.ts", old_string: "a", new_string: "b" })
          }),
          event(2, { kind: "FileChange", toolUseId: "t1", filePath: "/lanes/repo/login/src/session.ts" }),
          event(3, {
            kind: "ToolResult",
            toolUseId: "t1",
            text: "Updated",
            toolResultData: JSON.stringify({ structuredPatch: [{ oldStart: 7, oldLines: 1, newStart: 7, newLines: 1, lines: ["-a", "+b"] }] })
          })
        ]}
      />
    );

    const toggle = screen.getByRole("button", { name: /Edit src\/session.ts/ });
    expect(toggle).toHaveAttribute("aria-expanded", "false");
    await userEvent.click(toggle);
    const diff = screen.getByRole("group", { name: "Diff of src/session.ts" });
    expect(diff).toHaveTextContent("7-a");
    expect(diff).toHaveTextContent("7+b");

    await userEvent.click(within(diff.closest("[data-slot=disclosure]") as HTMLElement).getByRole("button", { name: "src/session.ts" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?view=diff&path=src%2Fsession.ts");
  });

  it("file_chips_should_mark_overlaps_and_open_diff_when_clicked", async () => {
    render(
      <EventStream
        loading={false}
        context={context}
        events={[
          event(1, { kind: "FileChange", filePath: "/lanes/repo/login/src/session.ts" }),
          event(2, { kind: "FileChange", filePath: "/lanes/repo/login/src/other.ts" })
        ]}
      />
    );

    expect(screen.getByText("also in lf/rate")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: /src\/session.ts/ }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?view=diff&path=src%2Fsession.ts");
  });
  function withLayout(element: HTMLElement, layout: { scrollHeight: number; clientHeight: number }) {
    Object.defineProperty(element, "scrollHeight", { configurable: true, get: () => layout.scrollHeight });
    Object.defineProperty(element, "clientHeight", { configurable: true, get: () => layout.clientHeight });
    element.scrollTo = ((options: ScrollToOptions) => {
      element.scrollTop = options.top ?? element.scrollTop;
    }) as typeof element.scrollTo;
  }

  function prompts(from: number, to: number) {
    return Array.from({ length: to - from + 1 }, (_, index) => event(from + index, { kind: "Prompt", text: `Prompt ${from + index}` }));
  }

  it("loads_older_messages_near_the_top_and_keeps_the_reading_position", async () => {
    let finish = () => {};
    const onLoadOlder = vi.fn(() => new Promise<void>((resolve) => (finish = resolve)));
    const view = (events: ReturnType<typeof prompts>, hasOlder: boolean) => (
      <EventStream loading={false} context={null} events={events} hasOlder={hasOlder} onLoadOlder={onLoadOlder} earlier={<p>Run 1</p>} />
    );
    const { container, rerender } = render(view(prompts(11, 20), true));
    const scroller = container.firstElementChild as HTMLElement;
    const layout = { scrollHeight: 1000, clientHeight: 400 };
    withLayout(scroller, layout);
    expect(screen.queryByText("Run 1")).not.toBeInTheDocument();

    scroller.scrollTop = 30;
    fireEvent.scroll(scroller);

    expect(onLoadOlder).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("status")).toHaveTextContent("Loading earlier messages…");
    fireEvent.scroll(scroller);
    expect(onLoadOlder).toHaveBeenCalledTimes(1);

    layout.scrollHeight = 1600;
    rerender(view(prompts(1, 20), false));
    await act(async () => finish());

    expect(scroller.scrollTop).toBe(630);
    expect(screen.getByText("Prompt 1")).toBeInTheDocument();
    expect(screen.getByText("Run 1")).toBeInTheDocument();
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it("follows_new_messages_only_while_at_the_bottom", () => {
    const view = (events: ReturnType<typeof prompts>) => <EventStream loading={false} context={null} events={events} />;
    const { container, rerender } = render(view(prompts(1, 5)));
    const scroller = container.firstElementChild as HTMLElement;
    const layout = { scrollHeight: 1000, clientHeight: 400 };
    withLayout(scroller, layout);

    scroller.scrollTop = 580;
    fireEvent.scroll(scroller);
    layout.scrollHeight = 1100;
    rerender(view(prompts(1, 6)));
    expect(scroller.scrollTop).toBe(1100);

    scroller.scrollTop = 200;
    fireEvent.scroll(scroller);
    layout.scrollHeight = 1200;
    rerender(view(prompts(1, 7)));
    expect(scroller.scrollTop).toBe(200);
  });

  it("offers_a_jump_to_new_messages_after_scrolling_up", async () => {
    const view = (events: ReturnType<typeof prompts>) => <EventStream loading={false} context={null} events={events} />;
    const { container, rerender } = render(view(prompts(1, 5)));
    const scroller = container.firstElementChild as HTMLElement;
    const layout = { scrollHeight: 1000, clientHeight: 400 };
    withLayout(scroller, layout);

    scroller.scrollTop = 200;
    fireEvent.scroll(scroller);
    expect(screen.queryByRole("button", { name: "New messages" })).not.toBeInTheDocument();

    layout.scrollHeight = 1200;
    rerender(view(prompts(1, 6)));
    expect(scroller.scrollTop).toBe(200);

    await userEvent.click(screen.getByRole("button", { name: "New messages" }));

    expect(scroller.scrollTop).toBe(1200);
    expect(screen.queryByRole("button", { name: "New messages" })).not.toBeInTheDocument();
  });

  it("offers_a_jump_to_a_new_answer_that_arrives_above_a_queued_message", () => {
    const events = [event(1, { kind: "Prompt", text: "Essay" }), event(2, { kind: "Status", status: "Running" }), event(3, { text: "Part 1" }), event(4, { kind: "Prompt", text: "Also this" })];
    const { container, rerender } = render(<EventStream loading={false} context={null} events={events} />);
    const scroller = container.firstElementChild as HTMLElement;
    withLayout(scroller, { scrollHeight: 1000, clientHeight: 400 });
    expect(screen.getByText("queued")).toBeInTheDocument();
    scroller.scrollTop = 200;
    fireEvent.scroll(scroller);

    rerender(<EventStream loading={false} context={null} events={[...events, event(5, { text: "Part 2" })]} />);

    expect(screen.getByRole("button", { name: "New messages" })).toBeInTheDocument();
    expect(screen.getByText("Part 2").compareDocumentPosition(screen.getByText("Also this"))).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
  });

  it("keeps_following_when_a_layout_change_moves_the_end_away", () => {
    const view = (events: ReturnType<typeof prompts>) => <EventStream loading={false} context={null} events={events} />;
    const { container, rerender } = render(view(prompts(1, 5)));
    const scroller = container.firstElementChild as HTMLElement;
    const layout = { scrollHeight: 1000, clientHeight: 400 };
    withLayout(scroller, layout);
    scroller.scrollTop = 600;
    fireEvent.scroll(scroller);

    layout.scrollHeight = 1300;
    fireEvent.scroll(scroller);
    expect(scroller.scrollTop).toBe(1300);

    layout.scrollHeight = 1400;
    rerender(view(prompts(1, 6)));
    expect(scroller.scrollTop).toBe(1400);
    expect(screen.queryByRole("button", { name: "New messages" })).not.toBeInTheDocument();
  });

  it("tells_a_layout_shift_from_scrolling_up_while_the_content_grows", () => {
    const { container } = render(<EventStream loading={false} context={null} events={prompts(1, 5)} />);
    const scroller = container.firstElementChild as HTMLElement;
    const layout = { scrollHeight: 1000, clientHeight: 400 };
    withLayout(scroller, layout);
    scroller.scrollTop = 600;
    fireEvent.scroll(scroller);

    layout.scrollHeight = 1300;
    scroller.scrollTop = 560;
    fireEvent.scroll(scroller);
    expect(scroller.scrollTop).toBe(1300);

    layout.scrollHeight = 1400;
    fireEvent.wheel(scroller, { deltaY: -200 });
    scroller.scrollTop = 500;
    fireEvent.scroll(scroller);
    expect(scroller.scrollTop).toBe(500);
  });

  it("keeps_the_end_in_view_when_the_area_below_grows", () => {
    const observed: { elements: Element[]; notify: () => void }[] = [];
    vi.stubGlobal(
      "ResizeObserver",
      class {
        private readonly entry: { elements: Element[]; notify: () => void };
        constructor(callback: () => void) {
          this.entry = { elements: [], notify: callback };
          observed.push(this.entry);
        }
        observe(element: Element) {
          this.entry.elements.push(element);
        }
        unobserve() {}
        disconnect() {}
      }
    );
    try {
      const { container } = render(<EventStream loading={false} context={null} events={prompts(1, 5)} />);
      const scroller = container.firstElementChild as HTMLElement;
      const layout = { scrollHeight: 1000, clientHeight: 400 };
      withLayout(scroller, layout);
      scroller.scrollTop = 600;
      fireEvent.scroll(scroller);

      layout.clientHeight = 250;
      observed.filter(({ elements }) => elements.includes(scroller)).forEach(({ notify }) => notify());

      expect(scroller.scrollTop).toBe(1000);
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
