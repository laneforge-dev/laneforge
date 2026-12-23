import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { Mock } from "vitest";
import { afterEach, describe, expect, it, vi } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, event, session } from "../../test/fixtures";
import { agentCatalogStore, initialAgentCatalogState } from "../../domain/agentCatalog/agentCatalogStore";
import { PromptBox, type PromptBoxProps } from "./PromptBox";
import { useAttachments } from "../../components/attachments/useAttachments";
import { WorkingIndicator } from "./WorkingIndicator";
import { limitsPanelStore } from "../../state/limitsPanel";

const toast = vi.hoisted(() => Object.assign(vi.fn(), { success: vi.fn(), error: vi.fn(), info: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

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

describe("PromptBox pending request", () => {
  it("pending_approval_should_label_send_as_deny_and_still_send", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} pending="Approval" />);

    const input = screen.getByLabelText("Message the agent");
    expect(input).toHaveAttribute("placeholder", "Reply to deny the pending request and tell the agent what to do instead");
    await userEvent.type(input, "Use the other file");
    await userEvent.click(screen.getByRole("button", { name: "Deny and send" }));

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "Use the other file" });
  });
});

describe("PromptBox pending question", () => {
  it.each(["Question", "Elicitation"] as const)("pending_%s_should_offer_a_reply_without_deny_wording", async (kind) => {
    render(<Composer session={session({ status: "Idle" })} events={[]} context={null} pending={kind} />);

    expect(screen.getByLabelText("Message the agent")).toHaveAttribute("placeholder", "Answer in the card above or type a different reply");
    const send = screen.getByRole("button", { name: "Send reply" });
    await userEvent.hover(send);
    expect((await screen.findAllByText("Sending skips the question and uses your message as the answer")).length).toBeGreaterThan(0);
    expect(screen.queryByText(/deny/i)).not.toBeInTheDocument();
  });

  it("pending_plan_should_offer_feedback", () => {
    render(<Composer session={session({ status: "Idle" })} events={[]} context={null} pending="Plan" />);

    expect(screen.getByRole("button", { name: "Send feedback" })).toBeInTheDocument();
  });
});

describe("PromptBox tooltips", () => {
  it.each([
    ["Attach files", /Attach files\. You can also paste or drop them here/],
    ["/ commands", /Show chat commands\. Type \/ at the start of a message\s*\//],
    ["Ask before edits", /Permission mode\. Same as \/mode in the composer/]
  ])("%s_should_explain_itself_in_a_tooltip", async (name, text) => {
    connectFakeHost({});
    render(<Composer session={session({ status: "Idle", mode: "default" })} events={[]} context={null} />);

    await userEvent.hover(screen.getByRole("button", { name }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent(text);
  });
});

describe("PromptBox blocked agent", () => {
  afterEach(() => agentCatalogStore.set(initialAgentCatalogState));

  it("blocked_agent_should_say_why_send_is_disabled", async () => {
    agentCatalogStore.set({
      ...initialAgentCatalogState,
      loaded: true,
      catalog: agentCatalog({
        agents: [
          catalogAgent({
            readiness: { ...catalogAgent().readiness, state: "NotReady", message: { code: "Agent.NotSignedIn", text: "Sign in to Claude first.", values: {} } }
          })
        ]
      })
    });
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "Hello");

    expect(screen.getByRole("button", { name: /Send/ })).toBeDisabled();
    expect(screen.getByTestId("composer-blocked")).toHaveTextContent("Sign in to Claude first.");
  });
});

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
    await userEvent.type(screen.getByLabelText("Message the agent"), "Read this{Control>}{Enter}{/Control}");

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

  it("empty_composer_should_show_send_as_clearly_disabled", () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    const send = screen.getByRole("button", { name: /Send/ });
    expect(send).toBeDisabled();
    expect(send.className).toContain("disabled:bg-raised");
    expect(send.className).toContain("disabled:text-faint");
  });

  it("rejected_file_should_show_reason_and_not_block_sending_text", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File([], "empty.txt", { type: "text/plain" }));
    expect(screen.getByText("empty.txt is empty.")).toBeInTheDocument();
    await userEvent.type(screen.getByLabelText("Message the agent"), "Hi{Control>}{Enter}{/Control}");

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

    await userEvent.type(screen.getByLabelText("Message the agent"), "Fix the tests{Control>}{Enter}{/Control}");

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

  it("enter_should_add_new_line_and_only_mod_enter_should_send", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "line one{Enter}line two");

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

  it.each(["{Enter}", "{Escape}", "{Backspace}"])("commands_button_should_give_the_draft_back_after_%s", async (key) => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);
    const input = screen.getByLabelText("Message the agent");
    await userEvent.type(input, "half a thought");

    await userEvent.click(screen.getByRole("button", { name: "/ commands" }));
    expect(input).toHaveValue("/");
    if (key === "{Enter}") {
      await userEvent.type(input, "cost");
    }
    await userEvent.keyboard(key);

    expect(input).toHaveValue("half a thought");
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("sending_an_agent_command_should_give_the_draft_back", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} />);
    const input = screen.getByLabelText("Message the agent");
    await userEvent.type(input, "half a thought");

    await userEvent.click(screen.getByRole("button", { name: "/ commands" }));
    await userEvent.type(input, "review the diff{Control>}{Enter}{/Control}");

    await waitFor(() => expect(posts(fetcher, "/messages")).toHaveLength(1));
    expect(input).toHaveValue("half a thought");
  });

  it("commands_button_should_keep_the_draft_when_the_view_closes", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    const view = render(<Composer session={idle} events={[]} context={null} />);
    await userEvent.type(screen.getByLabelText("Message the agent"), "half a thought");
    await userEvent.click(screen.getByRole("button", { name: "/ commands" }));

    view.unmount();
    render(<Composer session={idle} events={[]} context={null} />);

    expect(screen.getByLabelText("Message the agent")).toHaveValue("half a thought");
  });

  it("usage_command_should_open_the_limits_panel_and_not_send_message", async () => {
    const idle = session({ status: "Idle", agentId: "codex" });
    const fetcher = connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/usage{Control>}{Enter}{/Control}");

    expect(limitsPanelStore.get()).toBe(true);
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

    await userEvent.type(screen.getByLabelText("Message the agent"), "/compact now{Control>}{Enter}{/Control}");

    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toEqual({ prompt: "/compact now" });
  });

  it("escape_should_interrupt_and_stop_should_sit_next_to_send_while_working", async () => {
    const running = session({ status: "Running" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/interrupt": { body: running } });
    render(<Composer session={running} events={[]} context={null} />);

    expect(screen.getByRole("button", { name: /Send/ })).toBeInTheDocument();
    await userEvent.type(screen.getByLabelText("Message the agent"), "{Escape}");

    expect(posts(fetcher, "/interrupt")).toHaveLength(1);
    expect(screen.getByRole("button", { name: /Stop/ })).toHaveAttribute("aria-busy", "true");
  });

  it("text_typed_while_sending_should_be_sent_as_its_own_message", async () => {
    const idle = session({ status: "Idle" });
    let release: () => void = () => undefined;
    const first = new Promise<void>((resolve) => {
      release = resolve;
    });
    const bodies: unknown[] = [];
    const fetcher = connectFakeHost({
      "POST /api/agents/agent-1/messages": (init) => {
        bodies.push(JSON.parse(String(init?.body)));
        return { body: idle };
      }
    });
    const answer = fetcher.getMockImplementation()!;
    let held = false;
    fetcher.mockImplementation(async (input, init) => {
      if (!held && String(input).endsWith("/messages")) {
        held = true;
        const response = answer(input, init);
        await first;
        return response;
      }

      return answer(input, init);
    });
    render(<Composer session={idle} events={[]} context={null} />);
    const box = screen.getByLabelText("Message the agent");

    await userEvent.type(box, "First{Control>}{Enter}{/Control}");
    expect(box).toHaveValue("");
    await userEvent.type(box, "Second{Control>}{Enter}{/Control}");
    expect(bodies).toEqual([{ prompt: "First" }]);
    release();

    await waitFor(() => expect(bodies).toEqual([{ prompt: "First" }, { prompt: "Second" }]));
    expect(box).toHaveValue("");
  });

  it("send_button_should_leave_the_cursor_in_the_message_before_the_host_answers", async () => {
    const fetcher = connectFakeHost({});
    fetcher.mockImplementation(() => new Promise(() => undefined));
    render(<Composer session={session({ status: "Idle" })} events={[]} context={null} />);
    const box = screen.getByLabelText("Message the agent");

    await userEvent.type(box, "First");
    await userEvent.click(screen.getByRole("button", { name: "Send ↑" }));
    await userEvent.keyboard("Second");

    expect(box).toHaveFocus();
    expect(box).toHaveValue("Second");
  });

  it("failed_send_should_put_the_text_back", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({ "POST /api/agents/agent-1/messages": { status: 500, body: { title: "Failed" } } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "Keep me{Control>}{Enter}{/Control}");

    await waitFor(() => expect(screen.getByLabelText("Message the agent")).toHaveValue("Keep me"));
  });

  it("draft_should_come_back_after_leaving_the_chat_without_opening_the_slash_menu", async () => {
    connectFakeHost({});
    const { unmount } = render(<Composer session={session({ status: "Idle" })} events={[]} context={null} />);
    await userEvent.type(screen.getByLabelText("Message the agent"), "/cl");
    unmount();
    render(<Composer session={session({ status: "Idle" })} events={[]} context={null} />);

    expect(screen.getByLabelText("Message the agent")).toHaveValue("/cl");
    expect(screen.queryByRole("option")).not.toBeInTheDocument();
    await userEvent.type(screen.getByLabelText("Message the agent"), "e");
    expect(screen.getByRole("option", { name: /\/clear/ })).toBeInTheDocument();
  });

  it("slash_menu_should_offer_stop_only_while_a_reply_runs_and_no_old_names", async () => {
    connectFakeHost({});
    const { rerender } = render(<Composer session={session({ status: "Idle" })} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/");
    const idleNames = screen.getAllByRole("option").map((option) => option.querySelector("code")?.textContent);
    expect(idleNames).toEqual(["/mode", "/clear", "/diff", "/cost", "/usage", "/help", "/end"]);

    rerender(<Composer session={session({ status: "Running" })} events={[]} context={null} />);
    expect(screen.getAllByRole("option")[0].querySelector("code")).toHaveTextContent("/stop");
  });

  it("cost_command_should_count_cached_input", async () => {
    connectFakeHost({});
    const usage = { model: null, inputTokens: 4, cachedInputTokens: 25900, cacheWriteTokens: 100, outputTokens: 232, reasoningTokens: 0, contextTokens: null, contextWindow: null, occurredAt: null };
    render(<Composer session={session({ status: "Idle", totalCostUsd: 0.24 })} events={[event(1, { kind: "Usage", inputTokens: 4, outputTokens: 232, usage })]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/cost{Control>}{Enter}{/Control}");

    expect(toast.info).toHaveBeenCalledWith("This session: $0.24 · 26.0k in, 232 out", { id: "cost-agent-1" });
  });

  it("clear_dialog_should_not_look_destructive", async () => {
    connectFakeHost({});
    render(<Composer session={session({ status: "Idle" })} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/clear{Control>}{Enter}{/Control}");

    expect(await screen.findByRole("button", { name: "Clear" })).not.toHaveAttribute("data-variant", "destructive");
  });

  it("clear_command_should_post_clear_and_not_send_message", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/clear": { body: session({ externalSessionId: null }) } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/clear{Control>}{Enter}{/Control}");
    expect(posts(fetcher, "/clear")).toHaveLength(0);
    await userEvent.click(await screen.findByRole("button", { name: "Clear" }));

    expect(posts(fetcher, "/clear")).toHaveLength(1);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");
  });

  it("end_command_should_ask_before_ending_the_session", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/stop": { body: session({ status: "Stopped" }) } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/end{Control>}{Enter}{/Control}");

    expect(await screen.findByRole("alertdialog", { name: "End this session?" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(posts(fetcher, "/stop")).toHaveLength(0);
  });

  it("double_slash_should_send_the_agents_own_command", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: idle } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "//clear{Control>}{Enter}{/Control}");

    await waitFor(() => expect(posts(fetcher, "/messages")).toHaveLength(1));
    expect(JSON.parse(String(posts(fetcher, "/messages")[0][1]?.body))).toMatchObject({ prompt: "/clear" });
    expect(posts(fetcher, "/clear")).toHaveLength(0);
  });

  it("mode_command_should_show_modes_inline_and_post_picked_mode", async () => {
    const idle = session({ status: "Idle", mode: "acceptEdits" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/mode": { body: session({ mode: "plan" }) } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/mo{Control>}{Enter}{/Control}");

    expect(screen.getByLabelText("Message the agent")).toHaveValue("/mode ");
    expect(screen.getByRole("listbox", { name: "Modes" })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /Accept edits/ })).toHaveAttribute("aria-current", "true");
    expect(screen.getAllByRole("option").map((option) => option.querySelector("code")?.textContent)).toEqual(["Ask before edits", "Accept edits", "Plan only"]);
    await userEvent.type(screen.getByLabelText("Message the agent"), "pl{Control>}{Enter}{/Control}");

    expect(JSON.parse(String(posts(fetcher, "/mode")[0][1]?.body))).toEqual({ mode: "plan" });
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("mode_chip_should_show_agent_and_mode_and_post_the_picked_mode", async () => {
    const idle = session({ status: "Idle", mode: "acceptEdits" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/mode": { body: session({ mode: "plan" }) } });
    render(<Composer session={idle} events={[]} context={null} />);

    const chip = screen.getByRole("button", { name: /Accept edits$/ });
    await userEvent.click(chip);
    await userEvent.click(await screen.findByRole("menuitem", { name: /^Plan only/ }));

    await waitFor(() => expect(posts(fetcher, "/mode")).toHaveLength(1));
    expect(JSON.parse(String(posts(fetcher, "/mode")[0][1]?.body))).toEqual({ mode: "plan" });
  });

  it("model_chip_should_show_the_session_model_offer_only_its_agent_and_post_the_change", async () => {
    const idle = session({ status: "Idle", model: "sonnet", effort: null });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/model": { body: session({ model: "opus", effort: "high" }) } });
    render(<Composer session={idle} events={[]} context={null} />);

    const chip = screen.getByTestId("agent-model-picker");
    expect(chip).toHaveAccessibleName("Agent and model: Claude · Sonnet 5.5");
    await userEvent.click(chip);
    expect(await screen.findByRole("menuitem", { name: /^Codex/ })).toHaveAttribute("aria-disabled", "true");
    await userEvent.click(screen.getByRole("menuitem", { name: "Claude" }));
    await userEvent.click(await screen.findByRole("menuitemradio", { name: "Opus 5.5" }));

    await waitFor(() => expect(posts(fetcher, "/model")).toHaveLength(1));
    expect(JSON.parse(String(posts(fetcher, "/model")[0][1]?.body))).toEqual({ model: "opus", effort: null });
  });

  it("model_chip_should_post_default_as_null", async () => {
    const idle = session({ status: "Idle", model: "opus", effort: "high" });
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/model": { body: session() } });
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.click(screen.getByTestId("agent-model-picker"));
    await userEvent.click(await screen.findByRole("menuitemradio", { name: /^Default/ }));

    await waitFor(() => expect(posts(fetcher, "/model")).toHaveLength(1));
    expect(JSON.parse(String(posts(fetcher, "/model")[0][1]?.body))).toEqual({ model: null, effort: "high" });
  });

  it("mode_command_with_unknown_mode_should_not_post", async () => {
    const idle = session({ status: "Idle" });
    const fetcher = connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/mode yolo{Control>}{Enter}{/Control}");

    expect(posts(fetcher, "/mode")).toHaveLength(0);
    expect(posts(fetcher, "/messages")).toHaveLength(0);
  });

  it("help_command_should_list_clear_and_mode", async () => {
    const idle = session({ status: "Idle" });
    connectFakeHost({});
    render(<Composer session={idle} events={[]} context={null} />);

    await userEvent.type(screen.getByLabelText("Message the agent"), "/help{Control>}{Enter}{/Control}");

    const dialog = await screen.findByRole("dialog");
    expect(dialog).toHaveTextContent("/clear");
    expect(dialog).toHaveTextContent("/mode <mode>");
  });
});

describe("PromptBox draft and focus", () => {
  it("draft_should_survive_leaving_the_chat_and_belong_to_its_session", async () => {
    connectFakeHost({});
    const box = (id: string) => <Composer key={id} session={session({ id })} events={[]} context={null} />;
    const { rerender } = render(box("agent-1"));
    await userEvent.type(screen.getByLabelText("Message the agent"), "Half a thought");

    rerender(box("agent-2"));
    expect(screen.getByLabelText("Message the agent")).toHaveValue("");

    rerender(box("agent-1"));
    expect(screen.getByLabelText("Message the agent")).toHaveValue("Half a thought");
  });

  it("attaching_a_file_should_return_the_cursor_to_the_message", async () => {
    connectFakeHost({ "POST /api/attachments": uploaded("a1", "shot.png") });
    const { container } = render(<Composer session={session()} events={[]} context={null} />);
    await userEvent.click(screen.getByRole("button", { name: "Attach files" }));

    await userEvent.upload(container.querySelector<HTMLInputElement>("input[type=file]")!, new File(["png"], "shot.png", { type: "image/png" }));

    await waitFor(() => expect(screen.getByLabelText("Message the agent")).toHaveFocus());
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
