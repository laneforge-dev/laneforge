import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { useAttachments } from "../../components/attachments/useAttachments";
import { connectFakeHost } from "../../test/fakeHost";
import { session } from "../../test/fixtures";
import { LiveMessageBox } from "./LiveMessageBox";

const live = session({ kind: "Observed", isConnected: true });

function Box() {
  return <LiveMessageBox session={live} attachments={useAttachments(live.id)} />;
}

function sentMessages(fetcher: ReturnType<typeof connectFakeHost>) {
  return fetcher.mock.calls.filter(([url]) => String(url).endsWith("/messages"));
}

function box(): HTMLElement {
  return screen.getByRole("textbox");
}

describe("LiveMessageBox", () => {
  it("send_should_post_the_message_and_clear_the_box", async () => {
    const fetcher = connectFakeHost({ "POST /api/agents/agent-1/messages": { body: live } });
    render(<Box />);

    await userEvent.type(box(), "Look at the logs{Control>}{Enter}{/Control}");

    await waitFor(() => expect(sentMessages(fetcher)).toHaveLength(1));
    expect(JSON.parse(String(sentMessages(fetcher)[0][1]?.body))).toEqual({ prompt: "Look at the logs" });
    expect(box()).toHaveValue("");
  });

  it("failed_send_should_put_the_text_back", async () => {
    connectFakeHost({ "POST /api/agents/agent-1/messages": { status: 500, body: { title: "Failed" } } });
    render(<Box />);

    await userEvent.type(box(), "Keep me{Control>}{Enter}{/Control}");

    await waitFor(() => expect(box()).toHaveValue("Keep me"));
  });

  it("draft_should_come_back_after_leaving_the_chat", async () => {
    connectFakeHost({});
    const { unmount } = render(<Box />);
    await userEvent.type(box(), "Not done yet");
    unmount();
    render(<Box />);

    expect(box()).toHaveValue("Not done yet");
  });
});
