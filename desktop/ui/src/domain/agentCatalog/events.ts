import { registerInitialLoad, registerResync } from "../../state/serverEvents";
import { loadAgentCatalog } from "./agentCatalogStore";

export function registerAgentCatalogEvents(): void {
  registerInitialLoad(loadAgentCatalog);
  registerResync(() => void loadAgentCatalog());
}
