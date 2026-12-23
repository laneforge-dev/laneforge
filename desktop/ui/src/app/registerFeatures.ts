import { registerAgentCatalogEvents } from "../domain/agentCatalog/events";
import { registerPendingInputEvents } from "../domain/pendingInputs/events";
import { registerUsageLimitsEvents } from "../domain/usageLimits/events";
import { registerTaskEvents } from "../domain/tasks/events";
import { registerRadarEvents } from "../features/repositories/overlap/events";

export function registerFeatures(): void {
  registerAgentCatalogEvents();
  registerPendingInputEvents();
  registerUsageLimitsEvents();
  registerRadarEvents();
  registerTaskEvents();
}
