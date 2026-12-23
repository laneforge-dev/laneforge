import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { event, session } from "../../test/fixtures";
import { EventStream } from "./EventStream";
import { QueuedMessageList } from "./QueuedMessageList";
import type { AgentAttachment } from "../../api/types/agents";
import { AttachmentDropZone } from "../../components/attachments/AttachmentDropZone";
import { AttachmentTray } from "../../components/attachments/AttachmentTray";
import type { ComposerAttachment } from "../../components/attachments/useAttachments";
import { PromptBubble } from "./timeline/PromptBubble";

function attachment(overrides: Partial<AgentAttachment>): AgentAttachment {
  return { id: "a1", name: "shot.png", mediaType: "image/png", sizeBytes: 2048, kind: "Image", delivery: "Native", ...overrides };
}

function filesTransfer(files: File[]) {
  return { dataTransfer: { types: ["Files"], files, dropEffect: "none" } };
}

describe("AttachmentDropZone", () => {
  it("dragging_files_should_show_overlay_and_drop_should_attach_them", () => {
    const onFiles = vi.fn();
    render(
      <AttachmentDropZone onFiles={onFiles}>
        <p>Chat</p>
      </AttachmentDropZone>
    );
    const zone = screen.getByText("Chat").parentElement!;
    const file = new File(["x"], "log.txt", { type: "text/plain" });

    fireEvent.dragEnter(zone, filesTransfer([file]));
    expect(screen.getByRole("status")).toHaveTextContent("Drop files to attach");
    fireEvent.drop(zone, filesTransfer([file]));

    expect(onFiles).toHaveBeenCalledWith([file]);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it("dragging_text_should_not_show_overlay", () => {
    render(
      <AttachmentDropZone onFiles={vi.fn()}>
        <p>Chat</p>
      </AttachmentDropZone>
    );

    fireEvent.dragEnter(screen.getByText("Chat").parentElement!, { dataTransfer: { types: ["text/plain"], files: [] } });

    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });
});

describe("Sent attachments", () => {
  const original = URL.createObjectURL;

  afterEach(() => {
    URL.createObjectURL = original;
  });

  it("prompt_should_show_thumbnail_file_card_and_sent_as_file_hint", async () => {
    connectFakeHost({ "GET /api/agents/agent-1/attachments/a1": { body: {} } });
    URL.createObjectURL = vi.fn(() => "blob:shot");
    render(
      <EventStream
        loading={false}
        context={null}
        events={[
          event(1, {
            kind: "Prompt",
            text: "Look",
            attachments: [
              attachment({}),
              attachment({ id: "a2", name: "spec.pdf", mediaType: "application/pdf", kind: "File", delivery: "Path", sizeBytes: 3 * 1024 * 1024 }),
              attachment({ id: "a3", name: "logs.zip", mediaType: "application/zip", kind: "File", delivery: "Path" })
            ]
          })
        ]}
      />
    );

    const thumbnail = await screen.findByRole("img", { name: "shot.png" });
    expect(thumbnail).toHaveAttribute("src", "blob:shot");
    expect(screen.getByText("3 MB · sent as a file")).toBeInTheDocument();
    expect(screen.getByText("2 KB")).toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Preview shot.png" }));

    expect(await screen.findByRole("dialog", { name: "shot.png" })).toBeInTheDocument();
  });

  it("queued_message_should_list_attachment_names", () => {
    render(
      <QueuedMessageList
        session={session({
          queuedMessages: [{ id: "q1", text: "", createdAt: "2026-12-07T10:00:00Z", state: "Queued", updatedAt: "2026-12-07T10:00:00Z", attachments: [attachment({ delivery: "Path" })] }]
        })}
      />
    );

    expect(screen.getByText("shot.png")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Cancel message: shot.png" })).toBeInTheDocument();
  });
});

describe("AttachmentTray", () => {
  it("shows_the_full_file_name_and_a_remove_button_reachable_by_tab", async () => {
    const onRemove = vi.fn();
    const name = "attach-test-with-a-long-name.txt";
    render(<AttachmentTray items={[{ localId: "l1", name, mediaType: "text/plain", sizeBytes: 12, kind: "File", status: "ready", uploadedId: "u1", previewUrl: null, error: null } satisfies ComposerAttachment]} onRemove={onRemove} />);

    expect(screen.getByText(name).closest("li")).toHaveAttribute("title", name);
    await userEvent.tab();
    const remove = screen.getByRole("button", { name: `Remove ${name}` });
    expect(remove).toHaveFocus();
    expect(remove.className).not.toContain("opacity-0");
    await userEvent.keyboard("{Enter}");

    expect(onRemove).toHaveBeenCalledWith("l1");
  });
});

describe("PromptBubble", () => {
  it("shows_only_the_message_in_the_bubble", () => {
    render(<PromptBubble text="Hello" sessionId="s1" attachments={[]} />);

    expect(screen.getByRole("article").textContent).toBe("Hello");
  });
});
