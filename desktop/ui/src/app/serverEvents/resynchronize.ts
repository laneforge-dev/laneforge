import { runIsolated } from "../../lib/runIsolated";
import { evictAgentEvents, openAgentEvents, refreshAgents, refreshRepositories, refreshSettings } from "../../state/actions";
import { isWatchingAgentEvents } from "../../state/agentEventWatchers";
import { runResync, runSnapshotRefresh } from "../../state/serverEvents";
import { agentEventsStore } from "../../state/stores";

export function resynchronize(): void {
  runSnapshotRefresh();
  runIsolated("Agent refresh", refreshAgents);
  runIsolated("Repository refresh", refreshRepositories);
  runIsolated("Settings refresh", refreshSettings);
  runResync();
  for (const sessionId of Object.keys(agentEventsStore.get())) {
    runIsolated("Agent event resync", () => (isWatchingAgentEvents(sessionId) ? openAgentEvents(sessionId) : evictAgentEvents(sessionId)));
  }
}
