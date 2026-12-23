import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { event, session } from "../../test/fixtures";
import { WorkingIndicator } from "./WorkingIndicator";

const running = session({ status: "Running" });
const idle = session({ status: "Idle" });
const prompt = event(1, { kind: "Prompt", text: "Write an essay" });
const started = event(2, { kind: "Status", status: "Running" });
const interrupted = event(3, { kind: "Interrupted" });

describe("WorkingIndicator", () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it("does_not_say_working_next_to_the_stopped_footer_while_the_agent_winds_down", () => {
    const { rerender } = render(<WorkingIndicator session={running} events={[prompt, started]} />);
    expect(screen.getByRole("status")).toHaveTextContent("Working…");

    rerender(<WorkingIndicator session={running} events={[prompt, started, interrupted]} />);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();

    rerender(<WorkingIndicator session={idle} events={[prompt, started, interrupted, event(4, { kind: "Status", status: "Idle" })]} />);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it("says_working_again_when_the_next_reply_starts_after_a_stop", () => {
    render(<WorkingIndicator session={running} events={[prompt, started, interrupted, event(4, { kind: "Status", status: "Idle" }), event(5, { kind: "Status", status: "Running" })]} />);

    expect(screen.getByRole("status")).toHaveTextContent("Working…");
  });

  it("keeps_the_activity_and_the_start_time_of_the_running_reply_when_a_message_is_queued", () => {
    vi.useFakeTimers({ now: Date.parse("2026-11-23T10:01:05Z") });
    render(
      <WorkingIndicator
        session={running}
        events={[prompt, started, event(3, { kind: "Text", text: "Once" }), event(4, { kind: "Prompt", text: "Also this", createdAt: "2026-11-23T10:01:00Z" })]}
      />
    );

    expect(screen.getByRole("status")).toHaveTextContent("Writing a reply");
    expect(screen.getByRole("status")).toHaveTextContent("1:05");
  });
});
