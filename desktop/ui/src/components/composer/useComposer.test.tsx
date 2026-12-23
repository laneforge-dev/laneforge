import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { readDraft, sessionDraftKey } from "../../domain/drafts/drafts";
import type { AttachmentsController } from "../attachments/useAttachments";
import { useComposer, type ComposerMessage, type ComposerTarget } from "./useComposer";

const draftKey = sessionDraftKey("one");

function attachmentsWith(overrides: Partial<AttachmentsController>): AttachmentsController {
  return { items: [], readyIds: [], uploading: false, add: vi.fn(), remove: vi.fn(), sent: vi.fn(), ...overrides };
}

function controlledSend() {
  const calls: { message: ComposerMessage; succeed: () => void; fail: () => void }[] = [];
  const send = (message: ComposerMessage) =>
    new Promise<void>((resolve, reject) => {
      calls.push({ message, succeed: resolve, fail: () => reject(new Error("offline")) });
    });
  return { calls, send };
}

function renderComposer(overrides: Partial<ComposerTarget> = {}) {
  const { calls, send } = controlledSend();
  const onFailure = vi.fn();
  const rendered = renderHook(() => useComposer({ draftKey, send, onFailure, ...overrides }));
  const type = (text: string) => act(() => rendered.result.current.setText(text));
  const submit = () => act(async () => void rendered.result.current.submit());
  return { ...rendered, calls, onFailure, type, submit };
}

describe("useComposer", () => {
  it("submit_should_send_the_trimmed_text_and_remove_the_draft", async () => {
    const { result, calls, type, submit } = renderComposer();
    type("  Fix it \n");
    await submit();

    expect(calls[0].message).toEqual({ text: "Fix it", attachmentIds: [] });
    expect(result.current.sending).toBe(true);
    expect(readDraft(draftKey)).toBe("");

    await act(async () => calls[0].succeed());
    expect(result.current.sending).toBe(false);
    expect(readDraft(draftKey)).toBe("");
  });

  it("failed_send_should_restore_the_text_before_what_was_typed_since", async () => {
    const { result, calls, onFailure, type, submit } = renderComposer();
    type("First");
    await submit();
    type("Second");
    await act(async () => calls[0].fail());

    expect(result.current.text).toBe("First\nSecond");
    expect(onFailure).toHaveBeenCalledOnce();
  });

  it("failed_send_should_restore_the_draft_after_the_composer_was_left", async () => {
    const { calls, type, submit, unmount } = renderComposer();
    type("Keep me");
    await submit();
    unmount();
    await act(async () => calls[0].fail());

    expect(readDraft(draftKey)).toBe("Keep me");
  });

  it("a_queueing_target_should_send_messages_one_after_another", async () => {
    const { calls, type, submit } = renderComposer({ queuesMessages: true });
    type("First");
    await submit();
    type("Second");
    await submit();
    expect(calls).toHaveLength(1);

    await act(async () => calls[0].succeed());
    expect(calls.map(({ message }) => message.text)).toEqual(["First", "Second"]);
  });

  it("a_single_send_target_should_ignore_a_second_submit_and_keep_its_text", async () => {
    const { result, calls, type, submit } = renderComposer();
    type("First");
    await submit();
    type("Second");
    await submit();
    await act(async () => calls[0].succeed());

    expect(calls).toHaveLength(1);
    expect(result.current.text).toBe("Second");
  });

  it.each([
    ["blocked", { blocked: "Sign in first." }],
    ["uploading", { attachments: attachmentsWith({ uploading: true }) }]
  ])("a_%s_target_should_not_send", async (_, overrides) => {
    const { result, calls, type, submit } = renderComposer(overrides);
    type("Text");
    await submit();

    expect(result.current.canSubmit).toBe(false);
    expect(calls).toHaveLength(0);
    expect(result.current.text).toBe("Text");
  });

  it("empty_text_should_only_send_with_attachments_or_when_the_target_accepts_it", async () => {
    const plain = renderComposer();
    await plain.submit();
    expect(plain.calls).toHaveLength(0);

    const accepting = renderComposer({ acceptsEmpty: true });
    await accepting.submit();
    expect(accepting.calls).toHaveLength(1);

    const attachments = attachmentsWith({ readyIds: ["file-1"] });
    const withFile = renderComposer({ attachments });
    await withFile.submit();
    expect(withFile.calls[0].message).toEqual({ text: "", attachmentIds: ["file-1"] });
    expect(attachments.sent).not.toHaveBeenCalled();
    await act(async () => withFile.calls[0].succeed());
    expect(attachments.sent).toHaveBeenCalledOnce();
  });
});
