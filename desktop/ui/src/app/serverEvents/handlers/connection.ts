import { ServerEventTypes, type ReadyEvent } from "../../../api/types/serverEvents";
import { resynchronize } from "../resynchronize";
import { parseEventData, type ServerEventHandler } from "../serverEventHandler";

let connectedBefore = false;

export const readyHandler: ServerEventHandler = {
  type: ServerEventTypes.ready,
  handle: (event) => {
    const reconnected = connectedBefore;
    connectedBefore = true;
    if (reconnected && !parseEventData<ReadyEvent>(event)?.resumed) {
      resynchronize();
    }
  }
};

export const resyncHandler: ServerEventHandler = {
  type: ServerEventTypes.resync,
  handle: resynchronize
};
