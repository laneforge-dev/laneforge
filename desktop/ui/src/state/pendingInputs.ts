import { ApiError } from "../api/apiError";
import type { AnswerPendingInputRequest, PendingInput } from "../api/types/pendingInputs";
import { createStore } from "./createStore";
import { requireClient } from "./stores";

export const pendingInputsStore = createStore<PendingInput[]>([]);
export const decidedInputsStore = createStore<PendingInput[]>([]);

const decidedLimit = 10;

function rememberDecided(input: PendingInput): void {
  if (input.status === "Open") {
    return;
  }

  decidedInputsStore.set((current) => [input, ...current.filter(({ id }) => id !== input.id)].slice(0, decidedLimit));
}

let updatesDuringRefresh: Map<string, PendingInput> | undefined;

export async function refreshPendingInputs(): Promise<void> {
  const client = requireClient();
  const updates = new Map<string, PendingInput>();
  updatesDuringRefresh = updates;
  try {
    const snapshot = await client.getPendingInputs();
    if (updatesDuringRefresh === updates) {
      const inputs = new Map(snapshot.map((input) => [input.id, input]));
      for (const [id, input] of updates) {
        inputs.set(id, input);
      }
      pendingInputsStore.set(orderOpenInputs([...inputs.values()]));
    }
  } finally {
    if (updatesDuringRefresh === updates) {
      updatesDuringRefresh = undefined;
    }
  }
}

export async function refreshDecidedInputs(): Promise<void> {
  const resolved = await requireClient().getPendingInputs({ state: "resolved", limit: decidedLimit });
  decidedInputsStore.set((current) => {
    const byId = new Map([...resolved, ...current].map((input) => [input.id, input]));
    return [...byId.values()]
      .filter((input) => input.status !== "Open")
      .sort((left, right) => (right.resolvedAt ?? right.createdAt).localeCompare(left.resolvedAt ?? left.createdAt))
      .slice(0, decidedLimit);
  });
}

export function forgetPendingInputs(sessionId: string): void {
  pendingInputsStore.set((current) => current.filter((input) => input.sessionId !== sessionId));
  decidedInputsStore.set((current) => current.filter((input) => input.sessionId !== sessionId));
}

export function storePendingInput(input: PendingInput): boolean {
  const current = pendingInputsStore.get();
  const isNew = input.status === "Open" && !current.some(({ id }) => id === input.id);
  updatesDuringRefresh?.set(input.id, input);
  rememberDecided(input);
  pendingInputsStore.set(orderOpenInputs([...current.filter(({ id }) => id !== input.id), input]));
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
      && (error.status === 404 || (error.status === 409 && (!error.errorCode || error.errorCode === "PendingInput.Resolved")))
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
