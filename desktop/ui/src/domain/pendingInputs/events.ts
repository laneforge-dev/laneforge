import { loadResponseEvent } from "../../state/responseEvent";
import {
  registerAgentChanged,
  registerAgentForgotten,
  registerInitialLoad,
  registerSnapshotRefresh
} from "../../state/serverEvents";
import { notifyUnreadResponse } from "./attentionNotifier";
import { forgetPendingInputs, refreshPendingInputs } from "./pendingInputs";
import { isNewUnreadResponse } from "./unreadResponses";

export function registerPendingInputEvents(): void {
  registerSnapshotRefresh(refreshPendingInputs);
  registerInitialLoad(refreshPendingInputs);
  registerAgentForgotten(forgetPendingInputs);
  registerAgentChanged((previous, session) => {
    if (isNewUnreadResponse(previous, session)) {
      void loadResponseEvent(session.id, session.lastResponseSequence ?? null)
        .catch(() => null)
        .then((response) => notifyUnreadResponse(session, response?.text ?? null))
        .catch(() => undefined);
    }
  });
}
