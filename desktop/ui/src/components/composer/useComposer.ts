import { useRef, useState, type ClipboardEvent } from "react";
import { readDraft, useDraft, writeDraft, type DraftKey } from "../../domain/drafts/drafts";
import { pastedFiles } from "../attachments/attachmentFiles";
import type { AttachmentsController } from "../attachments/useAttachments";

export interface ComposerMessage {
  text: string;
  attachmentIds: string[];
}

export interface ComposerTarget<TOption = void> {
  draftKey: DraftKey;
  attachments?: AttachmentsController;
  blocked?: string | null;
  acceptsEmpty?: boolean;
  queuesMessages?: boolean;
  send: (message: ComposerMessage, option: TOption) => Promise<void>;
  onFailure: (error: unknown) => void;
}

export interface Composer<TOption = void> {
  text: string;
  setText: (text: string) => void;
  sending: boolean;
  empty: boolean;
  canSubmit: boolean;
  submit: (option: TOption) => Promise<void>;
  onPaste: (event: ClipboardEvent) => void;
}

function restoreDraft(key: DraftKey, unsent: string): void {
  if (unsent === "") {
    return;
  }

  const current = readDraft(key);
  writeDraft(key, current.trim() === "" ? unsent : `${unsent}\n${current}`);
}

export function useComposer<TOption = void>(target: ComposerTarget<TOption>): Composer<TOption> {
  const { draftKey, attachments, blocked = null, acceptsEmpty = false, queuesMessages = false } = target;
  const [text, setText] = useDraft(draftKey);
  const [sendingCount, setSendingCount] = useState(0);
  const deliveries = useRef<Promise<void>>(Promise.resolve());
  const undelivered = useRef(0);
  const attachmentsInFlight = useRef(new Set<string>());
  const empty = text.trim() === "" && (attachments?.readyIds.length ?? 0) === 0;
  const canSubmit = !blocked && !attachments?.uploading && (acceptsEmpty || !empty);

  const trackDelivery = (change: 1 | -1) => {
    undelivered.current += change;
    setSendingCount(undelivered.current);
  };

  const deliver = async (message: ComposerMessage, option: TOption) => {
    try {
      await target.send(message, option);
      attachments?.sent();
    } catch (error) {
      restoreDraft(draftKey, message.text);
      target.onFailure(error);
    } finally {
      message.attachmentIds.forEach((id) => attachmentsInFlight.current.delete(id));
      trackDelivery(-1);
    }
  };

  const submit = async (option: TOption) => {
    const message: ComposerMessage = {
      text: readDraft(draftKey).trim(),
      attachmentIds: (attachments?.readyIds ?? []).filter((id) => !attachmentsInFlight.current.has(id))
    };
    const nothingToSend = message.text === "" && message.attachmentIds.length === 0 && !acceptsEmpty;
    if (!canSubmit || nothingToSend || (undelivered.current > 0 && !queuesMessages)) {
      return;
    }

    setText("");
    message.attachmentIds.forEach((id) => attachmentsInFlight.current.add(id));
    trackDelivery(1);
    deliveries.current = deliveries.current.then(() => deliver(message, option));
    await deliveries.current;
  };

  const onPaste = (event: ClipboardEvent) => {
    const files = pastedFiles(event);
    if (attachments && files.length > 0) {
      event.preventDefault();
      attachments.add(files);
    }
  };

  return { text, setText, sending: sendingCount > 0, empty, canSubmit, submit, onPaste };
}
