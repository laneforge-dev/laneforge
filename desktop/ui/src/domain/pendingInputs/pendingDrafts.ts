import { inputDraftKey, keepOnlyDrafts, readDraft, removeDraft } from "../drafts/drafts";

export function pendingDraft(inputId: string): string {
  return readDraft(inputDraftKey(inputId));
}

export function forgetPendingDraft(inputId: string): void {
  removeDraft(inputDraftKey(inputId));
}

export function keepOpenPendingDrafts(openInputIds: Iterable<string>): void {
  keepOnlyDrafts("input", openInputIds);
}
