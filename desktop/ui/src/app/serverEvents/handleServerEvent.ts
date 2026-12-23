import { createServerEventDispatcher } from "./createServerEventDispatcher";
import { serverEventHandlers } from "./serverEventHandlers";

export const handleServerEvent = createServerEventDispatcher(serverEventHandlers);
