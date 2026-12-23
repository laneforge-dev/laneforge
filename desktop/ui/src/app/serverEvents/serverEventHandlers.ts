import {
  agentAvailabilityChangedHandler,
  agentDeletedHandler,
  agentEventHandler,
  agentEventsAppendedHandler,
  agentMediaUpdatedHandler,
  agentMessageUpdatedHandler,
  agentUpdatedHandler
} from "./handlers/agents";
import { readyHandler, resyncHandler } from "./handlers/connection";
import { pendingInputUpdatedHandler } from "./handlers/pendingInputs";
import { radarUpdatedHandler, repositoryAddedHandler, repositoryRemovedHandler } from "./handlers/repositories";
import { settingsChangedHandler } from "./handlers/settings";
import { taskRemovedHandler, taskUpdatedHandler } from "./handlers/tasks";
import { usageLimitsUpdatedHandler } from "./handlers/usageLimits";
import type { ServerEventHandler } from "./serverEventHandler";

export const serverEventHandlers: readonly ServerEventHandler[] = [
  readyHandler,
  resyncHandler,
  radarUpdatedHandler,
  repositoryAddedHandler,
  repositoryRemovedHandler,
  agentEventHandler,
  agentEventsAppendedHandler,
  agentUpdatedHandler,
  agentMediaUpdatedHandler,
  agentDeletedHandler,
  agentMessageUpdatedHandler,
  pendingInputUpdatedHandler,
  usageLimitsUpdatedHandler,
  agentAvailabilityChangedHandler,
  settingsChangedHandler,
  taskUpdatedHandler,
  taskRemovedHandler
];
