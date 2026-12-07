import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { Mock } from "vitest";
import { describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { event, session } from "../../test/fixtures";
import { PromptBox } from "./PromptBox";
import { WorkingIndicator } from "./WorkingIndicator";

function posts(fetcher: Mock, suffix: string) {
  return fetcher.mock.calls.filter(
    ([url, init]) => String(url).endsWith(suffix) && (init as RequestInit | undefined)?.method === "POST"
  );
}

describe("PromptBox", () => {
  it("enter_should_send_message_and_clear_box", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "Fix the tests{Enter}");

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "Fix the tests" });
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("shift_enter_should_add_new_line_without_sending", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({});
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "line one{Shift>}{Enter}{/Shift}line two");

    expect(screen.getByLabelText("Message the agent")).toHaveValue("line one\nline two");
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("arrow_up_should_bring_back_last_prompt_when_box_is_empty", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<PromptBox session={idle} events={[event(1, { kind: "Prompt", text: "Earlier message" })]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "{ArrowUp}");

    expect(screen.getByLabelText("Message the agent")).toHaveValue("Earlier message");
  });

  it("slash_should_show_commands_and_enter_should_run_stop_as_interrupt", async () => {
    const running = session({ status: "Running" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/interrupt": { body: session({ status: "Idle" }) } });
    render(<PromptBox session={running} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/st");

    expect(screen.getByRole("option", { name: /\/stop/ })).toBeInTheDocument();
    await userEvent.keyboard("{Enter}");

    expect(posts(fetcher, "/interrupt")).toHaveLength(1);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("usage_command_should_read_limits_and_not_send_message", async () => {
    const idle = session({ status: "Idle", vendor: "Codex" });
    const fetcher = connectFakeHost({ "GET /api/usage-limits": { body: { providers: [] } } });
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/usage{Enter}");

    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith("/api/usage-limits"))).toBe(true);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("footer_should_show_the_usage_limits_indicator", () => {
    connectFakeHost({});
    render(<PromptBox session={session({ status: "Idle" })} events={[]} context={null} />);

    expect(screen.getByTestId("usage-limits-indicator")).toBeInTheDocument();
  });

  it("unknown_slash_command_should_be_sent_to_agent", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/compact now{Enter}");

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "/compact now" });
  });

  it("escape_should_interrupt_and_stop_button_should_replace_send_while_working", async () => {
    const running = session({ status: "Running" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/interrupt": { body: running } });
    render(<PromptBox session={running} events={[]} context={null} />);

    expect(screen.queryByRole("button", { name: /Send/ })).not.toBeInTheDocument();
    await userEvent.type(screen.getByLabelText("Message the agent"), "{Escape}");

    expect(posts(fetcher, "/interrupt")).toHaveLength(1);
    expect(screen.getByRole("button", { name: /Stopping/ })).toBeDisabled();
  });

  it("clear_command_should_post_clear_and_not_send_message", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/clear": { body: session({ externalSessionId: null }) } });
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/clear{Enter}");

    expect(posts(fetcher, "/clear")).toHaveLength(1);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("mode_command_should_show_modes_inline_and_post_picked_mode", async () => {
    const idle = session({ status: "Idle", mode: "acceptEdits" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/mode": { body: session({ mode: "plan" }) } });
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/mo{Enter}");

    expect(screen.getByLabelText("Message the agent")).toHaveValue("/mode ");
    expect(screen.getByRole("listbox", { name: "Modes" })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /acceptEdits/ })).toHaveAttribute("aria-current", "true");
    await userEvent.type(screen.getByLabelText("Message the agent"), "pl{Enter}");

    expect(JSON.parse(String(posts(fetcher, "/mode")[0][1]?.body))).toEqual({ mode: "plan" });
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("mode_command_with_unknown_mode_should_not_post", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({});
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/mode yolo{Enter}");

    expect(posts(fetcher, "/mode")).toHaveLength(0);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("help_command_should_list_clear_and_mode", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<PromptBox session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/help{Enter}");

    const dialog = await screen.findByRole("dialog");
    expect(dialog).toHaveTextContent("/clear");
    expect(dialog).toHaveTextContent("/mode <mode>");
  });
});

describe("WorkingIndicator", () => {
  it("render_should_show_current_activity_while_agent_is_running", () => {
    const running = session({ status: "Running" });
    render(
      <WorkingIndicator
        session={running}
        events={[
          event(1, { kind: "Prompt", text: "Go" }),
          event(2, { kind: "ToolUse", toolName: "Read", toolInput: JSON.stringify({ file_path: "src/auth/session.ts" }) })
        ]}
      />
    );

    expect(screen.getByRole("status")).toHaveTextContent("Working…");
    expect(screen.getByRole("status")).toHaveTextContent("Read src/auth/session.ts");
  });

  it("render_should_show_retry_when_api_call_is_retried", () => {
    render(
      <WorkingIndicator
        session={session({ status: "Running" })}
        events={[
          event(1, { kind: "Prompt", text: "Go" }),
          event(2, { kind: "Status", status: "Running" }),
          event(3, { kind: "Retry", text: "The API call failed. Retrying, attempt 2 of 10." })
        ]}
      />
    );

    expect(screen.getByRole("status")).toHaveTextContent("The API call failed. Retrying, attempt 2 of 10.");
    expect(screen.getByRole("status")).not.toHaveTextContent("Starting");
  });

  it("render_should_show_nothing_when_agent_is_idle", () => {
    const { container } = render(<WorkingIndicator session={session({ status: "Idle" })} events={[]} />);

    expect(container).toBeEmptyDOMElement();
  });
});
