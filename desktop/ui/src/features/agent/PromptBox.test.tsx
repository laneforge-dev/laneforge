import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { Mock } from "vitest";
import { describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { event, session } from "../../test/fixtures";
import { PromptBox, type PromptBoxProps } from "./PromptBox";
import { useAttachments } from "./attachments/useAttachments";
import { WorkingIndicator } from "./WorkingIndicator";

function posts(fetcher: Mock, suffix: string) {
  return fetcher.mock.calls.filter(
    ([url, init]) => String(url).endsWith(suffix) && (init as RequestInit | undefined)?.method === "POST"
  );
}

function Composer(props: Omit<PromptBoxProps, "attachments">) {
  const attachments = useAttachments();
  return <PromptBox {...props} attachments={attachments} />;
}

function uploaded(id: string, name: string, mediaType = "image/png") {
  return { status: 201, body: { id, name, mediaType, sizeBytes: 3, kind: mediaType.startsWith("image/") ? "Image" : "File" } };
}

function deletes(fetcher: Mock, suffix: string) {
  return fetcher.mock.calls.filter(
    ([url, init]) => String(url).endsWith(suffix) && (init as RequestInit | undefined)?.method === "DELETE"
  );
}

describe("PromptBox attachments", () => {
  it("picker_should_upload_files_and_send_their_ids_with_the_message", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({
      "POST /api/attachments": uploaded("att-1", "notes.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
      "POST /api/agents/agent-1/messages": { body: idle }
    });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File(["abc"], "notes.docx"));
    await waitFor(() => expect(screen.getByRole("listitem")).not.toHaveAttribute("aria-busy"));
    await userEvent.type(screen.getByLabelText("Message the agent"), "Read this{Enter}");

    const upload = posts(fetcher, "/api/attachments?name=notes.docx");
    expect(upload).toHaveLength(1);
    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "Read this", attachmentIds: ["att-1"] });
    await waitFor(() => expect(screen.queryByRole("list", { name: "Attachments" })).not.toBeInTheDocument());
  });

  it("paste_should_attach_a_screenshot_and_allow_sending_without_text", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({
      "POST /api/attachments": uploaded("shot-1", "image.png"),
      "POST /api/agents/agent-1/messages": { body: idle }
    });
    render(<Composer session={idle} events={[]} context={null} />);

    fireEvent.paste(screen.getByLabelText("Message the agent"), {
      clipboardData: { files: [new File(["png"], "image.png", { type: "image/png" })] }
    });
    const send = screen.getByRole("button", { name: /Send/ });
    await waitFor(() => expect(send).toBeEnabled());
    await userEvent.click(send);

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "", attachmentIds: ["shot-1"] });
  });

  it("rejected_file_should_show_reason_and_not_block_sending_text", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File([], "empty.txt", { type: "text/plain" }));
    expect(screen.getByText("empty.txt is empty.")).toBeInTheDocument();
    await userEvent.type(screen.getByLabelText("Message the agent"), "Hi{Enter}");

    expect(screen.queryByText("empty.txt is empty.")).not.toBeInTheDocument();
    expect(posts(fetcher, "/api/attachments?name=empty.txt")).toHaveLength(0);
    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "Hi" });
  });

  it("rejected_file_should_show_the_reason_from_the_host", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({
      "POST /api/attachments": { status: 400, body: { title: "Attachment rejected", detail: "big.zip is larger than 50 MB, the limit for one file." } }
    });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File(["zip"], "big.zip"));

    expect(await screen.findByText("big.zip is larger than 50 MB, the limit for one file.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Send/ })).toBeDisabled();
  });

  it("remove_should_delete_the_staged_upload", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({
      "POST /api/attachments": uploaded("att-9", "log.txt", "text/plain"),
      "DELETE /api/attachments/att-9": { status: 204 }
    });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File(["log"], "log.txt", { type: "text/plain" }));
    await waitFor(() => expect(screen.getByRole("listitem")).not.toHaveAttribute("aria-busy"));
    await userEvent.click(screen.getByRole("button", { name: "Remove log.txt" }));

    expect(deletes(fetcher, "/api/attachments/att-9")).toHaveLength(1);
    expect(screen.queryByText("log.txt")).not.toBeInTheDocument();
  });
});

describe("PromptBox", () => {
  it("enter_should_send_message_and_clear_box", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "Fix the tests{Enter}");

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "Fix the tests" });
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("shift_enter_should_add_new_line_without_sending", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "line one{Shift>}{Enter}{/Shift}line two");

    expect(screen.getByLabelText("Message the agent")).toHaveValue("line one\nline two");
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("arrow_up_should_bring_back_last_prompt_when_box_is_empty", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<Composer session={idle} events={[event(1, { kind: "Prompt", text: "Earlier message" })]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "{ArrowUp}");

    expect(screen.getByLabelText("Message the agent")).toHaveValue("Earlier message");
  });

  it("slash_should_show_commands_and_enter_should_run_stop_as_interrupt", async () => {
    const running = session({ status: "Running" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/interrupt": { body: session({ status: "Idle" }) } });
    render(<Composer session={running} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/st");

    expect(screen.getByRole("option", { name: /\/stop/ })).toBeInTheDocument();
    await userEvent.keyboard("{Enter}");

    expect(posts(fetcher, "/interrupt")).toHaveLength(1);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("usage_command_should_read_limits_and_not_send_message", async () => {
    const idle = session({ status: "Idle", agentId: "codex" });
    const fetcher = connectFakeHost({ "GET /api/usage-limits": { body: { providers: [] } } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/usage{Enter}");

    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith("/api/usage-limits"))).toBe(true);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("footer_should_show_the_usage_limits_indicator", () => {
    connectFakeHost({});
    render(<Composer session={session({ status: "Idle" })} events={[]} context={null} />);

    expect(screen.getByTestId("usage-limits-indicator")).toBeInTheDocument();
  });

  it("unknown_slash_command_should_be_sent_to_agent", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/compact now{Enter}");

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "/compact now" });
  });

  it("escape_should_interrupt_and_stop_button_should_replace_send_while_working", async () => {
    const running = session({ status: "Running" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/interrupt": { body: running } });
    render(<Composer session={running} events={[]} context={null} />);

    expect(screen.queryByRole("button", { name: /Send/ })).not.toBeInTheDocument();
    await userEvent.type(screen.getByLabelText("Message the agent"), "{Escape}");

    expect(posts(fetcher, "/interrupt")).toHaveLength(1);
    expect(screen.getByRole("button", { name: /Stopping/ })).toBeDisabled();
  });

  it("clear_command_should_post_clear_and_not_send_message", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/clear": { body: session({ externalSessionId: null }) } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/clear{Enter}");

    expect(posts(fetcher, "/clear")).toHaveLength(1);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("mode_command_should_show_modes_inline_and_post_picked_mode", async () => {
    const idle = session({ status: "Idle", mode: "acceptEdits" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/mode": { body: session({ mode: "plan" }) } });
    render(<Composer session={idle} events={[]} context={null} />);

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
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/mode yolo{Enter}");

    expect(posts(fetcher, "/mode")).toHaveLength(0);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("help_command_should_list_clear_and_mode", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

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
