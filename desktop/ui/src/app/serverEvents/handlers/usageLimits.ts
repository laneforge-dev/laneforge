import { ServerEventTypes } from "../../../api/types/serverEvents";
import type { UsageLimitsUpdated } from "../../../api/types/usageLimits";
import { storeUsageLimitsSnapshot } from "../../../domain/usageLimits/usageLimitsStore";
import { payloadHandler } from "../serverEventHandler";

export const usageLimitsUpdatedHandler = payloadHandler<UsageLimitsUpdated>(ServerEventTypes.usageLimitsUpdated, (update) =>
  storeUsageLimitsSnapshot(update.snapshot)
);
