import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { agentEventsStore, agentsStore } from "../../state/stores";
import { event, session } from "../../test/fixtures";
import type { PendingInput } from "../../api/types/pendingInputs";
import { PendingInputCard } from "./PendingInputCard";
import { inputDraftKey, readDraft, sessionDraftKey, writeDraft } from "../../domain/drafts/drafts";
import { connectFakeHost } from "../../test/fakeHost";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";

const approval: PendingInput = {
  id: "input-1",
  sessionId: "session-1",
  laneId: "lane-1",
  kind: "Approval",
  source: "Managed",
  status: "Open",
  action: "RunCommand",
  title: "pnpm test",
  detail: null,
  reason: null,
  workingDirectory: null,
  toolName: "Bash",
  toolUseId: "tool-1",
  toolInput: "{\"command\":\"pnpm test\"}",
  questions: [],
  canAllowForSession: false,
  isSubagent: false,
  createdAt: new Date().toISOString(),
  resolvedAt: null,
  decision: null
};

const question: PendingInput = {
  ...approval,
  id: "input-2",
  kind: "Question",
  action: "AnswerQuestions",
  title: "Keep the old coupon field?",
  toolName: "AskUserQuestion",
  toolInput: null,
  questions: [
    {
      header: "Coupon",
      question: "Keep the old coupon field?",
      multiSelect: false,
      options: [{ label: "Keep it", description: null }, { label: "Remove it", description: null }]
    }
  ]
};

const plan: PendingInput = { ...approval, id: "input-3", kind: "Plan", title: "Review the plan", detail: "1. Read\n2. Write", toolInput: null };

async function settled(name: string | RegExp) {
  await waitFor(() => expect(screen.getByRole("button", { name })).not.toHaveAttribute("aria-disabled"));
}

describe("PendingInputCard", () => {
  afterEach(() => {
    pendingInputsStore.set([]);
    agentsStore.set({});
    agentEventsStore.set({});
  });

  it("suggests_allow_for_session_when_the_same_kind_was_allowed_before", () => {
    const allowed = (sequence: number) =>
      event(sequence, {
        sessionId: "session-1",
        kind: "InputResolved",
        inputResolution: { kind: "Approval", action: "RunCommand", toolName: "Bash", subject: "git status", decision: "Allow", message: null, planMode: null, answers: null }
      });
    agentEventsStore.set({ "session-1": [allowed(1), allowed(2)] });

    const { rerender } = render(<PendingInputCard input={{ ...approval, canAllowForSession: true }} />);
    expect(screen.getByTestId("allow-for-session-hint")).toHaveTextContent("You allowed 2 requests like this once already. Allow for session to stop asking for this kind.");

    rerender(<PendingInputCard input={{ ...approval, canAllowForSession: false }} />);
    expect(screen.queryByTestId("allow-for-session-hint")).not.toBeInTheDocument();

    rerender(<PendingInputCard input={{ ...approval, action: "EditFile", canAllowForSession: true }} />);
    expect(screen.queryByTestId("allow-for-session-hint")).not.toBeInTheDocument();
  });

  it("compact_approval_should_show_one_header_line_clamp_the_command_and_move_hints_into_tooltips", async () => {
    const allowed = event(1, {
      sessionId: "session-1",
      kind: "InputResolved",
      inputResolution: { kind: "Approval", action: "RunCommand", toolName: "Bash", subject: "git status", decision: "Allow", message: null, planMode: null, answers: null }
    });
    agentEventsStore.set({ "session-1": [allowed] });
    const command = ["pnpm install", "pnpm lint", "pnpm test", "pnpm build"].join("\n");
    render(<PendingInputCard input={{ ...approval, title: "Run a command", reason: "Checks the build", detail: command, canAllowForSession: true }} shortcuts compact />);

    const card = screen.getByRole("article", { name: "Run a command" });
    expect(card).not.toHaveTextContent("Approval");
    expect(card.querySelector("time")).toBeNull();
    expect(card.querySelector("[data-pending-reason]")).toHaveTextContent("· Checks the build");
    expect(screen.queryByTestId("allow-for-session-hint")).not.toBeInTheDocument();
    expect(card.querySelector("code")).toHaveAttribute("data-clamped");

    await userEvent.click(screen.getByRole("button", { name: "Show full command" }));
    expect(card.querySelector("[data-clamped]")).toBeNull();
    expect(card.querySelector("pre")?.textContent).toBe(command);

    await userEvent.hover(screen.getByRole("button", { name: /^Allow for session/ }));
    expect(await screen.findByRole("tooltip")).toHaveTextContent("You allowed a request like this once already.");
    expect(screen.getByRole("button", { name: /^Deny/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^Allow once/ })).toBeInTheDocument();
  });

  it("shows_the_kind_once_and_lane_relative_paths_with_the_absolute_path_on_hover", () => {
    agentsStore.set({ "session-1": session({ id: "session-1", cwd: "/private/tmp/w/alpha" }) });
    render(
      <PendingInputCard
        input={{ ...approval, action: "EditFile", title: "Edit notes.md", detail: "/private/tmp/w/alpha/docs/notes.md", workingDirectory: "/private/tmp/w/alpha/docs" }}
      />
    );

    expect(screen.getByText("Approval")).toBeInTheDocument();
    expect(screen.queryByText("Edit a file")).not.toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Edit notes.md" })).toHaveAttribute("title", "/private/tmp/w/alpha/docs/notes.md");
    expect(screen.queryByText(/private\/tmp/)).not.toBeInTheDocument();
    const paths = document.querySelectorAll("[data-slot=path-text]");
    expect([...paths].map((path) => path.textContent)).toEqual(["docs/notes.md", "docs"]);
    expect(paths[0]).toHaveAttribute("title", "/private/tmp/w/alpha/docs/notes.md");
  });

  it("hides_the_working_directory_and_file_path_when_they_add_nothing_to_the_title", () => {
    agentsStore.set({ "session-1": session({ id: "session-1", cwd: "/tmp/w/alpha" }) });
    render(<PendingInputCard input={{ ...approval, action: "EditFile", title: "Edit notes.md", detail: "/private/tmp/w/alpha/notes.md", workingDirectory: "/private/tmp/w/alpha" }} />);

    expect(document.querySelectorAll("[data-slot=path-text]")).toHaveLength(0);
    expect(screen.queryByText(/notes\.md$/, { selector: "pre" })).not.toBeInTheDocument();
  });

  it("shows_a_single_question_once_when_it_is_the_title", () => {
    render(<PendingInputCard input={question} />);

    expect(screen.getAllByText("Keep the old coupon field?").filter((element) => !element.classList.contains("sr-only"))).toHaveLength(1);
    expect(screen.getByRole("radiogroup", { name: "Keep the old coupon field?" })).toBeInTheDocument();
  });

  it("keeps_every_question_visible_when_there_are_several", () => {
    const second = { ...question.questions[0], question: "Move it to the summary?" };
    render(<PendingInputCard input={{ ...question, title: "Answer the questions", questions: [question.questions[0], second] }} />);

    expect(screen.getByText("Keep the old coupon field?")).not.toHaveClass("sr-only");
    expect(screen.getByText("Move it to the summary?")).not.toHaveClass("sr-only");
  });


  it("keeps_the_tool_input_closed_and_lets_it_open", async () => {
    const user = userEvent.setup();
    render(<PendingInputCard input={{ ...approval, toolInput: "{\"command\":\"pnpm test\",\"timeout\":60000}" }} />);

    const trigger = screen.getByRole("button", { name: "Tool input" });
    expect(trigger).toHaveAttribute("aria-expanded", "false");

    await user.click(trigger);

    expect(trigger).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByText(/"timeout": 60000/)).toBeInTheDocument();
  });

  it("hides_the_tool_input_when_it_only_repeats_what_the_card_shows", () => {
    render(<PendingInputCard input={approval} />);

    expect(screen.queryByRole("button", { name: "Tool input" })).not.toBeInTheDocument();
  });

  it("asks_for_no_denial_reason_on_an_approval", () => {
    render(<PendingInputCard input={approval} />);

    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
  });

  it("answers_with_a_from_anywhere_when_window_shortcuts_are_on", async () => {
    const fetcher = connectFakeHost({ "POST /api/pending-inputs/input-1/answer": { body: { ...approval, status: "Answered" } } });
    const user = userEvent.setup();
    render(<PendingInputCard input={{ ...approval, canAllowForSession: true }} shortcuts windowShortcuts />);

    await settled(/^Allow for session/);
    await user.keyboard("{Shift>}A{/Shift}");

    await waitFor(() => expect(fetcher).toHaveBeenCalledTimes(1));
    expect(JSON.parse(String(fetcher.mock.calls[0][1]?.body))).toEqual({ decision: "AllowForSession" });
  });

  it("ignores_shortcuts_typed_into_a_text_field", async () => {
    const fetcher = connectFakeHost({});
    const user = userEvent.setup();
    render(
      <>
        <textarea aria-label="Composer" />
        <PendingInputCard input={approval} shortcuts windowShortcuts />
      </>
    );

    await user.type(screen.getByRole("textbox", { name: "Composer" }), "ad");

    expect(fetcher).not.toHaveBeenCalled();
  });

  it("revision_notes_should_come_back_after_navigation_and_stay_apart_from_the_chat_draft", async () => {
    connectFakeHost({});
    writeDraft(sessionDraftKey(plan.sessionId), "Chat text");
    const { unmount } = render(<PendingInputCard input={plan} />);
    await userEvent.type(screen.getByRole("textbox"), "Split step two");
    unmount();
    render(<PendingInputCard input={plan} />);

    expect(screen.getByRole("textbox")).toHaveValue("Split step two");
    expect(readDraft(sessionDraftKey(plan.sessionId))).toBe("Chat text");
  });

  it("keep_planning_should_send_the_notes_and_remove_their_draft", async () => {
    const fetcher = connectFakeHost({ "POST /api/pending-inputs/input-3/answer": { body: { ...plan, status: "Answered" } } });
    render(<PendingInputCard input={plan} />);
    await userEvent.type(screen.getByRole("textbox"), "Split step two");
    await settled("Keep planning");
    await userEvent.click(screen.getByRole("button", { name: "Keep planning" }));

    await waitFor(() => expect(fetcher).toHaveBeenCalledOnce());
    expect(JSON.parse(String(fetcher.mock.calls[0][1]?.body))).toEqual({ decision: "Deny", message: "Split step two" });
    expect(readDraft(inputDraftKey(plan.id))).toBe("");
  });

  it("failed_answer_should_put_the_notes_back", async () => {
    connectFakeHost({ "POST /api/pending-inputs/input-3/answer": { status: 500, body: { title: "Failed" } } });
    render(<PendingInputCard input={plan} />);
    await userEvent.type(screen.getByRole("textbox"), "Split step two");
    await settled("Keep planning");
    await userEvent.click(screen.getByRole("button", { name: "Keep planning" }));

    expect(await screen.findByRole("alert")).toBeInTheDocument();
    expect(screen.getByRole("textbox")).toHaveValue("Split step two");
  });

  it("ignores_a_click_on_a_request_that_just_took_the_place_of_another", async () => {
    const second = { ...approval, id: "input-2", title: "rm -rf build" };
    const fetcher = connectFakeHost({ "POST /api/pending-inputs/input-2/answer": { body: { ...second, status: "Answered" } } });
    pendingInputsStore.set([approval, second]);
    render(<PendingInputCard input={second} />);
    await settled("Allow once");

    act(() => pendingInputsStore.set([second]));
    fireEvent.click(screen.getByRole("button", { name: "Allow once" }));
    expect(fetcher).not.toHaveBeenCalled();

    await settled("Allow once");
    fireEvent.click(screen.getByRole("button", { name: "Allow once" }));
    await waitFor(() => expect(fetcher).toHaveBeenCalledTimes(1));
  });

  it("ignores_a_click_right_after_the_request_appeared", () => {
    const fetcher = connectFakeHost({ "POST /api/pending-inputs/input-1/answer": { body: approval } });
    render(<PendingInputCard input={approval} />);

    fireEvent.click(screen.getByRole("button", { name: "Allow once" }));

    expect(fetcher).not.toHaveBeenCalled();
  });

  it("says_how_much_of_a_long_command_is_still_out_of_view", () => {
    const heights = { scrollHeight: 400, clientHeight: 100 };
    const originals = (["scrollHeight", "clientHeight"] as const).map((name) => {
      const original = Object.getOwnPropertyDescriptor(Element.prototype, name)!;
      Object.defineProperty(Element.prototype, name, { configurable: true, get: () => heights[name] });
      return [name, original] as const;
    });

    try {
      render(<PendingInputCard input={{ ...approval, title: "Run a command", detail: "echo safe\n".repeat(19) + "rm -rf build" }} />);
      expect(screen.getByText("15 more lines below")).toBeInTheDocument();

      const command = screen.getByText(/rm -rf build/);
      command.scrollTop = 300;
      fireEvent.scroll(command);
      expect(screen.getByText("End of the text")).toBeInTheDocument();
    } finally {
      originals.forEach(([name, original]) => Object.defineProperty(Element.prototype, name, original));
    }
  });

  it("puts_the_cursor_into_the_other_answer_after_a_click", async () => {
    connectFakeHost({});
    document.documentElement.dataset.inputModality = "pointer";
    render(<PendingInputCard input={question} />);

    await userEvent.click(screen.getByRole("radio", { name: "Other" }));

    expect(screen.getByRole("textbox")).toHaveFocus();
  });
});
