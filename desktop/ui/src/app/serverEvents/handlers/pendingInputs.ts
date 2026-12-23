import type { PendingInputUpdated } from "../../../api/types/pendingInputs";
import { ServerEventTypes } from "../../../api/types/serverEvents";
import { notifyPendingInput } from "../../../domain/pendingInputs/attentionNotifier";
import { storePendingInput } from "../../../domain/pendingInputs/pendingInputs";
import { payloadHandler } from "../serverEventHandler";

export const pendingInputUpdatedHandler = payloadHandler<PendingInputUpdated>(ServerEventTypes.pendingInputUpdated, (update) =>
  storePendingInput(update.input) ? notifyPendingInput(update.input) : undefined
);
