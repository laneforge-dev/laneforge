import { useCallback } from "react";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import type { PendingInput } from "../../api/types/pendingInputs";
import { useSettled } from "../../lib/useSettled";
import { useStoreSelector } from "../../state/createStore";

export function useSettledActions({ sessionId, laneId }: Pick<PendingInput, "sessionId" | "laneId">): boolean {
  const openIds = useStoreSelector(
    pendingInputsStore,
    useCallback(
      (inputs: PendingInput[]) => inputs.filter((input) => input.sessionId === sessionId || input.laneId === laneId).map((input) => input.id).join(" "),
      [sessionId, laneId]
    )
  );
  return useSettled(openIds);
}
