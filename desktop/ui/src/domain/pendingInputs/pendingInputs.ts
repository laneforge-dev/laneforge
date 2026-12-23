import { ApiError } from "../../api/apiError";
import type { AnswerPendingInputRequest, PendingInput } from "../../api/types/pendingInputs";
import { createStore } from "../../state/createStore";
import { requireClient } from "../../state/stores";
import { forgetPendingDraft, keepOpenPendingDrafts } from "./pendingDrafts";

export const pendingInputsStore = createStore<PendingInput[]>([]);

let updatesDuringRefresh: Map<string, PendingInput> | undefined;
let applyingSnapshotRequestedAt: number | null = null;

export function pendingInputsChangeTime(): number {
  return applyingSnapshotRequestedAt ?? performance.now();
}

export async function refreshPendingInputs(): Promise<void> {
  const client = requireClient();
  const updates = new Map<string, PendingInput>();
  updatesDuringRefresh = updates;
  const requestedAt = performance.now();
  try {
    const snapshot = await client.getPendingInputs();
    if (updatesDuringRefresh === updates) {
      const inputs = new Map(snapshot.map((input) => [input.id, input]));
      for (const [id, input] of updates) {
        inputs.set(id, input);
      }
      applyingSnapshotRequestedAt = requestedAt;
      try {
        pendingInputsStore.set(orderOpenInputs([...inputs.values()]));
        keepOpenPendingDrafts(pendingInputsStore.get().map(({ id }) => id));
      } finally {
        applyingSnapshotRequestedAt = null;
      }
    }
  } finally {
    if (updatesDuringRefresh === updates) {
      updatesDuringRefresh = undefined;
    }
  }
}

export function forgetPendingInputs(sessionId: string): void {
  const forgotten = pendingInputsStore.get().filter((input) => input.sessionId === sessionId);
  pendingInputsStore.set((current) => current.filter((input) => input.sessionId !== sessionId));
  forgotten.forEach(({ id }) => forgetPendingDraft(id));
}

export function storePendingInput(input: PendingInput): boolean {
  const current = pendingInputsStore.get();
  const isNew = input.status === "Open" && !current.some(({ id }) => id === input.id);
  updatesDuringRefresh?.set(input.id, input);
  pendingInputsStore.set(orderOpenInputs([...current.filter(({ id }) => id !== input.id), input]));
  if (input.status !== "Open") {
    forgetPendingDraft(input.id);
  }
  return isNew;
}

export async function resolvePendingInput(id: string, answer?: AnswerPendingInputRequest): Promise<void> {
  const client = requireClient();
  try {
    const input = await (answer ? client.answerPendingInput(id, answer) : client.dismissPendingInput(id));
    storePendingInput(input);
  } catch (error) {
    if (
      error instanceof ApiError
      && (error.errorCode === "PendingInput.NotFound" || error.errorCode === "PendingInput.Resolved")
    ) {
      await refreshPendingInputs();
      return;
    }
    throw error;
  }
}

function orderOpenInputs(inputs: PendingInput[]): PendingInput[] {
  return inputs
    .filter(({ status }) => status === "Open")
    .sort((left, right) =>
      left.createdAt.localeCompare(right.createdAt)
      || left.id.localeCompare(right.id)
    );
}
