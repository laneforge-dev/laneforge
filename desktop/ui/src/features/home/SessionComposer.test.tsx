import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { agentCatalogStore } from "../../domain/agentCatalog/agentCatalogStore";
import { readDraft, sessionDraftKey } from "../../domain/drafts/drafts";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, session } from "../../test/fixtures";
import { SessionComposer } from "./SessionComposer";

function renderComposer(id = "agent-1") {
  return render(<SessionComposer session={session({ id, status: "Idle" })} name="login" />);
}

function sentMessages(fetcher: ReturnType<typeof connectFakeHost>) {
  return fetcher.mock.calls.filter(([url]) => String(url).endsWith("/messages"));
}

function box(): HTMLElement {
  return screen.getByRole("textbox", { name: "Message login" });
}

describe("SessionComposer", () => {
  it("send_should_post_the_message_and_clear_the_box", async () => {
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: session() } });
    renderComposer();

    await userEvent.type(box(), "Ship it{Control>}{Enter}{/Control}");

    await waitFor(() => expect(sentMessages(fetcher)).toHaveLength(1));
    expect(JSON.parse(String(sentMessages(fetcher)[0][1]?.body))).toEqual({ prompt: "Ship it" });
    expect(box()).toHaveValue("");
  });

  it("send_button_should_leave_the_cursor_in_the_message", async () => {
    connectFakeHost({ "POST /api/agents/agent-1/messages": { body: session() } });
    renderComposer();

    await userEvent.type(box(), "Ship it");
    await userEvent.click(screen.getByRole("button", { name: "Send ↑" }));

    expect(box()).toHaveFocus();
  });

  it("typed_text_should_be_shared_with_the_chat_and_survive_closing_the_panel", async () => {
    connectFakeHost({});
    const { unmount } = renderComposer();
    await userEvent.type(box(), "Half a message");
    unmount();

    expect(readDraft(sessionDraftKey("agent-1"))).toBe("Half a message");
    renderComposer();
    expect(box()).toHaveValue("Half a message");
  });

  it("a_failed_send_should_keep_the_text_as_a_draft", async () => {
    connectFakeHost({ "POST /api/agents/agent-1/messages": { status: 500, body: {} } });
    renderComposer();
    await userEvent.type(box(), "Try this{Control>}{Enter}{/Control}");

    await waitFor(() => expect(readDraft(sessionDraftKey("agent-1"))).toBe("Try this"));
    expect(box()).toHaveValue("Try this");
  });

  it("each_session_should_get_its_own_draft_back", async () => {
    connectFakeHost({});
    const first = renderComposer();
    await userEvent.type(box(), "For login");
    first.unmount();
    const other = renderComposer("agent-2");
    expect(box()).toHaveValue("");
    other.unmount();
    renderComposer();

    expect(box()).toHaveValue("For login");
  });

  it("blocked_agent_should_disable_send_and_say_why", async () => {
    const readiness = { ...catalogAgent().readiness, state: "NotReady" as const, message: { code: "Agent.NotSignedIn", text: "Sign in to Claude first.", values: {} } };
    agentCatalogStore.set((current) => ({ ...current, catalog: agentCatalog({ agents: [catalogAgent({ readiness })] }) }));
    const fetcher = connectFakeHost({});
    renderComposer();

    await userEvent.type(box(), "Hello{Control>}{Enter}{/Control}");

    expect(screen.getByRole("button", { name: /^Send/ })).toBeDisabled();
    expect(screen.getByLabelText(/Sign in to Claude first\./)).toBeInTheDocument();
    expect(sentMessages(fetcher)).toHaveLength(0);
    expect(box()).toHaveValue("Hello");
  });
});
