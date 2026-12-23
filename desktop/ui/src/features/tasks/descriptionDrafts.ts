import { useCallback } from "react";
import { createStore, useStoreSelector } from "../../state/createStore";

interface DescriptionDraft {
  text: string;
  original: string;
  uploads: string[];
}

const draftsStore = createStore<Record<string, DescriptionDraft>>({});

export function descriptionDraft(taskId: string): DescriptionDraft | null {
  return draftsStore.get()[taskId] ?? null;
}

export function useDescriptionDraft(taskId: string): DescriptionDraft | null {
  return useStoreSelector(draftsStore, useCallback((drafts: Record<string, DescriptionDraft>) => drafts[taskId] ?? null, [taskId]));
}

export function startDescriptionDraft(taskId: string, description: string): void {
  draftsStore.set((drafts) => ({ ...drafts, [taskId]: { text: description, original: description, uploads: [] } }));
}

function changeDraft(taskId: string, change: (draft: DescriptionDraft) => DescriptionDraft): void {
  draftsStore.set((drafts) => {
    const draft = drafts[taskId];
    return draft ? { ...drafts, [taskId]: change(draft) } : drafts;
  });
}

export function changeDescriptionDraft(taskId: string, change: (text: string) => string): void {
  changeDraft(taskId, (draft) => ({ ...draft, text: change(draft.text) }));
}

export function addDraftUploads(taskId: string, attachmentIds: string[]): void {
  changeDraft(taskId, (draft) => ({ ...draft, uploads: [...draft.uploads, ...attachmentIds] }));
}

export function dropDescriptionDraft(taskId: string): void {
  draftsStore.set((drafts) => {
    if (!drafts[taskId]) {
      return drafts;
    }

    const rest = { ...drafts };
    delete rest[taskId];
    return rest;
  });
}

export function dropUnchangedDescriptionDraft(taskId: string): void {
  const draft = descriptionDraft(taskId);
  if (draft && draft.text === draft.original && draft.uploads.length === 0) {
    dropDescriptionDraft(taskId);
  }
}

export function forgetDescriptionDrafts(): void {
  draftsStore.set({});
}
